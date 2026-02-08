namespace ClinicApp.Domain.Modules.Auth.Entities
{
    public class GroupRole : BaseEntity<Guid>
    {
        public Guid RoleId { get; set; } = default!;
        public Guid GroupId { get; set; } = default!;

        public Role Role { get; set; } = default!;
        public Group Group { get; set; } = default!;
    }
}
