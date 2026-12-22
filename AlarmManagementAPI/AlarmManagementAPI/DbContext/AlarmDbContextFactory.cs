//using Microsoft.EntityFrameworkCore;
//using Microsoft.EntityFrameworkCore.Design;
//using System;

//namespace AlarmManagementAPI.DbContext
//{
//    public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
//    {
//        public ApplicationDbContext CreateDbContext(string[] args)
//        {
//            IConfiguration config = new ConfigurationBuilder()
//          .SetBasePath(Path.Combine(Directory.GetCurrentDirectory()))
//          .AddJsonFile("appsettings.json")
//          .Build();
//            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
//            var conn = config.GetConnectionString("AlarmDatabase");
           
//            optionsBuilder.UseSqlServer(conn);
//            return new ApplicationDbContext(optionsBuilder.Options);
//        }
//    }
//}
