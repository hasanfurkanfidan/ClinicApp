namespace ClinicApp.Domain.Modules.Auth.Entities
{
    public class GroupUser : BaseEntity<Guid>
    {
        public Guid UserId { get; set; } = default!;
        public Guid GroupId { get; set; } = default!;

        public User User { get; set; } = default!;
        public Group Group { get; set; } = default!;
    }
}
