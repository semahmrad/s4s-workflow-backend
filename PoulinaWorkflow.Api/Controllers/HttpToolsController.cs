using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Net.Http.Headers;
using MailKit.Security;
using Microsoft.AspNetCore.Mvc;
using MimeKit;
using PoulinaWorkflow.Application.DTOs;

namespace PoulinaWorkflow.Api.Controllers
{
    [ApiController]
    [Route("api/http-tools")]
    public class HttpToolsController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public HttpToolsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpPost("preview")]
        public async Task<ActionResult<PreviewHttpResponse>> Preview([FromBody] PreviewHttpRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Url))
                return BadRequest(new PreviewHttpResponse { Success = false, Error = "URL is required" });

            try
            {
                var client = _httpClientFactory.CreateClient();
                var resolvedUrl = ResolveTemplates(request.Url, request.SampleInput);
                using var message = new HttpRequestMessage(new HttpMethod(request.Method?.ToUpperInvariant() ?? "GET"), ApplyApiKeyToUrl(resolvedUrl, request));
                ApplyAuthentication(message, request);
                ApplyCustomHeaders(message, request);

                if (message.Method != HttpMethod.Get && message.Method != HttpMethod.Delete && !string.IsNullOrWhiteSpace(request.Body))
                {
                    var resolvedBody = ResolveTemplates(request.Body, request.SampleInput, jsonContext: true);
                    message.Content = new StringContent(resolvedBody, Encoding.UTF8, "application/json");
                }

                using var response = await client.SendAsync(message);
                var body = await response.Content.ReadAsStringAsync();

                return Ok(new PreviewHttpResponse
                {
                    Success = response.IsSuccessStatusCode,
                    StatusCode = (int)response.StatusCode,
                    ResponseBody = body,
                    Fields = ExtractFields(body)
                });
            }
            catch (Exception ex)
            {
                return Ok(new PreviewHttpResponse
                {
                    Success = false,
                    StatusCode = 0,
                    Error = ex.Message,
                    ResponseBody = string.Empty,
                    Fields = new List<string>()
                });
            }
        }

        [HttpPost("test-email")]
        public async Task<ActionResult> TestEmail([FromBody] TestEmailRequest request)
        {
            try
            {
                var sampleInput = request.SampleInput;
                var to = ResolveTemplates(request.To, sampleInput);
                var from = ResolveTemplates(request.From, sampleInput);
                var subject = ResolveTemplates(request.Subject, sampleInput);
                var body = ResolveTemplates(request.Body, sampleInput);
                var cc = ResolveTemplates(request.Cc, sampleInput);
                var bcc = ResolveTemplates(request.Bcc, sampleInput);
                var smtpHost = request.SmtpHost ?? "";
                var smtpUsername = request.SmtpUsername ?? "";
                var smtpPassword = request.SmtpPassword ?? "";
                var smtpPort = request.SmtpPort > 0 ? request.SmtpPort : 587;
                var useSsl = request.UseSsl;
                var bodyType = request.BodyType ?? "Text";

                if (string.IsNullOrWhiteSpace(to))
                    return Ok(new { success = false, error = "Recipient 'to' is required." });

                if (string.IsNullOrWhiteSpace(smtpHost))
                    return Ok(new { success = false, error = "SMTP host is required." });

                if (string.IsNullOrWhiteSpace(from))
                    from = smtpUsername;

                if (string.IsNullOrWhiteSpace(from))
                    return Ok(new { success = false, error = "'from' or SMTP username is required." });

                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse(from));
                foreach (var r in to.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    message.To.Add(MailboxAddress.Parse(r));
                foreach (var r in (cc ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    message.Cc.Add(MailboxAddress.Parse(r));
                foreach (var r in (bcc ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    message.Bcc.Add(MailboxAddress.Parse(r));

                message.Subject = subject;
                message.Body = new TextPart(bodyType.Equals("Html", StringComparison.OrdinalIgnoreCase) ? "html" : "plain") { Text = body };

                using var smtp = new MailKit.Net.Smtp.SmtpClient();
                await smtp.ConnectAsync(smtpHost, smtpPort, useSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None);
                if (!string.IsNullOrWhiteSpace(smtpUsername))
                    await smtp.AuthenticateAsync(smtpUsername, smtpPassword);
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);

                return Ok(new { success = true, to, from, subject });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, error = ex.Message });
            }
        }

        private static List<string> ExtractFields(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return new List<string>();

            try
            {
                using var doc = JsonDocument.Parse(body);
                var fields = new List<string>();
                CollectFields(doc.RootElement, string.Empty, fields);
                return fields.Distinct().OrderBy(x => x).ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        private static void CollectFields(JsonElement element, string prefix, List<string> fields)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                    {
                        var path = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}.{property.Name}";
                        fields.Add(path);
                        CollectFields(property.Value, path, fields);
                    }
                    break;
                case JsonValueKind.Array:
                    fields.Add(string.IsNullOrEmpty(prefix) ? "length" : $"{prefix}.length");
                    var first = element.EnumerateArray().FirstOrDefault();
                    if (first.ValueKind != JsonValueKind.Undefined)
                    {
                        var genericPrefix = string.IsNullOrEmpty(prefix) ? "[]" : $"{prefix}[]";
                        CollectFields(first, genericPrefix, fields);

                        var itemPrefix = string.IsNullOrEmpty(prefix) ? "[0]" : $"{prefix}[0]";
                        CollectFields(first, itemPrefix, fields);
                    }
                    break;
            }
        }

        private static string ResolveTemplates(string? template, string? input, bool jsonContext = false)
        {
            if (string.IsNullOrWhiteSpace(template) || string.IsNullOrWhiteSpace(input))
                return template ?? string.Empty;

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
                return template ?? string.Empty;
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

        private static void ApplyAuthentication(HttpRequestMessage request, PreviewHttpRequest preview)
        {
            var authType = (preview.AuthType ?? "None").Trim();
            if (authType.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
            {
                var token = ResolveTemplates(preview.BearerToken, preview.SampleInput);
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }
            }
            else if (authType.Equals("ApiKey", StringComparison.OrdinalIgnoreCase) && (preview.ApiKeyLocation ?? "Header").Equals("Header", StringComparison.OrdinalIgnoreCase))
            {
                var keyName = string.IsNullOrWhiteSpace(preview.ApiKeyName) ? "x-api-key" : preview.ApiKeyName;
                var keyValue = ResolveTemplates(preview.ApiKeyValue, preview.SampleInput);
                if (!string.IsNullOrWhiteSpace(keyValue))
                {
                    request.Headers.TryAddWithoutValidation(keyName, keyValue);
                }
            }
        }

        private static string ApplyApiKeyToUrl(string url, PreviewHttpRequest preview)
        {
            if (!(preview.AuthType ?? "None").Equals("ApiKey", StringComparison.OrdinalIgnoreCase))
                return url;

            if (!(preview.ApiKeyLocation ?? "Header").Equals("Query", StringComparison.OrdinalIgnoreCase))
                return url;

            var keyName = string.IsNullOrWhiteSpace(preview.ApiKeyName) ? "api_key" : preview.ApiKeyName;
            var keyValue = ResolveTemplates(preview.ApiKeyValue, preview.SampleInput);
            if (string.IsNullOrWhiteSpace(keyValue))
                return url;

            var separator = url.Contains('?') ? '&' : '?';
            return $"{url}{separator}{Uri.EscapeDataString(keyName)}={Uri.EscapeDataString(keyValue)}";
        }

        private static void ApplyCustomHeaders(HttpRequestMessage request, PreviewHttpRequest preview)
        {
            if (string.IsNullOrWhiteSpace(preview.Headers) || preview.Headers.Trim() == "{}")
                return;

            try
            {
                var resolvedHeaders = ResolveTemplates(preview.Headers, preview.SampleInput, jsonContext: true);
                using var doc = JsonDocument.Parse(resolvedHeaders);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    return;

                foreach (var property in doc.RootElement.EnumerateObject())
                {
                    var value = property.Value.ToString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        request.Headers.TryAddWithoutValidation(property.Name, value);
                    }
                }
            }
            catch
            {
            }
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

            JsonElement current = element;
            foreach (var segment in SplitPath(path))
            {
                if (segment == "[]")
                {
                    if (current.ValueKind != JsonValueKind.Array)
                        return null;
                    return current.GetRawText();
                }

                if (TryParseArrayIndex(segment, out var arrayIndex))
                {
                    if (current.ValueKind != JsonValueKind.Array || current.GetArrayLength() <= arrayIndex)
                        return null;
                    current = current[arrayIndex];
                    continue;
                }

                if (segment == "length")
                {
                    return current.ValueKind == JsonValueKind.Array ? current.GetArrayLength() : null;
                }

                if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(segment, out current))
                    return null;
            }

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
    }
}
