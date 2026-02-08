using System.Net.Http.Json;
using System.Text.Json;

namespace ClinicApp.IntegrationTests.Infrastructure;

public abstract class IntegrationTestBase
{
    protected readonly HttpClient Client;
    protected readonly CustomWebApplicationFactory Factory;

    protected IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    protected async Task<string> CreateUserAndGetTokenAsync()
    {
        var uniqueEmail = $"test{Guid.NewGuid():N}@clinicapp.com";
        var uniqueIdentity = Guid.NewGuid().ToString("N")[..11];

        // Create user
        var createUserRequest = new
        {
            firstName = "Test",
            lastName = "User",
            email = uniqueEmail,
            password = "Test123!",
            phoneNumber = "05551234567",
            identityNumber = uniqueIdentity,
            address = "Test Address"
        };

        await Client.PostAsJsonAsync("/api/v1/auth/users", createUserRequest);

        // Login
        var loginRequest = new
        {
            email = uniqueEmail,
            password = "Test123!"
        };

        var loginResponse = await Client.PostAsJsonAsync("/api/v1/auth/users/login", loginRequest);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);

        return loginResult?.AccessToken ?? throw new Exception("Login failed");
    }

    protected void SetAuthorizationHeader(string token)
    {
        Client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
    }

    protected record LoginResponse(string AccessToken);
}
