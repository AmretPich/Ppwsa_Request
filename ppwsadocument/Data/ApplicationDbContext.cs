using Microsoft.EntityFrameworkCore;
using ppwsadocument.Models;

namespace ppwsadocument.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Request> Requests => Set<Request>();
}

