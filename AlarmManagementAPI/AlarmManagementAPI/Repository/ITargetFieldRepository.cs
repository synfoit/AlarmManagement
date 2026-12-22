using AlarmManagementAPI.Entity;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
namespace AlarmManagementAPI.Repository
{
    public interface ITargetFieldRepository
    {
        Task<List<TargetField>> GetAllAsync(bool? isActive = null);
        Task<TargetField?> GetByIdAsync(int id);
        Task<int> CreateAsync(TargetFieldSaveDto dto);
        Task<bool> UpdateAsync(int id, TargetFieldSaveDto dto);
        Task<bool> SoftDeleteAsync(int id, string? user);   // IsActive = 0
        Task<bool> DeleteAsync(int id);                     // physical delete
    }



    public class TargetFieldRepository : ITargetFieldRepository
    {
        private readonly string _connectionString;

        public TargetFieldRepository(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("SynfoAlarmConfiguration")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        }

        // ---------- READ (all) ----------
        public async Task<List<TargetField>> GetAllAsync(bool? isActive = null)
        {
            var list = new List<TargetField>();

            const string sql = @"
            SELECT TargetFieldId, TargetFieldName,TargetFiledDataType, IsActive,
                   CreateDate, CreateBy, UpdateBy, UpdateDate
            FROM   dbo.TargetField
            WHERE  (@IsActive IS NULL OR IsActive = @IsActive)
            ORDER BY TargetFieldId";

            await using var con = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = (object?)isActive ?? DBNull.Value;

            await con.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                list.Add(Map(reader));

            return list;
        }

        // ---------- READ (one) ----------
        public async Task<TargetField?> GetByIdAsync(int id)
        {
            const string sql = @"
            SELECT TargetFieldId, TargetFieldName,TargetFiledDataType, IsActive,
                   CreateDate, CreateBy, UpdateBy, UpdateDate
            FROM   dbo.TargetField
            WHERE  TargetFieldId = @Id";

            await using var con = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            await con.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync();
            return await reader.ReadAsync() ? Map(reader) : null;
        }

        // ---------- CREATE ----------
        public async Task<int> CreateAsync(TargetFieldSaveDto dto)
        {
            // Assumes TargetFieldId is an IDENTITY column.
            const string sql = @"
            INSERT INTO dbo.TargetField (TargetFieldName,TargetFiledDataType, IsActive, CreateDate, CreateBy)
            VALUES (@Name,@DataType, @IsActive, GETDATE(), @User);
            SELECT CAST(SCOPE_IDENTITY() AS int);";

            await using var con = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = dto.TargetFieldName;
            cmd.Parameters.Add("@DataType", SqlDbType.NVarChar, 200).Value = dto.TargetFiledDataType;
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = dto.IsActive;
            cmd.Parameters.Add("@User", SqlDbType.NVarChar, 100).Value = (object?)dto.User ?? DBNull.Value;

            await con.OpenAsync();
            return (int)(await cmd.ExecuteScalarAsync())!;
        }

        // ---------- UPDATE ----------
        public async Task<bool> UpdateAsync(int id, TargetFieldSaveDto dto)
        {
            const string sql = @"
            UPDATE dbo.TargetField
            SET    TargetFieldName = @Name,
                     TargetFiledDataType = @DataType,
                   IsActive        = @IsActive,
                   UpdateBy        = @User,
                   UpdateDate      = GETDATE()
            WHERE  TargetFieldId   = @Id";

            await using var con = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            cmd.Parameters.Add("@DataType", SqlDbType.NVarChar, 200).Value = dto.TargetFiledDataType;
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = dto.TargetFieldName;
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = dto.IsActive;
            cmd.Parameters.Add("@User", SqlDbType.NVarChar, 100).Value = (object?)dto.User ?? DBNull.Value;

            await con.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // ---------- DELETE (soft) ----------
        public async Task<bool> SoftDeleteAsync(int id, string? user)
        {
            const string sql = @"
            UPDATE dbo.TargetField
            SET    IsActive   = 0,
                   UpdateBy   = @User,
                   UpdateDate = GETDATE()
            WHERE  TargetFieldId = @Id";

            await using var con = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            cmd.Parameters.Add("@User", SqlDbType.NVarChar, 100).Value = (object?)user ?? DBNull.Value;

            await con.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // ---------- DELETE (hard) ----------
        public async Task<bool> DeleteAsync(int id)
        {
            const string sql = "DELETE FROM dbo.TargetField WHERE TargetFieldId = @Id";

            await using var con = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            await con.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // ---------- Mapper ----------
        private static TargetField Map(SqlDataReader r) => new()
        {
            TargetFieldId = r.GetInt32(r.GetOrdinal("TargetFieldId")),
            TargetFieldName = r.GetString(r.GetOrdinal("TargetFieldName")),
            TargetFiledDataType = r.GetString(r.GetOrdinal("TargetFiledDataType")),
            IsActive = !r.IsDBNull(r.GetOrdinal("IsActive")) && r.GetBoolean(r.GetOrdinal("IsActive")),
            CreateDate = r.IsDBNull(r.GetOrdinal("CreateDate")) ? null : r.GetDateTime(r.GetOrdinal("CreateDate")),
            CreateBy = r.IsDBNull(r.GetOrdinal("CreateBy")) ? null : r.GetValue(r.GetOrdinal("CreateBy")).ToString(),
            UpdateBy = r.IsDBNull(r.GetOrdinal("UpdateBy")) ? null : r.GetValue(r.GetOrdinal("UpdateBy")).ToString(),
            UpdateDate = r.IsDBNull(r.GetOrdinal("UpdateDate")) ? null : r.GetDateTime(r.GetOrdinal("UpdateDate"))
        };
    }
}
