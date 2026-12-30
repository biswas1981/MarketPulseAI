using MarketPulse.Core.Models;

namespace MarketPulse.Core.Abstractions;

public interface IModuleHealthCheck
{
    string ModuleName { get; }

    Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken);
}
