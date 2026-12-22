using AlarmManagementAPI.Entity;

namespace AlarmManagementAPI.Configuration
{
    public class UserContext
    {
        public string UserToken { get; set; }
        public UserMaster LoggedUser { get; set; }

        public bool HasRole(string designation)
        {
            return LoggedUser?.Role.ToLower() == designation.ToLower();
        }

        public DateTime? LicenseEndDate { get; set; }
    }
}