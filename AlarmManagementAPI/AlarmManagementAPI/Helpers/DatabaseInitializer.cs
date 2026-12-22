using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Entity;

namespace AlarmManagementAPI.Helpers
{
    public static class DatabaseInitializer
    {
        public static void Initialize(ApplicationDbContext context)
        {
            {
                // Apply any pending migrations
               //context.Database.Migrate();

                // Check if the User table is empty
                if (!context.UserMaster.Any())
                {
                    // Create a default user with SuperAdmin role and all permissions
                    var defaultUser = new UserMaster
                    {
                        FirstName = "Servilink",
                        LastName = "Servilink",                       
                        Email = "Synfo@servilinksystems.com",
                        Phone = "9265443644",
                        Role = "SuperAdmin",
                        Username = "Servilink",
                        Password = "Servilink@123".ToMD5Hash(), // Hash password appropriately in production
                    };

                    context.UserMaster.Add(defaultUser);
                    context.SaveChanges();

                    
                }
            }
        }
    }
}


