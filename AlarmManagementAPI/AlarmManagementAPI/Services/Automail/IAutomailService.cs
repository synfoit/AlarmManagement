using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.Services.Automail
{
    public interface IAutomailService
    {
        AutomailDetail save(AutomailDetail automail);
        AutomailDetail Get(int id);
        List<AutomailDetail> GetAll();
        List<ReportList> GetReportList();

        List<CollectorReportList> GetCollectorReportList();

        bool Remove(int id);
    }
}
