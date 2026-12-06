using GroupRide.Domain.Enums;
using GroupRide.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GroupRide.Api.Services;

/// <summary>
/// Sweeps active rides every 10 seconds to detect cellular dead-zone staleness (>30s Stale, >60s Offline)
/// even when no incoming location pings arrive.
/// </summary>
public sealed class StalenessMonitorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CohesionBroadcastHelper _cohesionHelper;
    private readonly ILogger<StalenessMonitorService> _logger;

    public StalenessMonitorService(
        IServiceScopeFactory scopeFactory,
        CohesionBroadcastHelper cohesionHelper,
        ILogger<StalenessMonitorService> logger)
    {
        _scopeFactory = scopeFactory;
        _cohesionHelper = cohesionHelper;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var liveRides = await db.Rides
                    .Include(r => r.Members).ThenInclude(m => m.User)
                    .Where(r => r.Status == RideStatus.Live)
                    .ToListAsync(stoppingToken);

                foreach (var ride in liveRides)
                {
                    await _cohesionHelper.EvaluateAndBroadcastAsync(db, ride, persistDb: true, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "StalenessMonitorService sweep failed");
            }
        }
    }
}
