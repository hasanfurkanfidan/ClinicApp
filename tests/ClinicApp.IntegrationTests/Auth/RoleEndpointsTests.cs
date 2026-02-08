using System.Net;
using System.Net.Http.Json;
using ClinicApp.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ClinicApp.IntegrationTests.Auth;

[Collection("IntegrationTests")]
public class RoleEndpointsTests : IntegrationTestBase
{
    public RoleEndpointsTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateRole_WithAuthorization_ShouldReturnCreated()
    {
        // Arrange
        var token = await CreateUserAndGetTokenAsync();
        SetAuthorizationHeader(token);

        var request = new
        {
            name = $"TestRole{Guid.NewGuid():N}",
            description = "Test role description"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/roles", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var roleId = await response.Content.ReadFromJsonAsync<Guid>();
        roleId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateRole_WithoutAuthorization_ShouldReturnUnauthorized()
    {
        // Arrange
        var request = new
        {
            name = "UnauthorizedRole",
            description = "This should fail"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/roles", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateRole_WithDuplicateName_ShouldReturnConflict()
    {
        // Arrange
        var token = await CreateUserAndGetTokenAsync();
        SetAuthorizationHeader(token);

        var roleName = $"DuplicateRole{Guid.NewGuid():N}";
        var request = new { name = roleName, description = "First role" };

        await Client.PostAsJsonAsync("/api/v1/auth/roles", request);

        var duplicateRequest = new { name = roleName, description = "Duplicate role" };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/roles", duplicateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetRoles_WithAuthorization_ShouldReturnList()
    {
        // Arrange
        var token = await CreateUserAndGetTokenAsync();
        SetAuthorizationHeader(token);

        // Create a role first
        var createRequest = new
        {
            name = $"GetTestRole{Guid.NewGuid():N}",
            description = "For get test"
        };
        await Client.PostAsJsonAsync("/api/v1/auth/roles", createRequest);

        // Act
        var response = await Client.GetAsync("/api/v1/auth/roles?PageNumber=1&PageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
