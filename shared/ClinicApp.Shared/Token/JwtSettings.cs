namespace ClinicApp.Shared.Token
{
    public class JwtSettings
    {
        public string SecretKey { get; set; } = default!;
        public string Issuer { get; set; } = default!;
        public string Audience { get; set; } = default!;
        public int AccessTokenExpireMinutes { get; set; } = 60;
        public int RefreshTokenExpireDays { get; set; } = 7;
    }
}
