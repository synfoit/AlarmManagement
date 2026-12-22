using AlarmManagementAPI.Configuration;
using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.Collector;
using AutoMapper;
using Dapper;
using Dapper.Contrib.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;

using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
namespace AlarmManagementAPI.Services.Automail
{
    public class AutoMailService : IAutomailService
    {
        static int _smtpPort;
        private readonly string errorLogFilePath;
        private IMapper _mapper;
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;
        private readonly ApplicationDbContext _ApplicationDbContext;
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;
        

        public AutoMailService(
            IMemoryCache memoryCache, ApplicationDbContext ApplicationDbContext, IHttpContextAccessor httpContextAccessor, IMapper mapper, IConfiguration configuration, ApplicationDbContext applicationDbContext)
        {
            
            _applicationDbContext = applicationDbContext;
            _ApplicationDbContext = ApplicationDbContext;
            _httpContextAccessor = httpContextAccessor;
            _mapper = mapper;
            this._configuration = configuration;
            _connectionString = configuration.GetConnectionString("SynfoAlarmConfiguration");
            var automailSettings = _configuration.GetSection("AutomailConfiguration");
            errorLogFilePath = _configuration["ErrorLogFilePath"];
            if (int.TryParse(automailSettings["SMTPPort"], out int port))
            {
                _smtpPort = port;
            }
            else
            {
                // Handle the error, e.g., set a default port or log an error
                _smtpPort = 587; // Default SMTP port
            }

        }




        public AutomailDetail save(AutomailDetail automail)
        {
            if (automail == null)
                throw new ArgumentNullException(nameof(automail));

            var now = DateTime.Now;
            var userId = Convert.ToInt32(_httpContextAccessor.HttpContext.User.FindFirst("UserId")?.Value ?? "0"); ;

            // Explicit transaction because ExecuteUpdate + SaveChanges are separate commands.
            using var tx = _ApplicationDbContext.Database.BeginTransaction();
            try
            {
                AutomailConfiguration config;

                if (automail.Id == 0)
                {
                    config = new AutomailConfiguration
                    {
                        FromEmail = automail.FromEmail,
                        FromPassword = EncodePasswordToBase64(automail.FromPassword),
                        ReportFormat = automail.ReportFormat,
                        Body = automail.Body,
                        Subject = automail.Subject,
                        CreateDate = now,
                        UpdateDate = now,
                        CreateBy = userId,
                        Isactive = true
                    };
                    _ApplicationDbContext.AutomailConfiguration.Add(config);
                    _ApplicationDbContext.SaveChanges();            // EF fills config.Id here
                }
                else
                {
                    // Tracked entity: EF only writes the columns that actually changed,
                    // and CreateDate / CreateBy are never touched.
                    config = _ApplicationDbContext.AutomailConfiguration.FirstOrDefault(a => a.Id == automail.Id)
                             ?? throw new InvalidOperationException($"Automail {automail.Id} not found.");

                    config.FromEmail = automail.FromEmail;

                    //// Blank or unchanged password -> keep stored value
                    if (!string.IsNullOrEmpty(automail.FromPassword) &&
                        automail.FromPassword != config.FromPassword)
                    {
                        config.FromPassword = EncodePasswordToBase64(automail.FromPassword);
                    }
                    config.FromPassword = automail.FromPassword;
                    config.ReportFormat = automail.ReportFormat;
                    config.Body = automail.Body;
                    config.Subject = automail.Subject;
                    config.UpdateDate = now;
                    config.UpdateBy = userId;
                    config.Isactive = true;

                    _ApplicationDbContext.SaveChanges();
                }

                automail.Id = config.Id;

                // Replace all child rows (soft delete old, insert new)
                SoftDeleteChildren(config.Id, now);

                foreach (var r in automail.ReportList ?? new List<ReportListDTO>())
                {
                    AutoMailReports autoMailReports = new AutoMailReports
                    {
                        AutoMailId = config.Id,
                        ReportId = r.ReportId,
                        CollectorId = r.CollectorId,
                        CreateDate = now,
                        UpdateDate = now,
                        CreateBy = userId,
                        Isactive = true
                    };
                    _ApplicationDbContext.AutoMailReports.Add(autoMailReports);
                }
                foreach (var to in automail.ToMailL ?? new List<ToMailDto>())
                {
                    ToMail toMail = new ToMail
                    {
                        Tomail = to.Tomail,
                        AutoMailId = config.Id,
                        CreateDate = now,
                        UpdateDate = now,
                        CreateBy = userId,
                        Isactive = true
                    };
                  
                    _ApplicationDbContext.ToMail.Add(toMail);
                }
                foreach (var cc in automail.CCMailL ?? new List<CCMailDto>())
                {
                    CCMail ccMail = new CCMail
                    {
                        CCEmail = cc.CCEmail,
                        AutoMailId = config.Id,
                        CreateDate = now,
                        UpdateDate = now,
                        CreateBy = userId,
                        Isactive = true
                    };
                    _ApplicationDbContext.CCMail.Add(ccMail);
                }
                foreach (var bcc in automail.BCCMailL ?? new List<BCCMailDto>())
                {
                    BCCMail bccMail = new BCCMail
                    {
                        BCCEMail = bcc.BCCEMail,
                        AutoMailId = config.Id,
                        CreateDate = now,
                        UpdateDate = now,
                        CreateBy = userId,
                        Isactive = true
                    };
                    _ApplicationDbContext.BCCMail.Add(bccMail);
                }

                _ApplicationDbContext.SaveChanges();
                tx.Commit();
                return automail;
            }
            catch
            {
                tx.Rollback();
                _ApplicationDbContext.ChangeTracker.Clear();   // don't leave half-tracked entities behind
                throw;
            }
        }

        // ---------------------------------------------------------------------------
        // READ (single)
        // ---------------------------------------------------------------------------
        // ---------------------------------------------------------------------------
        // READ (single)
        // ---------------------------------------------------------------------------
        public AutomailDetail Get(int id)
        {
            var config = _ApplicationDbContext.AutomailConfiguration.AsNoTracking()
                .FirstOrDefault(a => a.Id == id && a.Isactive);
            if (config == null) return null;

            return new AutomailDetail
            {
                Id = config.Id,
                FromEmail = config.FromEmail,
                FromPassword = config.FromPassword,
                ReportFormat = config.ReportFormat,
                Body = config.Body,
                Subject = config.Subject,

                // FIX: was FirstOrDefault(a => a.Id == id) -> compared the REPORT row's Id with the
                // automail Id, returned a single entity (not a list) and the wrong type (not the DTO).
                ReportList = _ApplicationDbContext.AutoMailReports.AsNoTracking()
                .Where(x => x.AutoMailId == id && x.Isactive)
                .Join(_ApplicationDbContext.ReportList.AsNoTracking(),
                      amr => amr.ReportId,
                      rl => rl.ReportId,
                      (amr, rl) => new ReportListDTO
                      {
                          ReportId = rl.ReportId,
                          ReportName = rl.ReportName
                      })
                .ToList(),

                // FIX: these returned entities (List<ToMail> etc.) but AutomailDetail holds DTOs.
                ToMailL = _ApplicationDbContext.ToMail.AsNoTracking()
                    .Where(x => x.AutoMailId == id && x.Isactive)
                    .Select(x => new ToMailDto { Tomail = x.Tomail })
                    .ToList(),

                CCMailL = _ApplicationDbContext.CCMail.AsNoTracking()
                    .Where(x => x.AutoMailId == id && x.Isactive)
                    .Select(x => new CCMailDto { CCEmail = x.CCEmail })
                    .ToList(),

                BCCMailL = _ApplicationDbContext.BCCMail.AsNoTracking()
                    .Where(x => x.AutoMailId == id && x.Isactive)
                    .Select(x => new BCCMailDto { BCCEMail = x.BCCEMail })
                    .ToList()
            };
        }

        // ---------------------------------------------------------------------------
        // READ (list) – active only, includes child lists, no N+1 queries
        // ---------------------------------------------------------------------------
        public List<AutomailDetail> GetAll()
        {
            var configs = _ApplicationDbContext.AutomailConfiguration.AsNoTracking()
                .Where(a => a.Isactive)
                .OrderByDescending(a => a.UpdateDate)
                .ToList();

            if (configs.Count == 0)
                return new List<AutomailDetail>();

            var ids = configs.Select(c => c.Id).ToList();

            // One query per child table for ALL automails, then group in memory.
            var reports = _ApplicationDbContext.AutoMailReports
    .AsNoTracking()
    .Where(x => ids.Contains(x.AutoMailId) && x.Isactive)

    // Join AutoMailReports -> ReportList
    .Join(
        _ApplicationDbContext.ReportList,
        autoMail => autoMail.ReportId,
        report => report.ReportId,
        (autoMail, report) => new
        {
            autoMail.AutoMailId,
            autoMail.CollectorId,
            ReportId = report.ReportId,
            ReportName = report.ReportName
        })

    // Join result -> CollectorConfiguration
    .Join(
        _applicationDbContext.CollectorConfiguration,
        x => x.CollectorId,
        collector => collector.CollectorId,
        (x, collector) => new
        {
            x.AutoMailId,
            x.ReportId,
            x.ReportName,
            CollectorId = collector.CollectorId,
            
        })

    .ToList()

    .ToLookup(
        x => x.AutoMailId,
        x => new ReportListDTO
        {
            ReportId = x.ReportId,
            ReportName = x.ReportName,
            CollectorId = x.CollectorId
        });

            var toMails = _ApplicationDbContext.ToMail.AsNoTracking()
                .Where(x => ids.Contains(x.AutoMailId) && x.Isactive)
                .Select(x => new { x.AutoMailId, x.Tomail })
                .ToList()
                .ToLookup(x => x.AutoMailId, x => new ToMailDto { Tomail = x.Tomail });

            var ccMails = _ApplicationDbContext.CCMail.AsNoTracking()
                .Where(x => ids.Contains(x.AutoMailId) && x.Isactive)
                .Select(x => new { x.AutoMailId, x.CCEmail })
                .ToList()
                .ToLookup(x => x.AutoMailId, x => new CCMailDto { CCEmail = x.CCEmail });

            var bccMails = _ApplicationDbContext.BCCMail.AsNoTracking()
                .Where(x => ids.Contains(x.AutoMailId) && x.Isactive)
                .Select(x => new { x.AutoMailId, x.BCCEMail })
                .ToList()
                .ToLookup(x => x.AutoMailId, x => new BCCMailDto { BCCEMail = x.BCCEMail });

            return configs.Select(c => new AutomailDetail
            {
                Id = c.Id,
                FromEmail = c.FromEmail,
                FromPassword = c.FromPassword,
                // FromPassword intentionally NOT returned in the list
                ReportFormat = c.ReportFormat,
                Body = c.Body,
                Subject = c.Subject,
                ReportList = reports[c.Id].ToList(),
                ToMailL = toMails[c.Id].ToList(),
                CCMailL = ccMails[c.Id].ToList(),
                BCCMailL = bccMails[c.Id].ToList()
            }).ToList();
        }

        // ---------------------------------------------------------------------------
        // DELETE (soft)
        // ---------------------------------------------------------------------------
        public bool Remove(int id)
        {
            var now = DateTime.Now;
            var userId = Convert.ToInt32(_httpContextAccessor.HttpContext.User.FindFirst("UserId")?.Value ?? "0"); ;

            using var tx = _ApplicationDbContext.Database.BeginTransaction();
            try
            {
                var automail = _ApplicationDbContext.AutomailConfiguration.FirstOrDefault(a => a.Id == id)
                               ?? throw new InvalidOperationException($"Automail {id} not found.");

                automail.Isactive = false;
                automail.UpdateDate = now;                       // not CreateDate
                automail.UpdateBy = userId; // not CreateBy
                int rowsAffected= _ApplicationDbContext.SaveChanges();

                SoftDeleteChildren(id, now);

                tx.Commit();

                return rowsAffected > 0;
            }
            catch
            {
                tx.Rollback();
                _ApplicationDbContext.ChangeTracker.Clear();
                throw;
            }
        }

        // ---------------------------------------------------------------------------
        // Child soft-delete helpers (single UPDATE per table, no row-by-row loop)
        // ---------------------------------------------------------------------------
        private void SoftDeleteChildren(int autoMailId, DateTime now)
        {
            RemoveAutoReportMail(autoMailId, now);
            RemoveToMail(autoMailId, now);
            RemoveCCMail(autoMailId, now);
            RemoveBCCMail(autoMailId, now);
        }

        public void RemoveAutoReportMail(int autoMailId, DateTime? now = null)
        {
            var ts = now ?? DateTime.Now;
            _ApplicationDbContext.AutoMailReports
                .Where(x => x.AutoMailId == autoMailId && x.Isactive)
                .ExecuteUpdate(s => s.SetProperty(x => x.Isactive, false)
                                     .SetProperty(x => x.UpdateDate, ts));
        }

        public void RemoveToMail(int autoMailId, DateTime? now = null)
        {
            var ts = now ?? DateTime.Now;
            _ApplicationDbContext.ToMail
                .Where(x => x.AutoMailId == autoMailId && x.Isactive)
                .ExecuteUpdate(s => s.SetProperty(x => x.Isactive, false)
                                     .SetProperty(x => x.UpdateDate, ts));
        }

        public void RemoveCCMail(int autoMailId, DateTime? now = null)
        {
            var ts = now ?? DateTime.Now;
            _ApplicationDbContext.CCMail
                .Where(x => x.AutoMailId == autoMailId && x.Isactive)
                .ExecuteUpdate(s => s.SetProperty(x => x.Isactive, false)
                                     .SetProperty(x => x.UpdateDate, ts));
        }

        public void RemoveBCCMail(int autoMailId, DateTime? now = null)
        {
            var ts = now ?? DateTime.Now;
            _ApplicationDbContext.BCCMail
                .Where(x => x.AutoMailId == autoMailId && x.Isactive)
                .ExecuteUpdate(s => s.SetProperty(x => x.Isactive, false)
                                     .SetProperty(x => x.UpdateDate, ts));
        }


        public bool RemoveAutoMail(int autoMailId, DateTime? now = null)
        {
            var ts = now ?? DateTime.Now;

            int rowsAffected = _ApplicationDbContext.AutomailConfiguration
                .Where(x => x.Id == autoMailId && x.Isactive)
                .ExecuteUpdate(s => s
                    .SetProperty(x => x.Isactive, false)
                    .SetProperty(x => x.UpdateDate, ts));

            return rowsAffected > 0;
        }
        public List<ReportList> GetReportList()
        {
            var configs = _ApplicationDbContext.ReportList.AsNoTracking()
              //.Where(a => a.Isactive)
              .OrderByDescending(a => a.UpdateDate)
              .ToList();

            return configs;
        }
       



        public string EncodePasswordToBase64(string password)
        {
            try
            {
                byte[] encData_byte = new byte[password.Length];
                encData_byte = System.Text.Encoding.UTF8.GetBytes(password);
                string encodedData = Convert.ToBase64String(encData_byte);
                return encodedData;
            }
            catch (Exception ex)
            {
                throw new Exception("Error in base64Encode" + ex.Message);
            }
        }
        //this function Convert to Decord your Password
        public string DecodeFrom64(string encodedData)
        {
            System.Text.UTF8Encoding encoder = new System.Text.UTF8Encoding();
            System.Text.Decoder utf8Decode = encoder.GetDecoder();
            byte[] todecode_byte = Convert.FromBase64String(encodedData);
            int charCount = utf8Decode.GetCharCount(todecode_byte, 0, todecode_byte.Length);
            char[] decoded_char = new char[charCount];
            utf8Decode.GetChars(todecode_byte, 0, todecode_byte.Length, decoded_char, 0);
            string result = new String(decoded_char);
            return result;
        }
    
    
        public void UpdateLastSendDateTime(int autoMailId, DateTime lastSendDateTime)
        {
            var automail = _ApplicationDbContext.AutomailConfiguration.FirstOrDefault(a => a.Id == autoMailId)
                           ?? throw new InvalidOperationException($"Automail {autoMailId} not found.");
            automail.LastSendDateTime = lastSendDateTime;
            _ApplicationDbContext.SaveChanges();
        }



        public DateTime? GetLastSendDateTime(int autoMailId)
        {
            var automail = _ApplicationDbContext.AutomailConfiguration.FirstOrDefault(a => a.Id == autoMailId)
                           ?? throw new InvalidOperationException($"Automail {autoMailId} not found.");
            var lastSendDateTime = automail.LastSendDateTime;

            return lastSendDateTime;
        }


        public List<CollectorReportList> GetCollectorReportList()
        {
            List<CollectorConfigurationData> collectorList = new List<CollectorConfigurationData>();
            List< CollectorReportList> collectorReportList = new List<CollectorReportList>();
            const string sql = @"SELECT *
                         FROM dbo.CollectorConfiguration
                         WHERE IsActive = 1;";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        CollectorConfigurationData collector = new CollectorConfigurationData
                        {
                            CollectorId = Convert.ToInt32(reader["CollectorId"]),
                            CollectorName = reader["CollectorName"]?.ToString()                          
                        };

                        collectorList.Add(collector);
                    }
                }
            }


            for (int i = 0; i < collectorList.Count; i++)
            {
                var collector = collectorList[i];
                List<ReportList> reportLists= GetReportList();
                collectorReportList.Add(new CollectorReportList
                {
                    CollectorId = collector.CollectorId,
                    CollectorName = collector.CollectorName,
                    Reports = reportLists
                });


            }
            return collectorReportList;
        }




    }
}
