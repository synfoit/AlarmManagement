//using AlarmManagementAPI.Entity;
//using Microsoft.EntityFrameworkCore;
//using AlarmManagementAPI.Models;
//namespace AlarmManagementAPI.DbContext
//{
//    public class ApplicationDbContext : Microsoft.EntityFrameworkCore.DbContext
//    {
//        // Table name will be "PlantMasters" by default.
//        // Rename below with .ToTable("PlantMaster") if you want it singular.
//        public DbSet<PlantMaster> PlantMaster { get; set; }

//        public DbSet<AreaMaster> AreaMaster { get; set; }

//        public DbSet<ConsoleMaster> ConsoleMaster { get; set; }


//        public DbSet<SourceMapping> SourceMapping { get; set; }


//        public DbSet<AutomailConfiguration> AutomailConfiguration { get; set; }
//        public DbSet<ToMail> ToMail { get; set; }
            
//        public DbSet<CCMail> CCMail { get; set; }

//        public DbSet<BCCMail> BCCMail { get; set; }

//        public DbSet<AutoMailReports> AutoMailReports { get; set; }
//        public DbSet<ReportList> ReportList { get; set; }
//        public DbSet<Shift> Shift { get; set; }
//        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
//            : base(options)
//        {
//        }

//        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
//        {
           
           
//        }

//        protected override void OnModelCreating(ModelBuilder modelBuilder)
//        {
//            modelBuilder.Entity<PlantMaster>(entity =>
//            {
//                entity.ToTable("PlantMaster");        // actual table name
//                entity.HasKey(p => p.PlantId);
//                entity.Property(p => p.PlantName)
//                      .IsRequired()
//                      .HasMaxLength(200);
//                entity.Property(p => p.CreatedDate)
//                      .HasDefaultValueSql("GETDATE()");
//            });

//            modelBuilder.Entity<AreaMaster>(entity =>
//            {
//                entity.ToTable("AreaMaster");        // actual table name
//                entity.HasKey(p => p.AreaId);
//                entity.Property(p => p.AreaName)
//                      .IsRequired()
//                      .HasMaxLength(200);
//                entity.Property(p => p.CreatedDate)
//                      .HasDefaultValueSql("GETDATE()");
//            });
//            modelBuilder.Entity<ConsoleMaster>(entity =>
//            {
//                entity.ToTable("ConsoleMaster");        // actual table name
//                entity.HasKey(p => p.ConsoleId);
//                entity.Property(p => p.ConsoleName)
//                      .IsRequired()
//                      .HasMaxLength(200);
//                entity.Property(p => p.CreatedDate)
//                      .HasDefaultValueSql("GETDATE()");
//            });

//            modelBuilder.Entity<SourceMapping>(entity =>
//            {
//                entity.ToTable("SourceMapping");        // actual table name
//                entity.HasKey(p => p.SourceMappingId);
//                entity.Property(p => p.SourceName)
//                      .IsRequired()
//                      .HasMaxLength(200);
              
//                entity.Property(p => p.CreatedDate)
//                      .HasDefaultValueSql("GETDATE()");
//            });


//            modelBuilder.Entity<Shift>(entity =>
//            {
//                entity.ToTable("Shift");        // actual table name
//                entity.HasKey(p => p.ShiftId);
//                entity.Property(p => p.ShiftName)
//                      .IsRequired()
//                      .HasMaxLength(200);                
//                entity.Property(p => p.CreatedDate)
//                      .HasDefaultValueSql("GETDATE()");
//            });

//            modelBuilder.Entity<AutomailConfiguration>(entity =>
//            {
//                entity.ToTable("AutomailConfiguration");        // actual table name
//                entity.HasKey(p => p.Id);
//                entity.Property(p => p.FromEmail)
//                      .IsRequired()
//                      .HasMaxLength(200);
//                entity.Property(p => p.FromPassword)
//                      .IsRequired()
//                      .HasMaxLength(200);
//                entity.Property(p => p.Subject)
//                      .IsRequired()
//                      .HasMaxLength(200);
//                entity.Property(p => p.Body)
//                      .IsRequired()
//                      .HasMaxLength(2000);
//                entity.Property(p => p.ReportFormat)
//                      .IsRequired()
//                      .HasMaxLength(50);
                
//                entity.Property(p => p.LastSendDateTime)
//                      .HasDefaultValueSql("GETDATE()");
//            });


//            modelBuilder.Entity<ToMail>(entity =>
//            {
//                entity.ToTable("ToMail");        // actual table name
//                entity.HasKey(p => p.Id);
//                entity.Property(p => p.Tomail)
//                      .IsRequired()
//                      .HasMaxLength(200);
//            });

//            modelBuilder.Entity<CCMail>(entity =>
//            {
//                entity.ToTable("CCMail");        // actual table name
//                entity.HasKey(p => p.Id);
//                entity.Property(p => p.CCEmail)
//                      .IsRequired()
//                      .HasMaxLength(200);
//            });


//            modelBuilder.Entity<BCCMail>(entity =>
//            {
//                entity.ToTable("BCCMail");        // actual table name
//                entity.HasKey(p => p.Id);
//                entity.Property(p => p.BCCEMail)
//                      .IsRequired()
//                      .HasMaxLength(200);
//            });


//        }
//    }
//}
