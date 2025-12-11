namespace DatabaseSchemaInsights.Models;

public class TaskOptions
{
    public bool RunEmptyTables { get; init; } = true;
    public bool RunKeysAndWatermarks { get; init; } = true;
    public bool RunCompareSnowflake { get; init; } = true;
}

