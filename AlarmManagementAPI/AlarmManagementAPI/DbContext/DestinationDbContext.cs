using Microsoft.EntityFrameworkCore;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.DbContext
{
    public class DestinationDbContext : Microsoft.EntityFrameworkCore.DbContext
    {
        public DestinationDbContext(DbContextOptions<DestinationDbContext> options) : base(options)
        {
        }

        public DbSet<RawAlarmEvent> RawAlarmEvent { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<RawAlarmEvent>().ToTable("RawAlarmEvent");
            modelBuilder.Entity<RawAlarmEvent>().HasKey(r => r.RawEventID);
        }
    }
}