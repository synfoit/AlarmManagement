using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.VisualBasic;
using OpcRcw.Dx;
using System;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Reflection.PortableExecutable;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace OPCAEDriver
{
    public class QueryDependency
    {
        private readonly string _cs;
        public QueryDependency(IConfiguration configuration)
        {
            _cs = configuration.GetConnectionString("DriveDetailDataSource");
        }


        private List<CollectorConfigDTO> OpcConnectionString = new();

        public List<CollectorConfigDTO> GetCollectorConfigs()
        {
            return OpcConnectionString;
        }
        public async Task FillTagsData(CancellationToken stoppingToken)
        {
            try
            {
                OpcConnectionString = new List<CollectorConfigDTO>();

                await using var conn = new SqlConnection(_cs);
                await conn.OpenAsync(stoppingToken);

                string sqlQuery = await File.ReadAllTextAsync(
                    "TagsSQLQuery.txt",
                    stoppingToken);

                await using var command = new SqlCommand(sqlQuery, conn);

                await using var reader = await command.ExecuteReaderAsync(
                    stoppingToken);

                int collectorIdOrdinal =
                    reader.GetOrdinal("CollectorId");

                int collectorNameOrdinal =
                    reader.GetOrdinal("CollectorName");

                int connectionJsonOrdinal =
                    reader.GetOrdinal("ConnectionJson");

                while (await reader.ReadAsync(stoppingToken))
                {
                    var collectorConfigDTO = new CollectorConfigDTO
                    {
                        CollectorId = reader.IsDBNull(collectorIdOrdinal)
                            ? 0
                            : reader.GetInt32(collectorIdOrdinal),

                        CollectorName = reader.IsDBNull(collectorNameOrdinal)
                            ? string.Empty
                            : reader.GetString(collectorNameOrdinal),

                        ConnectionJson = reader.IsDBNull(connectionJsonOrdinal)
                            ? string.Empty
                            : reader.GetString(connectionJsonOrdinal)
                    };

                    OpcConnectionString.Add(collectorConfigDTO);
                }

                Console.WriteLine(
                    $"Loaded {OpcConnectionString.Count} collector configurations.");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("FillTagsData cancelled.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FillTagsData Error: {ex}");
            }
        }
        
    }
}
