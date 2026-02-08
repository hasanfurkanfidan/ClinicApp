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

namespace ClinicApp.Application.Features.Auth.Permission
{
    // DTOs
    public record PermissionDto(Guid Id, string Name, DateTime Created);

    // Create
    public record CreatePermissionCommand(string Name) : IRequestByServiceResult<Guid>;

    public class CreatePermissionCommandValidator : AbstractValidator<CreatePermissionCommand>
    {
        public CreatePermissionCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        }
    }

    public class CreatePermissionCommandHandler(AuthDbContext dbContext) : IRequestHandler<CreatePermissionCommand, ServiceResult<Guid>>
    {
        public async Task<ServiceResult<Guid>> Handle(CreatePermissionCommand request, CancellationToken cancellationToken)
        {
            var exists = await dbContext.Permissions.AnyAsync(p => p.Name == request.Name, cancellationToken);
            if (exists)
                return ServiceResult<Guid>.Error("Bu izin adı zaten kullanılıyor.", HttpStatusCode.Conflict);

            var permission = new Domain.Modules.Auth.Entities.Permission
            {
                Id = Guid.CreateVersion7(),
                Name = request.Name,
                Created = DateTime.UtcNow,
                CreatedBy = "System"
            };

            dbContext.Permissions.Add(permission);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<Guid>.SuccessAsCreated(permission.Id, $"/api/v1/permissions/{permission.Id}");
        }
    }

    // Update
    public record UpdatePermissionCommand(Guid Id, string Name) : IRequestByServiceResult;

    public class UpdatePermissionCommandValidator : AbstractValidator<UpdatePermissionCommand>
    {
        public UpdatePermissionCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        }
    }

    public class UpdatePermissionCommandHandler(AuthDbContext dbContext) : IRequestHandler<UpdatePermissionCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(UpdatePermissionCommand request, CancellationToken cancellationToken)
        {
            var permission = await dbContext.Permissions.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
            if (permission is null)
                return ServiceResult.ErrorAsNotFound();

            var exists = await dbContext.Permissions.AnyAsync(p => p.Name == request.Name && p.Id != request.Id, cancellationToken);
            if (exists)
                return ServiceResult.Error("Bu izin adı başka bir izin tarafından kullanılıyor.", HttpStatusCode.Conflict);

            permission.Name = request.Name;
            permission.Updated = DateTime.UtcNow;
            permission.UpdatedBy = "System";

            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    // Delete
    public record DeletePermissionCommand(Guid Id) : IRequestByServiceResult;

    public class DeletePermissionCommandHandler(AuthDbContext dbContext) : IRequestHandler<DeletePermissionCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(DeletePermissionCommand request, CancellationToken cancellationToken)
        {
            var permission = await dbContext.Permissions.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
            if (permission is null)
                return ServiceResult.ErrorAsNotFound();

            dbContext.Permissions.Remove(permission);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    // GetById
    public record GetPermissionByIdQuery(Guid Id) : IRequestByServiceResult<PermissionDto>;

    public class GetPermissionByIdQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetPermissionByIdQuery, ServiceResult<PermissionDto>>
    {
        public async Task<ServiceResult<PermissionDto>> Handle(GetPermissionByIdQuery request, CancellationToken cancellationToken)
        {
            var permission = await dbContext.Permissions.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
            if (permission is null)
                return ServiceResult<PermissionDto>.Error("İzin bulunamadı.", HttpStatusCode.NotFound);

            return ServiceResult<PermissionDto>.SuccessAsOk(new PermissionDto(permission.Id, permission.Name, permission.Created));
        }
    }

    // GetAll Paginated
    public record GetPermissionsQuery(int PageNumber = 1, int PageSize = 10) : IRequestByServiceResult<PagedResult<PermissionDto>>;

    public class GetPermissionsQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetPermissionsQuery, ServiceResult<PagedResult<PermissionDto>>>
    {
        public async Task<ServiceResult<PagedResult<PermissionDto>>> Handle(GetPermissionsQuery request, CancellationToken cancellationToken)
        {
            var query = dbContext.Permissions
                .OrderByDescending(p => p.Created)
                .Select(p => new PermissionDto(p.Id, p.Name, p.Created));

            var pagedResult = await query.ToPagedListAsync(request.PageNumber, request.PageSize, cancellationToken);
            return ServiceResult<PagedResult<PermissionDto>>.SuccessAsOk(pagedResult);
        }
    }

    // Endpoints
    public static class PermissionEndpoints
    {
        public static RouteGroupBuilder MapPermissionEndpoints(this RouteGroupBuilder group)
        {
            group.MapPost("/", async (CreatePermissionCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command);
                return result.ToGenericResult();
            }).WithName("CreatePermission").MapToApiVersion(1, 0).AddEndpointFilter<ValidationFilter<CreatePermissionCommand>>();

            group.MapPut("/{id:guid}", async (Guid id, UpdatePermissionCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command with { Id = id });
                return result.ToGenericResult();
            }).WithName("UpdatePermission").MapToApiVersion(1, 0).AddEndpointFilter<ValidationFilter<UpdatePermissionCommand>>();

            group.MapDelete("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new DeletePermissionCommand(id));
                return result.ToGenericResult();
            }).WithName("DeletePermission").MapToApiVersion(1, 0);

            group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new GetPermissionByIdQuery(id));
                return result.ToGenericResult();
            }).WithName("GetPermissionById").MapToApiVersion(1, 0);

            group.MapGet("/", async ([AsParameters] GetPermissionsQuery query, IMediator mediator) =>
            {
                var result = await mediator.Send(query);
                return result.ToGenericResult();
            }).WithName("GetPermissions").MapToApiVersion(1, 0);

            return group;
        }
    }
}
