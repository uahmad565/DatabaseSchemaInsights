using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using DatabaseSchemaInsights.Infrastructure;
using DatabaseSchemaInsights.Services;
using DatabaseSchemaInsights.Tasks;
using DatabaseSchemaInsights.Models;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables()
    .Build();

var sqlConnectionString = configuration.GetConnectionString("DefaultConnection");
var snowflakeConnectionString = configuration.GetConnectionString("SnowflakeConnection");
var commandTimeout = configuration.GetValue<int?>("CommandTimeoutSeconds") ?? 30;
var outputPath = PathHelper.ResolveOutputPath(configuration.GetValue<string>("OutputPath"));
var taskOptions = configuration.GetSection("Tasks").Get<TaskOptions>() ?? new TaskOptions();

using var logger = new DualLogger(outputPath);

if (string.IsNullOrWhiteSpace(sqlConnectionString))
{
    logger.WriteLine("Connection string 'DefaultConnection' is missing from appsettings.json or environment variables.");
    return;
}

using var sqlConnection = new SqlConnection(sqlConnectionString);
await sqlConnection.OpenAsync();

var sqlMetadata = new SqlMetadataService(sqlConnection, commandTimeout);
SnowflakeMetadataService? snowflakeMetadata = null;
if (taskOptions.RunCompareSnowflake)
{
    if (string.IsNullOrWhiteSpace(snowflakeConnectionString))
    {
        logger.WriteLine("Connection string 'SnowflakeConnection' is missing from appsettings.json or environment variables.");
        return;
    }

    snowflakeMetadata = new SnowflakeMetadataService(snowflakeConnectionString!, commandTimeout, logger);
}

if (!taskOptions.RunEmptyTables && !taskOptions.RunKeysAndWatermarks && !taskOptions.RunCompareSnowflake)
{
    logger.WriteLine("No tasks enabled in configuration (Tasks section). Nothing to run.");
    return;
}

if (taskOptions.RunEmptyTables)
{
    var emptyTask = new EmptyTablesTask(sqlMetadata, logger);
    await emptyTask.ExecuteAsync();
}

if (taskOptions.RunKeysAndWatermarks)
{
    var keysTask = new KeysAndWatermarksTask(sqlMetadata, logger);
    await keysTask.ExecuteAsync();
}

if (taskOptions.RunCompareSnowflake && snowflakeMetadata is not null)
{
    var compareTask = new MissingTablesSnowflakeTask(sqlMetadata, snowflakeMetadata, logger);
    await compareTask.ExecuteAsync();
}

logger.WriteLine("All tasks completed.");

