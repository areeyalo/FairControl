using FairControlManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace FairControlManagement.Models;

public partial class fairmonitoringContext : DbContext
{

    public fairmonitoringContext(DbContextOptions<fairmonitoringContext> options)
      : base(options)
    {
    }
    public DbSet<FairCom> FairComs { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FairCom>(entity =>
        {
            entity.HasKey(e => e.FAIR_ID).HasName("PK_FairCom");

            entity.Property(e => e.POINT_ID)
           .HasColumnType("int");

            entity.Property(e => e.COM_ID)
           .HasMaxLength(10);

            entity.Property(e => e.COM_STATUS)
         .HasMaxLength(5);

            entity.Property(e => e.CREATED_ON)
        .HasColumnType("date");

            entity.Property(e => e.CREATED_BY)
      .HasMaxLength(50);
          

        });
    }
}
