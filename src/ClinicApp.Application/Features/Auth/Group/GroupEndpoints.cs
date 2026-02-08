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

namespace ClinicApp.Application.Features.Auth.Group
{
    // DTOs
    public record GroupDto(Guid Id, string Name, string Description, DateTime Created);

    // Create
    public record CreateGroupCommand(string Name, string Description) : IRequestByServiceResult<Guid>;

    public class CreateGroupCommandValidator : AbstractValidator<CreateGroupCommand>
    {
        public CreateGroupCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Description).MaximumLength(500);
        }
    }

    public class CreateGroupCommandHandler(AuthDbContext dbContext) : IRequestHandler<CreateGroupCommand, ServiceResult<Guid>>
    {
        public async Task<ServiceResult<Guid>> Handle(CreateGroupCommand request, CancellationToken cancellationToken)
        {
            var exists = await dbContext.Groups.AnyAsync(g => g.Name == request.Name, cancellationToken);
            if (exists)
                return ServiceResult<Guid>.Error("Bu grup adı zaten kullanılıyor.", HttpStatusCode.Conflict);

            var group = new Domain.Modules.Auth.Entities.Group
            {
                Id = Guid.CreateVersion7(),
                Name = request.Name,
                Description = request.Description,
                Created = DateTime.UtcNow,
                CreatedBy = "System"
            };

            dbContext.Groups.Add(group);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<Guid>.SuccessAsCreated(group.Id, $"/api/v1/groups/{group.Id}");
        }
    }

    // Update
    public record UpdateGroupCommand(Guid Id, string Name, string Description) : IRequestByServiceResult;

    public class UpdateGroupCommandValidator : AbstractValidator<UpdateGroupCommand>
    {
        public UpdateGroupCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Description).MaximumLength(500);
        }
    }

    public class UpdateGroupCommandHandler(AuthDbContext dbContext) : IRequestHandler<UpdateGroupCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(UpdateGroupCommand request, CancellationToken cancellationToken)
        {
            var group = await dbContext.Groups.FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken);
            if (group is null)
                return ServiceResult.ErrorAsNotFound();

            var exists = await dbContext.Groups.AnyAsync(g => g.Name == request.Name && g.Id != request.Id, cancellationToken);
            if (exists)
                return ServiceResult.Error("Bu grup adı başka bir grup tarafından kullanılıyor.", HttpStatusCode.Conflict);

            group.Name = request.Name;
            group.Description = request.Description;
            group.Updated = DateTime.UtcNow;
            group.UpdatedBy = "System";

            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    // Delete
    public record DeleteGroupCommand(Guid Id) : IRequestByServiceResult;

    public class DeleteGroupCommandHandler(AuthDbContext dbContext) : IRequestHandler<DeleteGroupCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(DeleteGroupCommand request, CancellationToken cancellationToken)
        {
            var group = await dbContext.Groups.FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken);
            if (group is null)
                return ServiceResult.ErrorAsNotFound();

            dbContext.Groups.Remove(group);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    // GetById
    public record GetGroupByIdQuery(Guid Id) : IRequestByServiceResult<GroupDto>;

    public class GetGroupByIdQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetGroupByIdQuery, ServiceResult<GroupDto>>
    {
        public async Task<ServiceResult<GroupDto>> Handle(GetGroupByIdQuery request, CancellationToken cancellationToken)
        {
            var group = await dbContext.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken);
            if (group is null)
                return ServiceResult<GroupDto>.Error("Grup bulunamadı.", HttpStatusCode.NotFound);

            return ServiceResult<GroupDto>.SuccessAsOk(new GroupDto(group.Id, group.Name, group.Description, group.Created));
        }
    }

    // GetAll Paginated
    public record GetGroupsQuery(int PageNumber = 1, int PageSize = 10) : IRequestByServiceResult<PagedResult<GroupDto>>;

    public class GetGroupsQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetGroupsQuery, ServiceResult<PagedResult<GroupDto>>>
    {
        public async Task<ServiceResult<PagedResult<GroupDto>>> Handle(GetGroupsQuery request, CancellationToken cancellationToken)
        {
            var query = dbContext.Groups
                .OrderByDescending(g => g.Created)
                .Select(g => new GroupDto(g.Id, g.Name, g.Description, g.Created));

            var pagedResult = await query.ToPagedListAsync(request.PageNumber, request.PageSize, cancellationToken);
            return ServiceResult<PagedResult<GroupDto>>.SuccessAsOk(pagedResult);
        }
    }

    // Endpoints
    public static class GroupEndpoints
    {
        public static RouteGroupBuilder MapGroupEndpoints(this RouteGroupBuilder group)
        {
            group.MapPost("/", async (CreateGroupCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command);
                return result.ToGenericResult();
            }).WithName("CreateGroup").MapToApiVersion(1, 0).AddEndpointFilter<ValidationFilter<CreateGroupCommand>>();

            group.MapPut("/{id:guid}", async (Guid id, UpdateGroupCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command with { Id = id });
                return result.ToGenericResult();
            }).WithName("UpdateGroup").MapToApiVersion(1, 0).AddEndpointFilter<ValidationFilter<UpdateGroupCommand>>();

            group.MapDelete("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new DeleteGroupCommand(id));
                return result.ToGenericResult();
            }).WithName("DeleteGroup").MapToApiVersion(1, 0);

            group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new GetGroupByIdQuery(id));
                return result.ToGenericResult();
            }).WithName("GetGroupById").MapToApiVersion(1, 0);

            group.MapGet("/", async ([AsParameters] GetGroupsQuery query, IMediator mediator) =>
            {
                var result = await mediator.Send(query);
                return result.ToGenericResult();
            }).WithName("GetGroups").MapToApiVersion(1, 0);

            return group;
        }
    }
}
