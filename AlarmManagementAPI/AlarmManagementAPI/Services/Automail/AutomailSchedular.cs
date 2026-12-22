using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.Collector;
using System.Net;
using System.Net.Mail;

namespace AlarmManagementAPI.Services.Automail
{
    public class AutomailSchedular
    {
        private readonly ILogger<AutomailSchedular> _logger;
        private readonly AutoMailService _autoMailService;
        private readonly IConfiguration _configuration;
        private readonly CollectorConfigurationService _CollectorConfiguration;
        public AutomailSchedular(ILogger<AutomailSchedular> logger, AutoMailService autoMailService, IConfiguration configuration, CollectorConfigurationService CollectorConfigurationService)
        {
            _logger = logger;
            _autoMailService = autoMailService;
            _configuration = configuration;
            _CollectorConfiguration = CollectorConfigurationService;
        }

        public async Task SendAutomail()
        {
            List<AutomailDetail> automailDetails = _autoMailService.GetAll();

            DateTime today = DateTime.Today;

            string reportRootFolder = _configuration["AlarmReport:OutputFolder"];

            foreach (var automail in automailDetails)
            {
                try
                {
                    var pdfFiles = new List<string>();

                    
                    DateTime? lastSendDateTime = _autoMailService.GetLastSendDateTime(automail.Id);
                    foreach (var report in automail.ReportList ?? new List<ReportListDTO>())
                    {
                        if (string.IsNullOrWhiteSpace(report.ReportName))
                            continue;
                        var CollectorConfiguration = await _CollectorConfiguration.GetByIdAsync(report.CollectorId);


                        string reportFolderPath = Path.Combine(
                            reportRootFolder,
                            CollectorConfiguration.CollectorName,
                            report.ReportName);

                        if (!Directory.Exists(reportFolderPath))
                        {
                            Console.WriteLine(
                                $"Report folder not found: {reportFolderPath}");

                            continue;
                        }

                        // Get all PDF files from report folder
                        string[] files = Directory.GetFiles(
                            reportFolderPath,
                            "*.pdf",
                            SearchOption.TopDirectoryOnly);

                        foreach (string file in files)
                        {
                            DateTime fileDate = File.GetLastWriteTime(file);

                            // Only yesterday's reports
                            if (fileDate.Date == today && (lastSendDateTime == null || fileDate > lastSendDateTime))
                            {
                                if (!pdfFiles.Contains(file))
                                {
                                    pdfFiles.Add(file);
                                }
                            }
                        }
                    }

                    // ============================================
                    // 2. No reports found
                    // ============================================

                    if (pdfFiles.Count == 0)
                    {
                        Console.WriteLine(
                            $"No reports found for Automail Id: {automail.Id}");

                        continue;
                    }

                    // ============================================
                    // 3. Send ONE email with ALL reports
                    // ============================================

                    await SendReportEmailAsync(
                        automail,
                        pdfFiles);

                    Console.WriteLine(
                        $"Automail sent successfully. " +
                        $"AutomailId: {automail.Id}, " +
                        $"Reports: {pdfFiles.Count}");

                    UpdateLastSendDateTime(automail.Id);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"Automail Id {automail.Id} failed: {ex.Message}");
                }
            }
        }
        public async Task SendReportEmailAsync(
     AutomailDetail automail,
     List<string> pdfFiles)
        {
            if (string.IsNullOrWhiteSpace(automail.FromEmail))
            {
                throw new Exception(
                    $"FromEmail is empty for Automail Id: {automail.Id}");
            }

            // =====================================================
            // SMTP SERVER MAP
            // =====================================================

            var smtpMap = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase)
    {
        { "gmail.com", "smtp.gmail.com" },
        { "outlook.com", "smtp.office365.com" },
        { "hotmail.com", "smtp.office365.com" },
        { "live.com", "smtp.office365.com" },
        { "yahoo.com", "smtp.mail.yahoo.com" },

        // Custom domains
        { "yourdomain.com", "mail.yourdomain.com" },
        { "servilinksystems.com", "smtp.office365.com" },
        { "adityabirla.com", "smtp.office365.com" }
    };

            // =====================================================
            // GET EMAIL DOMAIN
            // =====================================================

            string fromEmail = automail.FromEmail.Trim();

            int atIndex = fromEmail.LastIndexOf('@');

            if (atIndex <= 0 || atIndex == fromEmail.Length - 1)
            {
                throw new Exception(
                    $"Invalid FromEmail: {fromEmail}");
            }

            string domain = fromEmail
                .Substring(atIndex + 1)
                .Trim()
                .ToLowerInvariant();

            // =====================================================
            // GET SMTP SERVER
            // =====================================================

            if (!smtpMap.TryGetValue(domain, out string? smtpServer))
            {
                throw new Exception(
                    $"SMTP server not found for domain: {domain}");
            }

            // =====================================================
            // SMTP PORT
            // =====================================================

            int smtpPort = 587;

            // You can customize ports if required
            if (domain.Equals("gmail.com", StringComparison.OrdinalIgnoreCase))
            {
                smtpPort = 587;
            }
            else if (domain.Equals("yahoo.com", StringComparison.OrdinalIgnoreCase))
            {
                smtpPort = 587;
            }
            else if (
                domain.Equals("outlook.com", StringComparison.OrdinalIgnoreCase) ||
                domain.Equals("hotmail.com", StringComparison.OrdinalIgnoreCase) ||
                domain.Equals("live.com", StringComparison.OrdinalIgnoreCase) ||
                domain.Equals("servilinksystems.com", StringComparison.OrdinalIgnoreCase) ||
                domain.Equals("adityabirla.com", StringComparison.OrdinalIgnoreCase))
            {
                smtpPort = 587;
            }

            // =====================================================
            // CREATE MAIL
            // =====================================================

            using var mail = new MailMessage();

            mail.From = new MailAddress(fromEmail);

            // =====================================================
            // TO
            // =====================================================

            foreach (var to in automail.ToMailL ?? new List<ToMailDto>())
            {
                if (!string.IsNullOrWhiteSpace(to.Tomail))
                {
                    mail.To.Add(to.Tomail.Trim());
                }
            }

            // =====================================================
            // CC
            // =====================================================

            foreach (var cc in automail.CCMailL ?? new List<CCMailDto>())
            {
                if (!string.IsNullOrWhiteSpace(cc.CCEmail))
                {
                    mail.CC.Add(cc.CCEmail.Trim());
                }
            }

            // =====================================================
            // BCC
            // =====================================================

            foreach (var bcc in automail.BCCMailL ?? new List<BCCMailDto>())
            {
                if (!string.IsNullOrWhiteSpace(bcc.BCCEMail))
                {
                    mail.Bcc.Add(bcc.BCCEMail.Trim());
                }
            }

            // =====================================================
            // VALIDATE RECIPIENTS
            // =====================================================

            if (mail.To.Count == 0 &&
                mail.CC.Count == 0 &&
                mail.Bcc.Count == 0)
            {
                throw new Exception(
                    $"No recipients configured for Automail Id: {automail.Id}");
            }

            // =====================================================
            // SUBJECT / BODY
            // =====================================================

            mail.Subject = automail.Subject ?? "Alarm Report";

            mail.Body = automail.Body ?? string.Empty;

            mail.IsBodyHtml = true;

            // =====================================================
            // ATTACH MULTIPLE REPORTS
            // =====================================================

            foreach (var pdfFile in pdfFiles.Distinct())
            {
                if (!File.Exists(pdfFile))
                {
                    Console.WriteLine($"PDF not found: {pdfFile}");
                    continue;
                }

                var fileInfo = new FileInfo(pdfFile);

                Console.WriteLine(
                    $"Attachment: {fileInfo.Name}, " +
                    $"Size: {fileInfo.Length / 1024.0:N2} KB");

                mail.Attachments.Add(new Attachment(pdfFile));
            }

            // =====================================================
            // CREATE SMTP CLIENT
            // =====================================================
            string password= _autoMailService.DecodeFrom64(automail.FromPassword);
            using var smtp = new SmtpClient("smtp.outlook.com")
            {
                Port = smtpPort,
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(
                    fromEmail,
                    password),

                Timeout = 120000
            };

            // =====================================================
            // LOG
            // =====================================================

            _logger.LogInformation(
                $"Sending email for Automail Id: {automail.Id}");

            _logger.LogInformation(
                $"From: {fromEmail}");

            _logger.LogInformation(
                $"SMTP: {smtpServer}:{smtpPort}");

            _logger.LogInformation(
                $"Reports: {pdfFiles.Count}");

            _logger.LogInformation(
                $"TO: {mail.To.Count}, " +
                $"CC: {mail.CC.Count}, " +
                $"BCC: {mail.Bcc.Count}");

            // =====================================================
            // SEND EMAIL
            // =====================================================

            await smtp.SendMailAsync(mail);

            Console.WriteLine(
                $"Email sent successfully for Automail Id: {automail.Id}");
        }


        public void UpdateLastSendDateTime(int automailId)
        {
            var automail = _autoMailService.Get(automailId);
            if (automail != null)
            {
                automail.LastSendDateTime = DateTime.Now;
                _autoMailService.UpdateLastSendDateTime(automail.Id, automail.LastSendDateTime);
            }
        }
    }
}
