using System.Net;
using System.Net.Http.Json;
using ClinicApp.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ClinicApp.IntegrationTests.Auth;

[Collection("IntegrationTests")]
public class UserEndpointsTests : IntegrationTestBase
{
    public UserEndpointsTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateUser_WithValidData_ShouldReturnCreated()
    {
        // Arrange
        var request = new
        {
            firstName = "Cem",
            lastName = "Test",
            email = $"cem{Guid.NewGuid():N}@test.com",
            password = "Test123!",
            phoneNumber = "05551234567",
            identityNumber = Guid.NewGuid().ToString("N")[..11],
            address = "Istanbul"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/users", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var userId = await response.Content.ReadFromJsonAsync<Guid>();
        userId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateUser_WithDuplicateEmail_ShouldReturnConflict()
    {
        // Arrange
        var email = $"duplicate{Guid.NewGuid():N}@test.com";
        var request = new
        {
            firstName = "Test",
            lastName = "User",
            email = email,
            password = "Test123!",
            phoneNumber = "05551234567",
            identityNumber = Guid.NewGuid().ToString("N")[..11],
            address = "Istanbul"
        };

        await Client.PostAsJsonAsync("/api/v1/auth/users", request);

        var duplicateRequest = new
        {
            firstName = "Test2",
            lastName = "User2",
            email = email,
            password = "Test123!",
            phoneNumber = "05559876543",
            identityNumber = Guid.NewGuid().ToString("N")[..11],
            address = "Ankara"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/users", duplicateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnToken()
    {
        // Arrange
        var email = $"login{Guid.NewGuid():N}@test.com";
        var password = "Test123!";

        var createRequest = new
        {
            firstName = "Login",
            lastName = "Test",
            email = email,
            password = password,
            phoneNumber = "05551234567",
            identityNumber = Guid.NewGuid().ToString("N")[..11],
            address = "Istanbul"
        };

        await Client.PostAsJsonAsync("/api/v1/auth/users", createRequest);

        var loginRequest = new { email, password };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/users/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        // Arrange
        var loginRequest = new
        {
            email = "nonexistent@test.com",
            password = "WrongPassword123!"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/users/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_WithAuthorization_ShouldReturnPaginatedList()
    {
        // Arrange
        var token = await CreateUserAndGetTokenAsync();
        SetAuthorizationHeader(token);

        // Act
        var response = await Client.GetAsync("/api/v1/auth/users?PageNumber=1&PageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.Items.Should().NotBeNull();
        result.TotalCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GetUsers_WithoutAuthorization_ShouldReturnUnauthorized()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/auth/users");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private record PagedResponse(object[] Items, int PageNumber, int PageSize, int TotalCount, int TotalPages);
}
