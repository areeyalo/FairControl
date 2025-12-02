using FairControlManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace FairControlManagement.Data
{
    public partial class WacoalMonitoringDatabaseContext : DbContext
    {
        public WacoalMonitoringDatabaseContext(DbContextOptions options) : base(options)
        {
        }

        public DbSet<TempReserveBook> tempReserveBooks { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ถ้าไม่มี Primary Key
            modelBuilder.Entity<TempReserveBook>().HasNoKey();

            // หรือถ้ามี Primary Key (เช่น Id)
            // modelBuilder.Entity<TempReserveBook>().HasKey(t => t.Id);

            base.OnModelCreating(modelBuilder);
        }
    }
}
