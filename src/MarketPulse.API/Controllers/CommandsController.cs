using Hangfire;
using MarketPulse.API.Jobs;
using MarketPulse.API.Services;
using MarketPulse.Core.Commands;
using MarketPulse.Core.Options;
using MarketPulse.Infrastructure.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MarketPulse.API.Controllers;

[ApiController]
[Route("api/commands")]
[AllowAnonymous]
public sealed class CommandsController : ControllerBase
{
    private readonly CommandService _commandService;
    private readonly ICommandProgressNotifier _notifier;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MarketPulseOptions _options;

    public CommandsController(
        CommandService commandService,
        ICommandProgressNotifier notifier,
        IServiceScopeFactory scopeFactory,
        IOptions<MarketPulseOptions> options)
    {
        _commandService = commandService;
        _notifier = notifier;
        _scopeFactory = scopeFactory;
        _options = options.Value;
    }

    [HttpPost]
    public async Task<IActionResult> Submit([FromBody] SubmitCommandRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return BadRequest(new { error = "Command text is required." });
        }

        var (detail, error) = await _commandService.SubmitAsync(request.Text, HttpContext.TraceIdentifier, cancellationToken);
        if (detail is null)
        {
            return UnprocessableEntity(new { error });
        }

        await _notifier.NotifyUpdatedAsync(detail, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = detail.Id }, detail);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var detail = await _commandService.GetAsync(id, cancellationToken);
        return detail is null ? NotFound() : Ok(detail);
    }

    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] int take = 20, CancellationToken cancellationToken = default)
    {
        var items = await _commandService.GetHistoryAsync(take, cancellationToken);
        return Ok(items);
    }

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, [FromBody] ApproveCommandRequest? request, CancellationToken cancellationToken)
    {
        var (detail, error) = await _commandService.ApproveAsync(id, request?.ApprovedBy, cancellationToken);
        if (detail is null)
        {
            return UnprocessableEntity(new { error });
        }

        if (_options.RunCommandJobsSynchronously)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var executor = scope.ServiceProvider.GetRequiredService<ICommandWorkflowExecutor>();
                await executor.ExecuteAsync(id, cancellationToken);
            }

            detail = await _commandService.GetAsync(id, cancellationToken);
        }
        else
        {
            BackgroundJob.Enqueue<CommandExecutionJob>(job => job.ExecuteAsync(id));
        }

        return Ok(detail);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var (detail, error) = await _commandService.CancelAsync(id, cancellationToken);
        return detail is null ? UnprocessableEntity(new { error }) : Ok(detail);
    }

    [HttpGet("{id:guid}/artifacts/{artifactId:guid}/download")]
    public async Task<IActionResult> DownloadArtifact(Guid id, Guid artifactId, CancellationToken cancellationToken)
    {
        var detail = await _commandService.GetAsync(id, cancellationToken);
        if (detail is null)
        {
            return NotFound();
        }

        var artifact = detail.Artifacts.FirstOrDefault(a => a.Id == artifactId);
        if (artifact is null)
        {
            return NotFound();
        }

        var repoRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", ".."));
        var fullPath = Path.GetFullPath(Path.Combine(repoRoot, artifact.RelativePath.Replace('/', Path.DirectorySeparatorChar)));
        var storageRoot = Path.GetFullPath(Path.Combine(repoRoot, "storage"));
        if (!fullPath.StartsWith(storageRoot, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        return PhysicalFile(fullPath, artifact.ContentType, artifact.FileName);
    }
}