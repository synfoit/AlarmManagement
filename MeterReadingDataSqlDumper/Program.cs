using MeterReadingDataSqlDumper;
using System.Data.SqlClient;

IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureServices(services =>
    {
        var provider = services.BuildServiceProvider();
        var configuration = provider.GetService<IConfiguration>();
        services.AddSingleton(new SqlConnection(configuration.GetConnectionString("DriveDetailDataSource")));
        services.AddSingleton<QueryDependency>();
        services.AddHostedService<Worker>();
    })
    .Build();

await host.RunAsync();
