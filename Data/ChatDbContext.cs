using ChatApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;




namespace ChatApp.Data;
public class ChatDbContext(DbContextOptions<ChatDbContext> options) : DbContext(options)
{
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Message>().HasIndex(m => new { m.Room, m.SentAt });
        b.Entity<AppUser>().Property(u => u.Username).UseCollation("NOCASE");
        b.Entity<AppUser>().HasIndex(u => u.Username).IsUnique();
        b.Entity<Message>().Property(m => m.SentAt).HasConversion(new ValueConverter<DateTime, DateTime>(
            v => v.ToUniversalTime(),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc)));
    }
}