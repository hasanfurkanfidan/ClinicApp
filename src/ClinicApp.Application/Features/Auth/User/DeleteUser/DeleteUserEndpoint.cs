using ClinicApp.Persistence.Modules.Auth;
using ClinicApp.Shared.Extensions;
using ClinicApp.Shared.Result;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ClinicApp.Application.Features.Auth.User.DeleteUser
{
    public record DeleteUserCommand(Guid Id) : IRequestByServiceResult;

    public class DeleteUserCommandHandler(AuthDbContext dbContext) : IRequestHandler<DeleteUserCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);
            if (user is null)
                return ServiceResult.ErrorAsNotFound();

            dbContext.Users.Remove(user);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    public static class DeleteUserEndpoint
    {
        public static RouteGroupBuilder MapDeleteUserEndpoint(this RouteGroupBuilder group)
        {
            group.MapDelete("/{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new DeleteUserCommand(id));
                return result.ToGenericResult();
            })
            .WithName("DeleteUser")
            .MapToApiVersion(1, 0);

            return group;
        }
    }
}
