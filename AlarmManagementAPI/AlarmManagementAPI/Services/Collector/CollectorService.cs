using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Helpers;
using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services;
using AlarmManagementAPI.Services.Collector;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Reflection;


namespace AlarmManagementAPI.Services.Collector
{
    public class CollectorService : ICollectorService
    {
        readonly IConfiguration _configuration;
        private readonly DestinationDbContext _destinationDbContext;
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly string destinationConnection;
        public CollectorService(IConfiguration configuration, ApplicationDbContext applicationDbContext, IHttpContextAccessor httpContextAccessor, DestinationDbContext destinationDbContext)
        {
            _configuration = configuration;
            _applicationDbContext = applicationDbContext;
            _httpContextAccessor = httpContextAccessor;
            _destinationDbContext = destinationDbContext;
            destinationConnection = _configuration.GetConnectionString("DefaultConnection");
        }

        public Task<IEnumerable<SQLServerConfiguration>> GetAllAsync()
        {
            return Task.FromResult<IEnumerable<SQLServerConfiguration>>(_applicationDbContext.SQLServerConfigurations.Where(x => x.IsActive).ToList());
        }

        public Task<SQLServerConfiguration?> GetByIdAsync(int id)
        {
            var config = _applicationDbContext.SQLServerConfigurations.FirstOrDefault(c => c.Id == id);
            return Task.FromResult(config);
        }

        public Task<bool> DeleteAsync(int id)
        {
            var config = _applicationDbContext.SQLServerConfigurations.FirstOrDefault(c => c.Id == id);
            if (config != null)
            {
                config.IsActive = false;
                _applicationDbContext.SQLServerConfigurations.Update(config);
                _applicationDbContext.SaveChanges();
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }
        public Task<SQLServerConfiguration> AddOrUpdateAsync(SQLServerConfiguration config)
        {

            if (config.Id == 0)
            {
                var existingConfig = _applicationDbContext.SQLServerConfigurations.FirstOrDefault(c => c.SeverName == config.SeverName && c.DatabaseName == config.DatabaseName && c.TableName == config.TableName);

                if (existingConfig != null)
                    return null;

                config.IsActive = true;
                config.CreatedDate = DateTime.Now;
                var Id = _applicationDbContext.SQLServerConfigurations.Add(config);
                _applicationDbContext.SaveChanges();

                return Task.FromResult(config);
            }
            else
            {
                var existingConfig = _applicationDbContext.SQLServerConfigurations.FirstOrDefault(c => c.Id == config.Id);

                if (existingConfig != null)
                {
                    existingConfig.SeverName = config.SeverName;
                    existingConfig.DatabaseName = config.DatabaseName;
                    existingConfig.TableName = config.TableName;
                    existingConfig.UserName = config.UserName;
                    existingConfig.Password = config.Password;
                    existingConfig.IsActive = config.IsActive;
                }
                _applicationDbContext.SQLServerConfigurations.Update(existingConfig);
                _applicationDbContext.SaveChanges();

                return Task.FromResult(existingConfig);

            }

        }

        public async Task<(bool Success, string Message)> TestConnectionAsync(SQLServerConfiguration config)
        {
            try
            {
                var connectionString = $"Server={config.SeverName};Database={config.DatabaseName};User Id={config.UserName};Password={config.Password};";
                using (var connection = new System.Data.SqlClient.SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    return (true, "Connection successful");
                }
            }
            catch (Exception ex)
            {
                return (false, $"Connection failed: {ex.Message}");
            }
        }


        public async Task<List<ColumnInfo>> GetSourceColumns(int collectorId)
        {
            SQLServerConfiguration config = await GetByIdAsync(collectorId);

            string connectionString =
                $"Server={config.SeverName};Database={config.DatabaseName};User Id={config.UserName};Password={config.Password};TrustServerCertificate=True;";

            List<ColumnInfo> columns = new();

            using SqlConnection con = new SqlConnection(connectionString);

            await con.OpenAsync();

            string sql =
            @"SELECT COLUMN_NAME,
             DATA_TYPE,
             IS_NULLABLE
      FROM INFORMATION_SCHEMA.COLUMNS
      WHERE TABLE_NAME=@Table
      ORDER BY ORDINAL_POSITION";

            SqlCommand cmd = new(sql, con);

            cmd.Parameters.AddWithValue("@Table", config.TableName);

            SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                columns.Add(new ColumnInfo
                {
                    ColumnName = reader["COLUMN_NAME"].ToString(),
                    DataType = reader["DATA_TYPE"].ToString(),
                    IsNullable = reader["IS_NULLABLE"].ToString() == "YES"
                });
            }

            return columns;
        }

        public async Task<string> SelectStatement(int id)
        {
            SQLServerConfiguration result = await GetByIdAsync(id);

            if (result == null)
                return string.Empty;

            string connectionString =
                $"Server={result.SeverName};Database={result.DatabaseName};User Id={result.UserName};Password={result.Password};TrustServerCertificate=True;";

            var columnNames = new List<string>();

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                await con.OpenAsync();

                string sql = @"
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = @TableName
            ORDER BY ORDINAL_POSITION";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@TableName", result.TableName);

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            columnNames.Add($"{reader["COLUMN_NAME"]}");
                        }
                    }
                }
            }

            if (columnNames.Count == 0)
                return string.Empty;

            return $"SELECT {string.Join(", ", columnNames)} FROM [{result.TableName}]";
        }
        public async Task<List<ColumnInfo>> GetDestinationTableColumns()
        {
            string schema = "dbo";
            List<ColumnInfo> columns = new();

            using SqlConnection con = new SqlConnection(destinationConnection);

            await con.OpenAsync();

            string sql = @"
        SELECT
            COLUMN_NAME,
            DATA_TYPE,
            IS_NULLABLE
        FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_SCHEMA = @Schema
          AND TABLE_NAME = @TableName
        ORDER BY ORDINAL_POSITION";

            using SqlCommand cmd = new SqlCommand(sql, con);

            cmd.Parameters.AddWithValue("@Schema", schema);
            cmd.Parameters.AddWithValue("@TableName", "RawAlarmEvent");

            using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                columns.Add(new ColumnInfo
                {
                    ColumnName = reader["COLUMN_NAME"].ToString(),
                    DataType = reader["DATA_TYPE"].ToString(),
                    IsNullable = reader["IS_NULLABLE"].ToString() == "YES"
                });
            }

            return columns;
        }


        public async Task<string> saveCollectorData(string selectStatement, int collectorId)
        {
            SQLServerConfiguration result = await GetByIdAsync(collectorId);



            return "";
        }   
        public async Task<int> SaveCollectorFieldMapping(List<CollectorFieldMapping> mappingDto)
        {
            _applicationDbContext.CollectorFieldMapping.AddRange(mappingDto);
            return await _applicationDbContext.SaveChangesAsync(); // returns number of rows affected
        }

       
    }
}