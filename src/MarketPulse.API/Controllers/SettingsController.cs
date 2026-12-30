using MarketPulse.Core.Options;
using MarketPulse.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace MarketPulse.API.Controllers;

[ApiController]
[Route("api/settings")]
public sealed class SettingsController : ControllerBase
{
    private readonly MarketPulseOptions _options;

    public SettingsController(IOptions<MarketPulseOptions> options)
    {
        _options = options.Value;
    }

    [HttpGet]
    [Authorize(Policy = MarketPulsePolicies.AdministratorOnly)]
    public IActionResult Get()
    {
        return Ok(new
        {
            applicationName = _options.ApplicationName,
            storageRoot = _options.StorageRoot,
            predictionEngineBaseUrl = _options.PredictionEngineBaseUrl,
            authentication = new
            {
                issuer = _options.Authentication.JwtIssuer,
                audience = _options.Authentication.JwtAudience,
                developmentTokenEndpoint = _options.Authentication.EnableDevelopmentTokenEndpoint
            }
        });
    }
}