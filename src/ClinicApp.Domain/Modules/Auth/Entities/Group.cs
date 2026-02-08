namespace ClinicApp.Domain.Modules.Auth.Entities
{
    public class Group : BaseEntity<Guid>
    {
        public string Name { get; set; } = default!;
        public string Description { get; set; } = default!;
    }
}
