using Microsoft.EntityFrameworkCore;
using UserManagementAPI.Models;

namespace UserManagementAPI.Data;

public class UserDbContext : DbContext
{
    public UserDbContext(DbContextOptions<UserDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ✅ Datos de prueba iniciales
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                FirstName = "Ana",
                LastName = "García",
                Email = "ana.garcia@techhive.com",
                Phone = "555-0101",
                Department = "IT",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            },
            new User
            {
                Id = 2,
                FirstName = "Carlos",
                LastName = "Rodríguez",
                Email = "carlos.rodriguez@techhive.com",
                Phone = "555-0102",
                Department = "HR",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            }
        );
    }
}