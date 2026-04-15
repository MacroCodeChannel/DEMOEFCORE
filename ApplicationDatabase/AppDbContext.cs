using DEMOEFCORE.Models;
using Microsoft.EntityFrameworkCore;

namespace DEMOEFCORE.ApplicationDatabase
{
    public class AppDbContext : DbContext
    {

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }


        public DbSet<Product> Products => Set<Product>();
    }
}
