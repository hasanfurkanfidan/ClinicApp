namespace ClinicApp.Domain.Modules.Auth.Entities
{
    public class Permission : BaseEntity<Guid>
    {
        public string Name { get; set; } = default!;
    }
}
