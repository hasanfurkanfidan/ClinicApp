using ClinicApp.Persistence.Modules.Auth;
using ClinicApp.Shared.Extensions;
using ClinicApp.Shared.Filters;
using ClinicApp.Shared.Pagination;
using ClinicApp.Shared.Result;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ClinicApp.Application.Features.Auth.GroupRole
{
    // DTOs
    public record GroupRoleDto(Guid Id, Guid GroupId, string GroupName, Guid RoleId, string RoleName, DateTime Created);

    // Create
    public record CreateGroupRoleCommand(Guid GroupId, Guid RoleId) : IRequestByServiceResult<Guid>;

    public class CreateGroupRoleCommandValidator : AbstractValidator<CreateGroupRoleCommand>
    {
        public CreateGroupRoleCommandValidator()
        {
            RuleFor(x => x.GroupId).NotEmpty();
            RuleFor(x => x.RoleId).NotEmpty();
        }
    }

    public class CreateGroupRoleCommandHandler(AuthDbContext dbContext) : IRequestHandler<CreateGroupRoleCommand, ServiceResult<Guid>>
    {
        public async Task<ServiceResult<Guid>> Handle(CreateGroupRoleCommand request, CancellationToken cancellationToken)
        {
            var groupExists = await dbContext.Groups.AnyAsync(g => g.Id == request.GroupId, cancellationToken);
            if (!groupExists)
                return ServiceResult<Guid>.Error("Grup bulunamadı.", HttpStatusCode.NotFound);

            var roleExists = await dbContext.Roles.AnyAsync(r => r.Id == request.RoleId, cancellationToken);
            if (!roleExists)
                return ServiceResult<Guid>.Error("Rol bulunamadı.", HttpStatusCode.NotFound);

            var exists = await dbContext.GroupRoles.AnyAsync(gr => gr.GroupId == request.GroupId && gr.RoleId == request.RoleId, cancellationToken);
            if (exists)
                return ServiceResult<Guid>.Error("Bu grup-rol ilişkisi zaten mevcut.", HttpStatusCode.Conflict);

            var groupRole = new Domain.Modules.Auth.Entities.GroupRole
            {
                Id = Guid.CreateVersion7(),
                GroupId = request.GroupId,
                RoleId = request.RoleId,
                Created = DateTime.UtcNow,
                CreatedBy = "System"
            };

            dbContext.GroupRoles.Add(groupRole);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<Guid>.SuccessAsCreated(groupRole.Id, $"/api/v1/group-roles/{groupRole.Id}");
        }
    }

    // Delete
    public record DeleteGroupRoleCommand(Guid Id) : IRequestByServiceResult;

    public class DeleteGroupRoleCommandHandler(AuthDbContext dbContext) : IRequestHandler<DeleteGroupRoleCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(DeleteGroupRoleCommand request, CancellationToken cancellationToken)
        {
            var groupRole = await dbContext.GroupRoles.FirstOrDefaultAsync(gr => gr.Id == request.Id, cancellationToken);
            if (groupRole is null)
                return ServiceResult.ErrorAsNotFound();

            dbContext.GroupRoles.Remove(groupRole);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    // GetById
    public record GetGroupRoleByIdQuery(Guid Id) : IRequestByServiceResult<GroupRoleDto>;

    public class GetGroupRoleByIdQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetGroupRoleByIdQuery, ServiceResult<GroupRoleDto>>
    {
        public async Task<ServiceResult<GroupRoleDto>> Handle(GetGroupRoleByIdQuery request, CancellationToken cancellationToken)
        {
            var groupRole = await dbContext.GroupRoles
                .Include(gr => gr.Group)
                .Include(gr => gr.Role)
                .AsNoTracking()
                .FirstOrDefaultAsync(gr => gr.Id == request.Id, cancellationToken);

            if (groupRole is null)
                return ServiceResult<GroupRoleDto>.Error("Grup-Rol ilişkisi bulunamadı.", HttpStatusCode.NotFound);

            return ServiceResult<GroupRoleDto>.SuccessAsOk(new GroupRoleDto(
                groupRole.Id, groupRole.GroupId, groupRole.Group.Name, groupRole.RoleId, groupRole.Role.Name, groupRole.Created));
        }
    }

    // GetAll Paginated
    public record GetGroupRolesQuery(int PageNumber = 1, int PageSize = 10, Guid? GroupId = null) : IRequestByServiceResult<PagedResult<GroupRoleDto>>;

    public class GetGroupRolesQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetGroupRolesQuery, ServiceResult<PagedResult<GroupRoleDto>>>
    {
        public async Task<ServiceResult<PagedResult<GroupRoleDto>>> Handle(GetGroupRolesQuery request, CancellationToken cancellationToken)
        {
            var query = dbContext.GroupRoles
                .Include(gr => gr.Group)
                .Include(gr => gr.Role)
                .AsQueryable();

            if (request.GroupId.HasValue)
                query = query.Where(gr => gr.GroupId == request.GroupId.Value);

            var projectedQuery = query
                .OrderByDescending(gr => gr.Created)
                .Select(gr => new GroupRoleDto(gr.Id, gr.GroupId, gr.Group.Name, gr.RoleId, gr.Role.Name, gr.Created));

            var pagedResult = await projectedQuery.ToPagedListAsync(request.PageNumber, request.PageSize, cancellationToken);
            return ServiceResult<PagedResult<GroupRoleDto>>.SuccessAsOk(pagedResult);
        }
    }

    // Endpoints
    public static class GroupRoleEndpoints
    {
        public static RouteGroupBuilder MapGroupRoleEndpoints(this RouteGroupBuilder group)
        {
            group.MapPost("/", async (CreateGroupRoleCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command);
                return result.ToGenericResult();
            }).WithName("CreateGroupRole").MapToApiVersion(1, 0).AddEndpointFilter<ValidationFilter<CreateGroupRoleCommand>>();

            group.MapDelete("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new DeleteGroupRoleCommand(id));
                return result.ToGenericResult();
            }).WithName("DeleteGroupRole").MapToApiVersion(1, 0);

            group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new GetGroupRoleByIdQuery(id));
                return result.ToGenericResult();
            }).WithName("GetGroupRoleById").MapToApiVersion(1, 0);

            group.MapGet("/", async ([AsParameters] GetGroupRolesQuery query, IMediator mediator) =>
            {
                var result = await mediator.Send(query);
                return result.ToGenericResult();
            }).WithName("GetGroupRoles").MapToApiVersion(1, 0);

            return group;
        }
    }
}
