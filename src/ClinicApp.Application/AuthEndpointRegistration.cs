using Asp.Versioning.Builder;
using ClinicApp.Application.Features.Auth.Group;
using ClinicApp.Application.Features.Auth.GroupRole;
using ClinicApp.Application.Features.Auth.GroupUser;
using ClinicApp.Application.Features.Auth.Permission;
using ClinicApp.Application.Features.Auth.Role;
using ClinicApp.Application.Features.Auth.User.CreateUser;
using ClinicApp.Application.Features.Auth.User.DeleteUser;
using ClinicApp.Application.Features.Auth.User.GetUserById;
using ClinicApp.Application.Features.Auth.User.GetUsers;
using ClinicApp.Application.Features.Auth.User.Login;
using ClinicApp.Application.Features.Auth.User.UpdateUser;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace ClinicApp.Application
{
    /// <summary>
    /// Auth Module - Modular endpoint configuration
    /// Routes: /api/v1/auth/{entity}
    /// </summary>
    public static class AuthModule
    {
        public static IEndpointRouteBuilder MapAuthModule(this IEndpointRouteBuilder app, ApiVersionSet apiVersionSet)
        {
            // User Endpoints - /api/v1/auth/users
            var usersGroup = app.MapGroup("/api/v{version:apiVersion}/auth/users")
                .WithApiVersionSet(apiVersionSet);

            // Public User Endpoints
            usersGroup.MapCreateUserEndpoint();
            usersGroup.MapLoginEndpoint();

            // Protected User Endpoints
            var protectedUsersGroup = usersGroup.MapGroup(string.Empty)
                .RequireAuthorization();

            protectedUsersGroup.MapUpdateUserEndpoint();
            protectedUsersGroup.MapDeleteUserEndpoint();
            protectedUsersGroup.MapGetUserByIdEndpoint();
            protectedUsersGroup.MapGetUsersEndpoint();

            // Role Endpoints - /api/v1/auth/roles
            var rolesGroup = app.MapGroup("/api/v{version:apiVersion}/auth/roles")
                .WithApiVersionSet(apiVersionSet)
                .RequireAuthorization();

            rolesGroup.MapRoleEndpoints();

            // Group Endpoints - /api/v1/auth/groups
            var groupsGroup = app.MapGroup("/api/v{version:apiVersion}/auth/groups")
                .WithApiVersionSet(apiVersionSet)
                .RequireAuthorization();

            groupsGroup.MapGroupEndpoints();

            // Permission Endpoints - /api/v1/auth/permissions
            var permissionsGroup = app.MapGroup("/api/v{version:apiVersion}/auth/permissions")
                .WithApiVersionSet(apiVersionSet)
                .RequireAuthorization();

            permissionsGroup.MapPermissionEndpoints();

            // GroupRole Endpoints - /api/v1/auth/group-roles
            var groupRolesGroup = app.MapGroup("/api/v{version:apiVersion}/auth/group-roles")
                .WithApiVersionSet(apiVersionSet)
                .RequireAuthorization();

            groupRolesGroup.MapGroupRoleEndpoints();

            // GroupUser Endpoints - /api/v1/auth/group-users
            var groupUsersGroup = app.MapGroup("/api/v{version:apiVersion}/auth/group-users")
                .WithApiVersionSet(apiVersionSet)
                .RequireAuthorization();

            groupUsersGroup.MapGroupUserEndpoints();

            return app;
        }
    }
}
