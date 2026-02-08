using ClinicApp.Domain.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicApp.Persistence.Modules.Auth
{
    public class AuthDbContext : DbContext
    {
        public const string Schema = "auth";

        public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = default!;
        public DbSet<Role> Roles { get; set; } = default!;
        public DbSet<Group> Groups { get; set; } = default!;
        public DbSet<Permission> Permissions { get; set; } = default!;
        public DbSet<GroupRole> GroupRoles { get; set; } = default!;
        public DbSet<GroupUser> GroupUsers { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Set default schema for Auth module
            modelBuilder.HasDefaultSchema(Schema);
            
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuthDbContext).Assembly);
            base.OnModelCreating(modelBuilder);
        }
    }
}
