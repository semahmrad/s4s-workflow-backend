using Microsoft.AspNetCore.Mvc;

namespace PoulinaWorkflow.Api.Controllers
{
    /// <summary>
    /// Mock endpoints for testing all workflow node types.
    /// </summary>
    [ApiController]
    [Route("api/test")]
    public class TestApiController : ControllerBase
    {
        // GET /api/test/users — returns sample users
        [HttpGet("users")]
        public IActionResult GetUsers()
        {
            var users = new[]
            {
                new { id = 1, name = "Ahmed Ben Ali", email = "ahmed@poulina.tn", department = "IT", salary = 2500 },
                new { id = 2, name = "Fatma Trabelsi", email = "fatma@poulina.tn", department = "HR", salary = 3200 },
                new { id = 3, name = "Mohamed Kort", email = "mohamed@poulina.tn", department = "Finance", salary = 4100 },
                new { id = 4, name = "Sana Miled", email = "sana@poulina.tn", department = "IT", salary = 2800 },
                new { id = 5, name = "Karim Jebali", email = "karim@poulina.tn", department = "Marketing", salary = 1900 }
            };
            return Ok(new { success = true, count = users.Length, data = users });
        }

        // GET /api/test/products — returns sample products
        [HttpGet("products")]
        public IActionResult GetProducts()
        {
            var products = new[]
            {
                new { id = 101, name = "Poulet Fermier 1kg", category = "Volaille", price = 12.50, stock = 340 },
                new { id = 102, name = "Oeuf Bio x30", category = "Oeufs", price = 8.90, stock = 1200 },
                new { id = 103, name = "Huile Tournesol 5L", category = "Huiles", price = 15.00, stock = 50 },
                new { id = 104, name = "Yaourt Nature x12", category = "Produits Laitiers", price = 6.40, stock = 800 },
                new { id = 105, name = "Farine Complète 10kg", category = "Farines", price = 22.00, stock = 0 }
            };
            return Ok(new { success = true, count = products.Length, data = products });
        }

        // POST /api/test/validate — validates input and returns result
        [HttpPost("validate")]
        public IActionResult Validate([FromBody] object body)
        {
            return Ok(new { valid = true, message = "Validation passed", receivedData = body, timestamp = DateTime.UtcNow });
        }

        // GET /api/test/weather — mock weather data
        [HttpGet("weather")]
        public IActionResult GetWeather([FromQuery] string city = "Tunis")
        {
            var data = new Dictionary<string, object>
            {
                ["Tunis"] = new { city = "Tunis", temp = 28.5, humidity = 65, wind = 12.3, condition = "Sunny" },
                ["Sfax"] = new { city = "Sfax", temp = 31.2, humidity = 55, wind = 8.7, condition = "Clear" },
                ["Sousse"] = new { city = "Sousse", temp = 26.8, humidity = 72, wind = 15.1, condition = "Partly Cloudy" }
            };
            var result = data.ContainsKey(city) ? data[city] : data["Tunis"];
            return Ok(new { success = true, data = result });
        }

        // POST /api/test/notify — simulates sending a notification
        [HttpPost("notify")]
        public IActionResult Notify([FromBody] object body)
        {
            return Ok(new { sent = true, channel = "email", message = "Notification sent successfully", payload = body, sentAt = DateTime.UtcNow });
        }

        // GET /api/test/stats — returns dashboard stats
        [HttpGet("stats")]
        public IActionResult GetStats()
        {
            return Ok(new
            {
                totalOrders = 1247,
                revenue = 89340.50,
                activeUsers = 342,
                pendingTasks = 18,
                alerts = new[]
                {
                    new { level = "warning", message = "Stock bas: Huile Tournesol 5L (50 unités)" },
                    new { level = "critical", message = "Stock épuisé: Farine Complète 10kg" }
                }
            });
        }

        // POST /api/test/transform — echoes back transformed data
        [HttpPost("transform")]
        public IActionResult Transform([FromBody] object body)
        {
            return Ok(new { original = body, transformed = true, processedAt = DateTime.UtcNow });
        }
    }
}
