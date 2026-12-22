using Microsoft.EntityFrameworkCore;
using Task5Users.Models;

namespace Task5Users.Data;

// IMPORTANT: через этот класс приложение работает с базой
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
}