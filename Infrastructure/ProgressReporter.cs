using DatabaseSchemaInsights.Infrastructure;

namespace DatabaseSchemaInsights.Infrastructure;

public static class ProgressReporter
{
    public static void Report(int processed, int total, DualLogger logger)
    {
        var percent = total == 0 ? 100 : (int)Math.Round(processed * 100.0 / total);
        var progressText = $"Progress: {processed}/{total} ({percent}%)";
        logger.WriteProgress(progressText);
    }
}

