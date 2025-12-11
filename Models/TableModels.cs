namespace DatabaseSchemaInsights.Models;

public record TableIdentifier(string Schema, string Table)
{
    public string FullName => $"[{Schema}].[{Table}]";
}

public record TableRowCount(string Schema, string Table, long RowCount)
{
    public string FullName => $"[{Schema}].[{Table}]";
}

public record SqlTableInfo(string Schema, string TableName, string TableType)
{
    public string FullName => $"[{Schema}].[{TableName}]";
}

public record SnowflakeTableInfo(string Schema, string TableName, string TableType, string? Comment, DateTimeOffset? Created, DateTimeOffset? LastAltered)
{
    public string FullName => $"[{Schema}].[{TableName}]";
}

