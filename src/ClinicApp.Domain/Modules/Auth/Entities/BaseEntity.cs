namespace ClinicApp.Domain.Modules.Auth.Entities
{
    public class BaseEntity<TEntityId>
    {
        public TEntityId Id { get; set; } = default!;
        public DateTime Created { get; set; } = default!;
        public DateTime? Updated { get; set; }

        public string CreatedBy { get; set; } = default!;
        public string? UpdatedBy { get; set; }
    }
}
