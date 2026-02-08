using ClinicApp.Persistence.Modules.Auth;
using ClinicApp.Shared.Extensions;
using ClinicApp.Shared.Result;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ClinicApp.Application.Features.Auth.User.GetUserById
{
    public record UserDto(
        Guid Id,
        string FirstName,
        string LastName,
        string Email,
        string PhoneNumber,
        string IdentityNumber,
        string Address,
        DateTime Created);

    public record GetUserByIdQuery(Guid Id) : IRequestByServiceResult<UserDto>;

    public class GetUserByIdQueryHandler(AuthDbContext dbContext) : IRequestHandler<GetUserByIdQuery, ServiceResult<UserDto>>
    {
        public async Task<ServiceResult<UserDto>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
        {
            var user = await dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

            if (user is null)
                return ServiceResult<UserDto>.Error("Kullanıcı bulunamadı.", HttpStatusCode.NotFound);

            var dto = new UserDto(
                user.Id,
                user.FirstName,
                user.LastName,
                user.Email,
                user.PhoneNumber,
                user.IdentityNumber,
                user.Address,
                user.Created);

            return ServiceResult<UserDto>.SuccessAsOk(dto);
        }
    }

    public static class GetUserByIdEndpoint
    {
        public static RouteGroupBuilder MapGetUserByIdEndpoint(this RouteGroupBuilder group)
        {
            group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new GetUserByIdQuery(id));
                return result.ToGenericResult();
            })
            .WithName("GetUserById")
            .MapToApiVersion(1, 0);

            return group;
        }
    }
}
