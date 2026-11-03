using Microsoft.EntityFrameworkCore;
using ppwsadocument.Models;

namespace ppwsadocument.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Request> Requests => Set<Request>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Request>().Property(r => r.Product_Name).IsRequired(false);
    }
}

