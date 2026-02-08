using ClinicApp.Application.Features.Auth.User.GetUserById;
using ClinicApp.Persistence.Modules.Auth;
using ClinicApp.Shared.Extensions;
using ClinicApp.Shared.Pagination;
using ClinicApp.Shared.Result;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ClinicApp.Application.Features.Auth.User.GetUsers
{
    public record GetUsersQuery(int PageNumber = 1, int PageSize = 10) : IRequestByServiceResult<PagedResult<UserDto>>;

    public class GetUsersQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetUsersQuery, ServiceResult<PagedResult<UserDto>>>
    {
        public async Task<ServiceResult<PagedResult<UserDto>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
        {
            var query = dbContext.Users
                .OrderByDescending(u => u.Created)
                .Select(u => new UserDto(
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.PhoneNumber,
                    u.IdentityNumber,
                    u.Address,
                    u.Created));

            var pagedResult = await query.ToPagedListAsync(request.PageNumber, request.PageSize, cancellationToken);
            return ServiceResult<PagedResult<UserDto>>.SuccessAsOk(pagedResult);
        }
    }

    public static class GetUsersEndpoint
    {
        public static RouteGroupBuilder MapGetUsersEndpoint(this RouteGroupBuilder group)
        {
            group.MapGet("/", async ([AsParameters] GetUsersQuery query, IMediator mediator) =>
            {
                var result = await mediator.Send(query);
                return result.ToGenericResult();
            })
            .WithName("GetUsers")
            .MapToApiVersion(1, 0);

            return group;
        }
    }
}
