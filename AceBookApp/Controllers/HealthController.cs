using Azure.Core;
using Azure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AceBookApp.Controllers
{
    [AllowAnonymous]
    public class HealthController : Controller
    {
        private readonly IConfiguration _configuration;

        public HealthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<IActionResult> Ping()
        {
            var connectionString = _configuration.GetConnectionString("AzureAdConnection");

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.AccessToken = (new DefaultAzureCredential()).GetToken(
                        new TokenRequestContext(new[] { "https://database.windows.net/.default" }), 
                        CancellationToken.None).Token;

                    await connection.OpenAsync();
                    using (var command = new SqlCommand("SELECT 1", connection))
                    {
                        await command.ExecuteScalarAsync();
                    }
                }

                return Ok("Ping successful");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Ping failure: {ex.Message}");
            }
        }
    }
}
