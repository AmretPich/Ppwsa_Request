using Microsoft.EntityFrameworkCore;
using ppwsadocument.Models;

namespace ppwsadocument.Data;

public class ExternalDbContext(DbContextOptions<ExternalDbContext> options) : DbContext(options)
{
    public DbSet<ExternalUser> ExternalUsers => Set<ExternalUser>();
    public DbSet<ExternalTNumber> TNumbers => Set<ExternalTNumber>();
    public DbSet<ExternalTLog> TLogs => Set<ExternalTLog>();
    public DbSet<ViewUsing> ViewUsings => Set<ViewUsing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Since tbl_User might not have a primary key defined in EF's expected way, 
        // and we only need it for reading, we can mark it as HasNoKey if needed, 
        // but it's better to treat it as an entity if possible.
        modelBuilder.Entity<ExternalUser>().HasNoKey();
        modelBuilder.Entity<ViewUsing>(entity =>
        {
            entity.HasNoKey();
            entity.ToTable("View_Using");
            entity.Property(e => e.UName_KH).IsUnicode(true);
            entity.Property(e => e.GroupType).IsUnicode(true);
        });
    }
}
