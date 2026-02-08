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

namespace ClinicApp.Application.Features.Auth.Role
{
    // DTOs
    public record RoleDto(Guid Id, string Name, string Description, DateTime Created);

    // Create
    public record CreateRoleCommand(string Name, string Description) : IRequestByServiceResult<Guid>;

    public class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
    {
        public CreateRoleCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Description).MaximumLength(500);
        }
    }

    public class CreateRoleCommandHandler(AuthDbContext dbContext) : IRequestHandler<CreateRoleCommand, ServiceResult<Guid>>
    {
        public async Task<ServiceResult<Guid>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
        {
            var exists = await dbContext.Roles.AnyAsync(r => r.Name == request.Name, cancellationToken);
            if (exists)
                return ServiceResult<Guid>.Error("Bu rol adı zaten kullanılıyor.", HttpStatusCode.Conflict);

            var role = new Domain.Modules.Auth.Entities.Role
            {
                Id = Guid.CreateVersion7(),
                Name = request.Name,
                Description = request.Description,
                Created = DateTime.UtcNow,
                CreatedBy = "System"
            };

            dbContext.Roles.Add(role);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<Guid>.SuccessAsCreated(role.Id, $"/api/v1/roles/{role.Id}");
        }
    }

    // Update
    public record UpdateRoleCommand(Guid Id, string Name, string Description) : IRequestByServiceResult;

    public class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
    {
        public UpdateRoleCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Description).MaximumLength(500);
        }
    }

    public class UpdateRoleCommandHandler(AuthDbContext dbContext) : IRequestHandler<UpdateRoleCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
        {
            var role = await dbContext.Roles.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
            if (role is null)
                return ServiceResult.ErrorAsNotFound();

            var exists = await dbContext.Roles.AnyAsync(r => r.Name == request.Name && r.Id != request.Id, cancellationToken);
            if (exists)
                return ServiceResult.Error("Bu rol adı başka bir rol tarafından kullanılıyor.", HttpStatusCode.Conflict);

            role.Name = request.Name;
            role.Description = request.Description;
            role.Updated = DateTime.UtcNow;
            role.UpdatedBy = "System";

            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    // Delete
    public record DeleteRoleCommand(Guid Id) : IRequestByServiceResult;

    public class DeleteRoleCommandHandler(AuthDbContext dbContext) : IRequestHandler<DeleteRoleCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
        {
            var role = await dbContext.Roles.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
            if (role is null)
                return ServiceResult.ErrorAsNotFound();

            dbContext.Roles.Remove(role);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    // GetById
    public record GetRoleByIdQuery(Guid Id) : IRequestByServiceResult<RoleDto>;

    public class GetRoleByIdQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetRoleByIdQuery, ServiceResult<RoleDto>>
    {
        public async Task<ServiceResult<RoleDto>> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
        {
            var role = await dbContext.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
            if (role is null)
                return ServiceResult<RoleDto>.Error("Rol bulunamadı.", HttpStatusCode.NotFound);

            return ServiceResult<RoleDto>.SuccessAsOk(new RoleDto(role.Id, role.Name, role.Description, role.Created));
        }
    }

    // GetAll Paginated
    public record GetRolesQuery(int PageNumber = 1, int PageSize = 10) : IRequestByServiceResult<PagedResult<RoleDto>>;

    public class GetRolesQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetRolesQuery, ServiceResult<PagedResult<RoleDto>>>
    {
        public async Task<ServiceResult<PagedResult<RoleDto>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
        {
            var query = dbContext.Roles
                .OrderByDescending(r => r.Created)
                .Select(r => new RoleDto(r.Id, r.Name, r.Description, r.Created));

            var pagedResult = await query.ToPagedListAsync(request.PageNumber, request.PageSize, cancellationToken);
            return ServiceResult<PagedResult<RoleDto>>.SuccessAsOk(pagedResult);
        }
    }

    // Endpoints
    public static class RoleEndpoints
    {
        public static RouteGroupBuilder MapRoleEndpoints(this RouteGroupBuilder group)
        {
            group.MapPost("/", async (CreateRoleCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command);
                return result.ToGenericResult();
            }).WithName("CreateRole").MapToApiVersion(1, 0).AddEndpointFilter<ValidationFilter<CreateRoleCommand>>();

            group.MapPut("/{id:guid}", async (Guid id, UpdateRoleCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command with { Id = id });
                return result.ToGenericResult();
            }).WithName("UpdateRole").MapToApiVersion(1, 0).AddEndpointFilter<ValidationFilter<UpdateRoleCommand>>();

            group.MapDelete("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new DeleteRoleCommand(id));
                return result.ToGenericResult();
            }).WithName("DeleteRole").MapToApiVersion(1, 0);

            group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new GetRoleByIdQuery(id));
                return result.ToGenericResult();
            }).WithName("GetRoleById").MapToApiVersion(1, 0);

            group.MapGet("/", async ([AsParameters] GetRolesQuery query, IMediator mediator) =>
            {
                var result = await mediator.Send(query);
                return result.ToGenericResult();
            }).WithName("GetRoles").MapToApiVersion(1, 0);

            return group;
        }
    }
}
