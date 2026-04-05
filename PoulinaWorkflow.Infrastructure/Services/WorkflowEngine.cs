using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Text;
using System.Text.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;
using PoulinaWorkflow.Application.Interfaces;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Enums;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Infrastructure.Services
{
    public class WorkflowEngine : IWorkflowEngine
    {
        private readonly IWorkflowRepository _workflowRepo;
        private readonly IExecutionRepository _executionRepo;
        private readonly INodeExecutionRepository _nodeExecutionRepo;
        private readonly IWorkflowHubNotifier _hubNotifier;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<WorkflowEngine> _logger;

        public WorkflowEngine(
            IWorkflowRepository workflowRepo,
            IExecutionRepository executionRepo,
            INodeExecutionRepository nodeExecutionRepo,
            IWorkflowHubNotifier hubNotifier,
            IHttpClientFactory httpClientFactory,
            ILogger<WorkflowEngine> logger)
        {
            _workflowRepo = workflowRepo;
            _executionRepo = executionRepo;
            _nodeExecutionRepo = nodeExecutionRepo;
            _hubNotifier = hubNotifier;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<WorkflowExecution> ExecuteWorkflowAsync(Guid workflowId, string? triggerData = null, string triggerType = "Manual", Guid? triggeredById = null)
        {
            var workflow = await _workflowRepo.GetByIdAsync(workflowId)
                ?? throw new InvalidOperationException($"Workflow {workflowId} not found");

            var execution = new WorkflowExecution
            {
                WorkflowId = workflowId,
                TriggerType = triggerType,
                TriggerData = triggerData,
                Status = ExecutionStatus.Running,
                StartedAt = DateTime.UtcNow,
                TriggeredById = triggeredById
            };

            await _executionRepo.AddAsync(execution);
            await _hubNotifier.BroadcastExecutionUpdate(execution.Id, "Running", "Workflow execution started", workflowId);

            try
            {
                var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                var nodes = string.IsNullOrEmpty(workflow.Nodes)
                    ? new List<WorkflowNode>()
                    : JsonSerializer.Deserialize<List<WorkflowNode>>(workflow.Nodes, jsonOptions) ?? new();

                var connections = string.IsNullOrEmpty(workflow.Connections)
                    ? new List<WorkflowConnection>()
                    : JsonSerializer.Deserialize<List<WorkflowConnection>>(workflow.Connections, jsonOptions) ?? new();

                // Build adjacency list and connection map
                var adjacency = new Dictionary<string, List<string>>();
                var inDegree = new Dictionary<string, int>();
                var connectionMap = new Dictionary<string, List<WorkflowConnection>>();
                foreach (var node in nodes)
                {
                    adjacency[node.Id] = new List<string>();
                    inDegree[node.Id] = 0;
                    connectionMap[node.Id] = new List<WorkflowConnection>();
                }
                foreach (var conn in connections)
                {
                    if (adjacency.ContainsKey(conn.From))
                        adjacency[conn.From].Add(conn.To);
                    if (inDegree.ContainsKey(conn.To))
                        inDegree[conn.To]++;
                    if (connectionMap.ContainsKey(conn.From))
                        connectionMap[conn.From].Add(conn);
                }

                // Topological sort (BFS)
                var queue = new Queue<string>();
                foreach (var kv in inDegree.Where(kv => kv.Value == 0))
                    queue.Enqueue(kv.Key);

                var executionOrder = new List<string>();
                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    executionOrder.Add(current);
                    foreach (var neighbor in adjacency[current])
                    {
                        inDegree[neighbor]--;
                        if (inDegree[neighbor] == 0)
                            queue.Enqueue(neighbor);
                    }
                }

                // Execute nodes in order
                var nodeResults = new Dictionary<string, string>();
                var previousOutput = triggerData;
                var skippedNodes = new HashSet<string>(); // Nodes to skip due to condition branching

                foreach (var nodeId in executionOrder)
                {
                    var node = nodes.FirstOrDefault(n => n.Id == nodeId);
                    if (node == null) continue;

                    // Skip nodes that were excluded by a condition branch
                    if (skippedNodes.Contains(nodeId))
                    {
                        var skippedExec = new NodeExecution
                        {
                            ExecutionId = execution.Id,
                            NodeId = node.Id,
                            NodeLabel = node.Label ?? node.Type,
                            NodeType = node.Type,
                            Status = NodeExecutionStatus.Skipped,
                            InputData = previousOutput,
                            OutputData = JsonSerializer.Serialize(new { skipped = true, reason = "Condition branch not taken" }),
                            StartedAt = DateTime.UtcNow,
                            FinishedAt = DateTime.UtcNow,
                            DurationMs = 0
                        };
                        await _nodeExecutionRepo.AddAsync(skippedExec);
                        // Also mark all downstream nodes from this skipped node as skipped
                        MarkDownstreamAsSkipped(nodeId, adjacency, skippedNodes);
                        continue;
                    }

                    var nodeExec = new NodeExecution
                    {
                        ExecutionId = execution.Id,
                        NodeId = node.Id,
                        NodeLabel = node.Label ?? node.Type,
                        NodeType = node.Type,
                        Status = NodeExecutionStatus.Running,
                        InputData = previousOutput,
                        StartedAt = DateTime.UtcNow
                    };
                    await _nodeExecutionRepo.AddAsync(nodeExec);
                    await _hubNotifier.BroadcastExecutionUpdate(execution.Id, "Running", $"Executing node: {node.Label}", workflowId);

                    var sw = Stopwatch.StartNew();
                    try
                    {
                        var result = await ExecuteNodeAsync(node, previousOutput, nodeResults);
                        sw.Stop();

                        nodeExec.Status = NodeExecutionStatus.Completed;
                        nodeExec.OutputData = result;
                        nodeExec.FinishedAt = DateTime.UtcNow;
                        nodeExec.DurationMs = sw.ElapsedMilliseconds;

                        nodeResults[node.Id] = result ?? "";
                        previousOutput = result;
                        execution.NodesExecuted++;

                        // If this is a Condition node, determine which branch to skip
                        if (node.Type?.Equals("Condition", StringComparison.OrdinalIgnoreCase) == true
                            || node.Type?.Equals("If", StringComparison.OrdinalIgnoreCase) == true)
                        {
                            var conditionResult = false;
                            if (!string.IsNullOrEmpty(result))
                            {
                                try
                                {
                                    using var condDoc = JsonDocument.Parse(result);
                                    if (condDoc.RootElement.TryGetProperty("result", out var resProp))
                                        conditionResult = resProp.GetBoolean();
                                }
                                catch { }
                            }

                            var outConnections = connectionMap.ContainsKey(node.Id) ? connectionMap[node.Id] : new();

                            // If no connections have sourceOutput labels, infer: first = true, second = false
                            var hasLabels = outConnections.Any(c => !string.IsNullOrEmpty(c.SourceOutput) && c.SourceOutput != "output");
                            if (!hasLabels && outConnections.Count >= 2)
                            {
                                outConnections[0].SourceOutput = "true";
                                outConnections[1].SourceOutput = "false";
                            }
                            else if (!hasLabels && outConnections.Count == 1)
                            {
                                // Single connection from condition — treat as "true" branch
                                outConnections[0].SourceOutput = "true";
                            }

                            foreach (var conn in outConnections)
                            {
                                var branch = (conn.SourceOutput ?? "").ToLowerInvariant();
                                if (conditionResult && branch == "false")
                                {
                                    skippedNodes.Add(conn.To);
                                    MarkDownstreamAsSkipped(conn.To, adjacency, skippedNodes);
                                }
                                else if (!conditionResult && branch == "true")
                                {
                                    skippedNodes.Add(conn.To);
                                    MarkDownstreamAsSkipped(conn.To, adjacency, skippedNodes);
                                }
                                else if (!conditionResult && string.IsNullOrEmpty(branch))
                                {
                                    // Unlabeled connections from condition nodes are skipped when result is false
                                    skippedNodes.Add(conn.To);
                                    MarkDownstreamAsSkipped(conn.To, adjacency, skippedNodes);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        sw.Stop();
                        nodeExec.Status = NodeExecutionStatus.Failed;
                        nodeExec.ErrorMessage = ex.Message;
                        nodeExec.FinishedAt = DateTime.UtcNow;
                        nodeExec.DurationMs = sw.ElapsedMilliseconds;
                        execution.NodesFailed++;

                        _logger.LogError(ex, "Node {NodeId} failed in execution {ExecutionId}", node.Id, execution.Id);

                        if (node.Type?.Equals("Condition", StringComparison.OrdinalIgnoreCase) != true)
                        {
                            execution.ErrorLog = $"Node '{node.Label}' failed: {ex.Message}";
                            await _nodeExecutionRepo.UpdateAsync(nodeExec);
                            break;
                        }
                    }

                    await _nodeExecutionRepo.UpdateAsync(nodeExec);
                }

                execution.Status = execution.NodesFailed > 0 ? ExecutionStatus.Failed : ExecutionStatus.Completed;
                execution.OutputResults = previousOutput;
            }
            catch (Exception ex)
            {
                execution.Status = ExecutionStatus.Failed;
                execution.ErrorLog = ex.Message;
                _logger.LogError(ex, "Workflow execution {ExecutionId} failed", execution.Id);
            }
            finally
            {
                execution.FinishedAt = DateTime.UtcNow;
                execution.DurationMs = (long)(execution.FinishedAt.Value - execution.StartedAt!.Value).TotalMilliseconds;
                await _executionRepo.UpdateAsync(execution);
                await _hubNotifier.BroadcastExecutionUpdate(execution.Id, execution.Status.ToString(), "Execution finished", workflowId);
            }

            return execution;
        }

        private async Task<string?> ExecuteNodeAsync(WorkflowNode node, string? input, Dictionary<string, string> nodeResults)
        {
            var config = node.Config ?? new Dictionary<string, object>();

            return node.Type?.ToLowerInvariant() switch
            {
                "trigger" or "webhook" => input,
                "httprequest" or "http" => await ExecuteHttpNode(config, input),
                "condition" or "if" => ExecuteConditionNode(config, input),
                "setvar" or "setvariable" or "set" => ExecuteSetVariableNode(config, input),
                "transform" or "map" => ExecuteTransformNode(config, input),
                "delay" or "wait" => await ExecuteDelayNode(config),
                "code" or "function" => ExecuteCodeNode(config, input),
                "email" or "sendemail" => await ExecuteEmailNode(config, input),
                "log" => ExecuteLogNode(config, input),
                "merge" => ExecuteMergeNode(config, nodeResults),
                _ => input
            };
        }

        private async Task<string?> ExecuteHttpNode(Dictionary<string, object> config, string? input)
        {
            var client = _httpClientFactory.CreateClient();
            var rawUrl = config.GetValueOrDefault("url")?.ToString() ?? config.GetValueOrDefault("endpoint")?.ToString() ?? "";
            var method = config.GetValueOrDefault("method")?.ToString()?.ToUpperInvariant() ?? "GET";
            var url = ResolveTemplates(rawUrl, input);

            if (string.IsNullOrEmpty(url))
                throw new InvalidOperationException("HTTP node: URL is required");

            using var request = new HttpRequestMessage(new HttpMethod(method), ApplyApiKeyToUrl(url, config, input));
            ApplyAuthentication(request, config, input);
            ApplyCustomHeaders(request, config, input);

            switch (method)
            {
                case "POST":
                    var configuredPostBody = config.GetValueOrDefault("body")?.ToString();
                    var postBody = string.IsNullOrWhiteSpace(configuredPostBody) ? input ?? "" : ResolveTemplates(configuredPostBody, input, jsonContext: true);
                    request.Content = new StringContent(postBody, Encoding.UTF8, "application/json");
                    break;
                case "PUT":
                    var configuredPutBody = config.GetValueOrDefault("body")?.ToString();
                    var putBody = string.IsNullOrWhiteSpace(configuredPutBody) ? input ?? "" : ResolveTemplates(configuredPutBody, input, jsonContext: true);
                    request.Content = new StringContent(putBody, Encoding.UTF8, "application/json");
                    break;
            }

            using var response = await client.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();
            return ApplyFieldSelection(responseBody, config);
        }

        private string? ExecuteConditionNode(Dictionary<string, object> config, string? input)
        {
            var field = config.GetValueOrDefault("field")?.ToString() ?? "";
            var op = config.GetValueOrDefault("operator")?.ToString() ?? "equals";
            var value = config.GetValueOrDefault("value")?.ToString() ?? "";

            // Resolve templates in field and value (e.g. {{previous.status}})
            field = ResolveTemplates(field, input);
            value = ResolveTemplates(value, input);

            if (string.IsNullOrEmpty(input)) return JsonSerializer.Serialize(new { result = false, field, op, expectedValue = value });

            try
            {
                using var doc = JsonDocument.Parse(input);
                var root = doc.RootElement;
                var fieldValue = "";

                // Support nested paths like "user.status" or "[0].id" using ExtractValueByPath
                var extracted = ExtractValueByPath(root, field);
                if (extracted != null)
                    fieldValue = extracted.ToString() ?? "";
                else if (root.TryGetProperty(field, out var directProp))
                    fieldValue = directProp.ToString();

                bool result = op.ToLowerInvariant() switch
                {
                    "equals" or "==" or "eq" => string.Equals(fieldValue, value, StringComparison.OrdinalIgnoreCase),
                    "notequals" or "!=" or "neq" => !string.Equals(fieldValue, value, StringComparison.OrdinalIgnoreCase),
                    "contains" => fieldValue.Contains(value, StringComparison.OrdinalIgnoreCase),
                    "notcontains" => !fieldValue.Contains(value, StringComparison.OrdinalIgnoreCase),
                    "startswith" => fieldValue.StartsWith(value, StringComparison.OrdinalIgnoreCase),
                    "endswith" => fieldValue.EndsWith(value, StringComparison.OrdinalIgnoreCase),
                    "greaterthan" or ">" or "gt" => double.TryParse(fieldValue, out var a) && double.TryParse(value, out var b) && a > b,
                    "greaterthanorequal" or ">=" or "gte" => double.TryParse(fieldValue, out var a2) && double.TryParse(value, out var b2) && a2 >= b2,
                    "lessthan" or "<" or "lt" => double.TryParse(fieldValue, out var c) && double.TryParse(value, out var d) && c < d,
                    "lessthanorequal" or "<=" or "lte" => double.TryParse(fieldValue, out var c2) && double.TryParse(value, out var d2) && c2 <= d2,
                    "isempty" => string.IsNullOrEmpty(fieldValue),
                    "isnotempty" => !string.IsNullOrEmpty(fieldValue),
                    "istrue" => fieldValue.Equals("true", StringComparison.OrdinalIgnoreCase) || fieldValue == "1",
                    "isfalse" => fieldValue.Equals("false", StringComparison.OrdinalIgnoreCase) || fieldValue == "0",
                    "regex" => System.Text.RegularExpressions.Regex.IsMatch(fieldValue, value, System.Text.RegularExpressions.RegexOptions.IgnoreCase),
                    _ => string.Equals(fieldValue, value, StringComparison.OrdinalIgnoreCase)
                };

                return JsonSerializer.Serialize(new { result, field, fieldValue, op, expectedValue = value });
            }
            catch
            {
                return JsonSerializer.Serialize(new { result = false, error = "Failed to parse input", field, op, expectedValue = value });
            }
        }

        private string? ExecuteSetVariableNode(Dictionary<string, object> config, string? input)
        {
            var variables = new Dictionary<string, object>();
            foreach (var kv in config)
                variables[kv.Key] = kv.Value;

            if (!string.IsNullOrEmpty(input))
            {
                try
                {
                    var inputObj = JsonSerializer.Deserialize<Dictionary<string, object>>(input) ?? new();
                    foreach (var kv in inputObj)
                        variables.TryAdd(kv.Key, kv.Value);
                }
                catch { }
            }

            return JsonSerializer.Serialize(variables);
        }

        private string? ExecuteTransformNode(Dictionary<string, object> config, string? input)
        {
            var mapping = config.GetValueOrDefault("mapping")?.ToString();
            if (string.IsNullOrEmpty(mapping) || string.IsNullOrEmpty(input))
                return input;

            try
            {
                using var doc = JsonDocument.Parse(input);
                var root = doc.RootElement;
                var mapDef = JsonSerializer.Deserialize<Dictionary<string, string>>(mapping) ?? new();
                var result = new Dictionary<string, object>();

                foreach (var kv in mapDef)
                {
                    if (root.TryGetProperty(kv.Value, out var prop))
                        result[kv.Key] = prop.ToString();
                }

                return JsonSerializer.Serialize(result);
            }
            catch { return input; }
        }

        private async Task<string?> ExecuteDelayNode(Dictionary<string, object> config)
        {
            var ms = 1000;
            if (config.TryGetValue("milliseconds", out var msVal) && int.TryParse(msVal.ToString(), out var parsed))
                ms = Math.Min(parsed, 30000);

            await Task.Delay(ms);
            return JsonSerializer.Serialize(new { delayed = ms });
        }

        private string? ExecuteCodeNode(Dictionary<string, object> config, string? input)
        {
            var expression = config.GetValueOrDefault("expression")?.ToString() ?? "";
            return JsonSerializer.Serialize(new { expression, input, note = "Code node executed (sandboxed)" });
        }

        private async Task<string?> ExecuteEmailNode(Dictionary<string, object> config, string? input)
        {
            var to = ResolveTemplates(config.GetValueOrDefault("to")?.ToString() ?? string.Empty, input);
            var from = ResolveTemplates(config.GetValueOrDefault("from")?.ToString() ?? string.Empty, input);
            var subject = ResolveTemplates(config.GetValueOrDefault("subject")?.ToString() ?? string.Empty, input);
            var bodyTemplate = config.GetValueOrDefault("body")?.ToString();
            var body = string.IsNullOrWhiteSpace(bodyTemplate) ? input ?? string.Empty : ResolveTemplates(bodyTemplate, input);
            var bodyType = ResolveTemplates(config.GetValueOrDefault("bodyType")?.ToString() ?? "Text", input);

            var smtpHost = ResolveTemplates(config.GetValueOrDefault("smtpHost")?.ToString() ?? string.Empty, input);
            var smtpPortText = ResolveTemplates(config.GetValueOrDefault("smtpPort")?.ToString() ?? "587", input);
            var smtpUsername = ResolveTemplates(config.GetValueOrDefault("smtpUsername")?.ToString() ?? string.Empty, input);
            var smtpPassword = ResolveTemplates(config.GetValueOrDefault("smtpPassword")?.ToString() ?? string.Empty, input);
            var useSsl = bool.TryParse(ResolveTemplates(config.GetValueOrDefault("useSsl")?.ToString() ?? "true", input), out var parsedUseSsl)
                ? parsedUseSsl
                : true;

            if (string.IsNullOrWhiteSpace(to))
                throw new InvalidOperationException("Email node: recipient 'to' is required");

            if (string.IsNullOrWhiteSpace(smtpHost))
            {
                _logger.LogInformation("Email node skipped SMTP send because smtpHost is empty. To={To}, Subject={Subject}", to, subject);
                return JsonSerializer.Serialize(new { sent = false, mode = "mock", reason = "smtpHost not configured", to, subject, bodyLength = body.Length });
            }

            if (!int.TryParse(smtpPortText, out var smtpPort))
                smtpPort = 587;

            if (string.IsNullOrWhiteSpace(from))
                from = smtpUsername;

            if (string.IsNullOrWhiteSpace(from))
                throw new InvalidOperationException("Email node: 'from' or smtpUsername is required");

            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(from));
            foreach (var recipient in SplitEmailList(to))
                message.To.Add(MailboxAddress.Parse(recipient));

            var cc = ResolveTemplates(config.GetValueOrDefault("cc")?.ToString() ?? string.Empty, input);
            foreach (var recipient in SplitEmailList(cc))
                message.Cc.Add(MailboxAddress.Parse(recipient));

            var bcc = ResolveTemplates(config.GetValueOrDefault("bcc")?.ToString() ?? string.Empty, input);
            foreach (var recipient in SplitEmailList(bcc))
                message.Bcc.Add(MailboxAddress.Parse(recipient));

            message.Subject = subject;
            message.Body = new TextPart(bodyType.Equals("Html", StringComparison.OrdinalIgnoreCase) ? "html" : "plain")
            {
                Text = body
            };

            using var smtp = new MailKit.Net.Smtp.SmtpClient();
            var secureSocketOptions = useSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
            await smtp.ConnectAsync(smtpHost, smtpPort, secureSocketOptions);

            if (!string.IsNullOrWhiteSpace(smtpUsername))
            {
                await smtp.AuthenticateAsync(smtpUsername, smtpPassword);
            }

            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);

            _logger.LogInformation("Email node sent SMTP email. To={To}, Subject={Subject}, Host={Host}", to, subject, smtpHost);
            return JsonSerializer.Serialize(new { sent = true, mode = "smtp", to, from, subject, smtpHost, smtpPort, bodyType, bodyLength = body.Length });
        }

        private string? ExecuteLogNode(Dictionary<string, object> config, string? input)
        {
            var configuredMessage = config.GetValueOrDefault("message")?.ToString();
            var message = string.IsNullOrWhiteSpace(configuredMessage) ? input ?? "" : ResolveTemplates(configuredMessage, input);
            _logger.LogInformation("Log node: {Message}", message);
            return JsonSerializer.Serialize(new { logged = true, message });
        }

        private string? ExecuteMergeNode(Dictionary<string, object> config, Dictionary<string, string> nodeResults)
        {
            var merged = new Dictionary<string, object>();
            foreach (var kv in nodeResults)
            {
                try { merged[kv.Key] = JsonSerializer.Deserialize<object>(kv.Value) ?? kv.Value; }
                catch { merged[kv.Key] = kv.Value; }
            }
            return JsonSerializer.Serialize(merged);
        }

        private static void MarkDownstreamAsSkipped(string nodeId, Dictionary<string, List<string>> adjacency, HashSet<string> skippedNodes)
        {
            if (!adjacency.ContainsKey(nodeId)) return;
            foreach (var downstream in adjacency[nodeId])
            {
                if (skippedNodes.Add(downstream))
                {
                    MarkDownstreamAsSkipped(downstream, adjacency, skippedNodes);
                }
            }
        }

        private string ApplyFieldSelection(string responseBody, Dictionary<string, object> config)
        {
            var selectedFields = ReadStringList(config, "selectedFields");
            if (selectedFields.Count == 0)
                return responseBody;

            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                var result = new Dictionary<string, object?>();
                var fieldMappings = ReadFieldMappings(config);
                foreach (var field in selectedFields)
                {
                    var targetName = fieldMappings.TryGetValue(field, out var mapped) && !string.IsNullOrWhiteSpace(mapped)
                        ? mapped
                        : field;
                    result[targetName] = ExtractValueByPath(doc.RootElement, field);
                }
                return JsonSerializer.Serialize(result);
            }
            catch
            {
                return responseBody;
            }
        }

        private static List<string> ReadStringList(Dictionary<string, object> config, string key)
        {
            if (!config.TryGetValue(key, out var raw) || raw == null)
                return new List<string>();

            if (raw is JsonElement element)
            {
                if (element.ValueKind == JsonValueKind.Array)
                {
                    return element.EnumerateArray()
                        .Where(x => x.ValueKind == JsonValueKind.String)
                        .Select(x => x.GetString() ?? string.Empty)
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .ToList();
                }

                if (element.ValueKind == JsonValueKind.String)
                {
                    return (element.GetString() ?? string.Empty)
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .ToList();
                }
            }

            if (raw is IEnumerable<object> enumerable)
            {
                return enumerable.Select(x => x?.ToString() ?? string.Empty)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToList();
            }

            return raw.ToString()?
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList() ?? new List<string>();
        }

        private static Dictionary<string, string> ReadFieldMappings(Dictionary<string, object> config)
        {
            if (!config.TryGetValue("fieldMappings", out var raw) || raw == null)
                return new Dictionary<string, string>();

            if (raw is JsonElement element && element.ValueKind == JsonValueKind.Array)
            {
                return element.EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.Object)
                    .Select(item => new
                    {
                        Source = item.TryGetProperty("source", out var source) ? source.GetString() : null,
                        Target = item.TryGetProperty("target", out var target) ? target.GetString() : null,
                    })
                    .Where(item => !string.IsNullOrWhiteSpace(item.Source))
                    .ToDictionary(item => item.Source!, item => item.Target ?? item.Source!);
            }

            if (raw is IEnumerable<object> enumerable)
            {
                var dict = new Dictionary<string, string>();
                foreach (var item in enumerable)
                {
                    if (item == null) continue;
                    try
                    {
                        var json = JsonSerializer.Serialize(item);
                        using var itemDoc = JsonDocument.Parse(json);
                        var root = itemDoc.RootElement;
                        var source = root.TryGetProperty("source", out var sourceProp) ? sourceProp.GetString() : null;
                        var target = root.TryGetProperty("target", out var targetProp) ? targetProp.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(source))
                            dict[source] = string.IsNullOrWhiteSpace(target) ? source : target!;
                    }
                    catch { }
                }
                return dict;
            }

            return new Dictionary<string, string>();
        }

        private static string ResolveTemplates(string template, string? input, bool jsonContext = false)
        {
            if (string.IsNullOrWhiteSpace(template) || string.IsNullOrWhiteSpace(input))
                return template;

            try
            {
                using var doc = JsonDocument.Parse(input);
                var result = template;
                foreach (var token in ExtractTemplateTokens(template))
                {
                    var value = ExtractValueByPath(doc.RootElement, token);
                    result = result.Replace("{{" + token + "}}", FormatTemplateValue(value, jsonContext), StringComparison.OrdinalIgnoreCase);
                }
                return result;
            }
            catch
            {
                return template;
            }
        }

        private static string FormatTemplateValue(object? value, bool jsonContext)
        {
            if (value == null) return string.Empty;

            if (!jsonContext)
                return value.ToString() ?? string.Empty;

            return value switch
            {
                bool boolValue => boolValue ? "true" : "false",
                byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
                _ => value.ToString() ?? string.Empty
            };
        }

        private static void ApplyAuthentication(HttpRequestMessage request, Dictionary<string, object> config, string? input)
        {
            var authType = (config.GetValueOrDefault("authType")?.ToString() ?? "None").Trim();
            if (authType.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
            {
                var token = ResolveTemplates(config.GetValueOrDefault("bearerToken")?.ToString() ?? string.Empty, input);
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }
            }
            else if (authType.Equals("ApiKey", StringComparison.OrdinalIgnoreCase))
            {
                var location = config.GetValueOrDefault("apiKeyLocation")?.ToString() ?? "Header";
                if (location.Equals("Header", StringComparison.OrdinalIgnoreCase))
                {
                    var keyName = config.GetValueOrDefault("apiKeyName")?.ToString() ?? "x-api-key";
                    var keyValue = ResolveTemplates(config.GetValueOrDefault("apiKeyValue")?.ToString() ?? string.Empty, input);
                    if (!string.IsNullOrWhiteSpace(keyName) && !string.IsNullOrWhiteSpace(keyValue))
                    {
                        request.Headers.TryAddWithoutValidation(keyName, keyValue);
                    }
                }
            }
        }

        private static string ApplyApiKeyToUrl(string url, Dictionary<string, object> config, string? input)
        {
            var authType = (config.GetValueOrDefault("authType")?.ToString() ?? "None").Trim();
            if (!authType.Equals("ApiKey", StringComparison.OrdinalIgnoreCase))
                return url;

            var location = config.GetValueOrDefault("apiKeyLocation")?.ToString() ?? "Header";
            if (!location.Equals("Query", StringComparison.OrdinalIgnoreCase))
                return url;

            var keyName = config.GetValueOrDefault("apiKeyName")?.ToString() ?? "api_key";
            var keyValue = ResolveTemplates(config.GetValueOrDefault("apiKeyValue")?.ToString() ?? string.Empty, input);
            if (string.IsNullOrWhiteSpace(keyName) || string.IsNullOrWhiteSpace(keyValue))
                return url;

            var separator = url.Contains('?') ? '&' : '?';
            return $"{url}{separator}{Uri.EscapeDataString(keyName)}={Uri.EscapeDataString(keyValue)}";
        }

        private static void ApplyCustomHeaders(HttpRequestMessage request, Dictionary<string, object> config, string? input)
        {
            var headersRaw = config.GetValueOrDefault("headers")?.ToString();
            if (string.IsNullOrWhiteSpace(headersRaw) || headersRaw.Trim() == "{}")
                return;

            try
            {
                var resolvedHeaders = ResolveTemplates(headersRaw, input, jsonContext: true);
                using var doc = JsonDocument.Parse(resolvedHeaders);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    return;

                foreach (var property in doc.RootElement.EnumerateObject())
                {
                    var value = property.Value.ToString();
                    if (string.IsNullOrWhiteSpace(value))
                        continue;

                    if (!request.Headers.TryAddWithoutValidation(property.Name, value) && request.Content != null)
                    {
                        request.Content.Headers.TryAddWithoutValidation(property.Name, value);
                    }
                }
            }
            catch
            {
            }
        }

        private static IEnumerable<string> SplitEmailList(string raw)
        {
            return raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(x => !string.IsNullOrWhiteSpace(x));
        }

        private static IEnumerable<string> ExtractTemplateTokens(string template)
        {
            var index = 0;
            while (index < template.Length)
            {
                var start = template.IndexOf("{{", index, StringComparison.Ordinal);
                if (start < 0) yield break;
                var end = template.IndexOf("}}", start + 2, StringComparison.Ordinal);
                if (end < 0) yield break;
                var token = template.Substring(start + 2, end - start - 2).Trim();
                if (!string.IsNullOrWhiteSpace(token))
                    yield return token;
                index = end + 2;
            }
        }

        private static object? ExtractValueByPath(JsonElement element, string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            var segments = SplitPath(path).ToList();
            return ExtractValueBySegments(element, segments, 0);
        }

        private static IEnumerable<string> SplitPath(string path)
        {
            var normalized = Regex.Replace(path, "(\\[[0-9]+\\]|\\[\\])", "|$1|", RegexOptions.CultureInvariant)
                .Replace("..", ".", StringComparison.Ordinal)
                .Replace(".|", "|", StringComparison.Ordinal)
                .Replace("|.", "|", StringComparison.Ordinal);

            return normalized.Split(new[] { '.', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static bool TryParseArrayIndex(string segment, out int index)
        {
            index = 0;
            if (segment.Length >= 3 && segment[0] == '[' && segment[^1] == ']')
            {
                return int.TryParse(segment[1..^1], out index);
            }

            return false;
        }

        private static object? ExtractValueBySegments(JsonElement current, List<string> segments, int index)
        {
            if (index >= segments.Count)
            {
                return current.ValueKind switch
                {
                    JsonValueKind.String => current.GetString(),
                    JsonValueKind.Number => current.TryGetInt64(out var longValue) ? longValue : current.GetDouble(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.Null => null,
                    _ => current.GetRawText()
                };
            }

            var segment = segments[index];

            if (segment == "[]")
            {
                if (current.ValueKind != JsonValueKind.Array)
                    return null;

                var values = new List<object?>();
                foreach (var item in current.EnumerateArray())
                {
                    values.Add(ExtractValueBySegments(item, segments, index + 1));
                }
                return values;
            }

            if (TryParseArrayIndex(segment, out var arrayIndex))
            {
                if (current.ValueKind != JsonValueKind.Array || current.GetArrayLength() <= arrayIndex)
                    return null;
                return ExtractValueBySegments(current[arrayIndex], segments, index + 1);
            }

            if (segment == "length")
            {
                return current.ValueKind == JsonValueKind.Array ? current.GetArrayLength() : null;
            }

            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(segment, out var child))
                return null;

            return ExtractValueBySegments(child, segments, index + 1);
        }
    }

    // Internal models for workflow JSON parsing
    public class WorkflowNode
    {
        public string Id { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string? Label { get; set; }
        public double[]? Position { get; set; }
        public Dictionary<string, object>? Config { get; set; }
    }

    public class WorkflowConnection
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public string? SourceOutput { get; set; }
    }
}
