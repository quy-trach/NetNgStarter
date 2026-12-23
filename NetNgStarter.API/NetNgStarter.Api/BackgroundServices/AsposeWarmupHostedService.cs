using System.Diagnostics;
using NetNgStarter.Application.Common.Utilities;

namespace NetNgStarter.Api.BackgroundServices;

public sealed class AsposeWarmupHostedService(ILogger<AsposeWarmupHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Yield briefly so Kestrel finishes binding ports before background warm-up starts
            await Task.Delay(TimeSpan.FromMilliseconds(300), stoppingToken);

            var sw = Stopwatch.StartNew();
            await Task.Run(AsposeUtility.WarmUp, stoppingToken);
            sw.Stop();

            logger.LogInformation(
                "Aspose.Cells & SkiaSharp export pipeline warmed up in {ElapsedMs} ms.",
                sw.ElapsedMilliseconds);
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown during startup
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Aspose.Cells background warm-up failed; export will initialize lazily on first request.");
        }
    }
}
