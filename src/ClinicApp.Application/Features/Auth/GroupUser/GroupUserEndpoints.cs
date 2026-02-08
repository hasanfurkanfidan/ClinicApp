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

namespace ClinicApp.Application.Features.Auth.GroupUser
{
    // DTOs
    public record GroupUserDto(Guid Id, Guid GroupId, string GroupName, Guid UserId, string UserFullName, DateTime Created);

    // Create
    public record CreateGroupUserCommand(Guid GroupId, Guid UserId) : IRequestByServiceResult<Guid>;

    public class CreateGroupUserCommandValidator : AbstractValidator<CreateGroupUserCommand>
    {
        public CreateGroupUserCommandValidator()
        {
            RuleFor(x => x.GroupId).NotEmpty();
            RuleFor(x => x.UserId).NotEmpty();
        }
    }

    public class CreateGroupUserCommandHandler(AuthDbContext dbContext) : IRequestHandler<CreateGroupUserCommand, ServiceResult<Guid>>
    {
        public async Task<ServiceResult<Guid>> Handle(CreateGroupUserCommand request, CancellationToken cancellationToken)
        {
            var groupExists = await dbContext.Groups.AnyAsync(g => g.Id == request.GroupId, cancellationToken);
            if (!groupExists)
                return ServiceResult<Guid>.Error("Grup bulunamadı.", HttpStatusCode.NotFound);

            var userExists = await dbContext.Users.AnyAsync(u => u.Id == request.UserId, cancellationToken);
            if (!userExists)
                return ServiceResult<Guid>.Error("Kullanıcı bulunamadı.", HttpStatusCode.NotFound);

            var exists = await dbContext.GroupUsers.AnyAsync(gu => gu.GroupId == request.GroupId && gu.UserId == request.UserId, cancellationToken);
            if (exists)
                return ServiceResult<Guid>.Error("Bu kullanıcı zaten bu gruba ekli.", HttpStatusCode.Conflict);

            var groupUser = new Domain.Modules.Auth.Entities.GroupUser
            {
                Id = Guid.CreateVersion7(),
                GroupId = request.GroupId,
                UserId = request.UserId,
                Created = DateTime.UtcNow,
                CreatedBy = "System"
            };

            dbContext.GroupUsers.Add(groupUser);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<Guid>.SuccessAsCreated(groupUser.Id, $"/api/v1/group-users/{groupUser.Id}");
        }
    }

    // Delete
    public record DeleteGroupUserCommand(Guid Id) : IRequestByServiceResult;

    public class DeleteGroupUserCommandHandler(AuthDbContext dbContext) : IRequestHandler<DeleteGroupUserCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(DeleteGroupUserCommand request, CancellationToken cancellationToken)
        {
            var groupUser = await dbContext.GroupUsers.FirstOrDefaultAsync(gu => gu.Id == request.Id, cancellationToken);
            if (groupUser is null)
                return ServiceResult.ErrorAsNotFound();

            dbContext.GroupUsers.Remove(groupUser);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    // GetById
    public record GetGroupUserByIdQuery(Guid Id) : IRequestByServiceResult<GroupUserDto>;

    public class GetGroupUserByIdQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetGroupUserByIdQuery, ServiceResult<GroupUserDto>>
    {
        public async Task<ServiceResult<GroupUserDto>> Handle(GetGroupUserByIdQuery request, CancellationToken cancellationToken)
        {
            var groupUser = await dbContext.GroupUsers
                .Include(gu => gu.Group)
                .Include(gu => gu.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(gu => gu.Id == request.Id, cancellationToken);

            if (groupUser is null)
                return ServiceResult<GroupUserDto>.Error("Grup-Kullanıcı ilişkisi bulunamadı.", HttpStatusCode.NotFound);

            return ServiceResult<GroupUserDto>.SuccessAsOk(new GroupUserDto(
                groupUser.Id, groupUser.GroupId, groupUser.Group.Name, groupUser.UserId, 
                $"{groupUser.User.FirstName} {groupUser.User.LastName}", groupUser.Created));
        }
    }

    // GetAll Paginated
    public record GetGroupUsersQuery(int PageNumber = 1, int PageSize = 10, Guid? GroupId = null, Guid? UserId = null) : IRequestByServiceResult<PagedResult<GroupUserDto>>;

    public class GetGroupUsersQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetGroupUsersQuery, ServiceResult<PagedResult<GroupUserDto>>>
    {
        public async Task<ServiceResult<PagedResult<GroupUserDto>>> Handle(GetGroupUsersQuery request, CancellationToken cancellationToken)
        {
            var query = dbContext.GroupUsers
                .Include(gu => gu.Group)
                .Include(gu => gu.User)
                .AsQueryable();

            if (request.GroupId.HasValue)
                query = query.Where(gu => gu.GroupId == request.GroupId.Value);

            if (request.UserId.HasValue)
                query = query.Where(gu => gu.UserId == request.UserId.Value);

            var projectedQuery = query
                .OrderByDescending(gu => gu.Created)
                .Select(gu => new GroupUserDto(gu.Id, gu.GroupId, gu.Group.Name, gu.UserId, 
                    gu.User.FirstName + " " + gu.User.LastName, gu.Created));

            var pagedResult = await projectedQuery.ToPagedListAsync(request.PageNumber, request.PageSize, cancellationToken);
            return ServiceResult<PagedResult<GroupUserDto>>.SuccessAsOk(pagedResult);
        }
    }

    // Endpoints
    public static class GroupUserEndpoints
    {
        public static RouteGroupBuilder MapGroupUserEndpoints(this RouteGroupBuilder group)
        {
            group.MapPost("/", async (CreateGroupUserCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command);
                return result.ToGenericResult();
            }).WithName("CreateGroupUser").MapToApiVersion(1, 0).AddEndpointFilter<ValidationFilter<CreateGroupUserCommand>>();

            group.MapDelete("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new DeleteGroupUserCommand(id));
                return result.ToGenericResult();
            }).WithName("DeleteGroupUser").MapToApiVersion(1, 0);

            group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new GetGroupUserByIdQuery(id));
                return result.ToGenericResult();
            }).WithName("GetGroupUserById").MapToApiVersion(1, 0);

            group.MapGet("/", async ([AsParameters] GetGroupUsersQuery query, IMediator mediator) =>
            {
                var result = await mediator.Send(query);
                return result.ToGenericResult();
            }).WithName("GetGroupUsers").MapToApiVersion(1, 0);

            return group;
        }
    }
}
