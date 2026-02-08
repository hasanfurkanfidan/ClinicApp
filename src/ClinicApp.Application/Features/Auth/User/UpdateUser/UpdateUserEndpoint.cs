using ClinicApp.Persistence.Modules.Auth;
using ClinicApp.Shared.Extensions;
using ClinicApp.Shared.Filters;
using ClinicApp.Shared.Result;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ClinicApp.Application.Features.Auth.User.UpdateUser
{
    public record UpdateUserCommand(
        Guid Id,
        string FirstName,
        string LastName,
        string Email,
        string PhoneNumber,
        string IdentityNumber,
        string Address) : IRequestByServiceResult;

    public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
    {
        public UpdateUserCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty().WithMessage("Id alanı zorunludur.");
            RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
            RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(20);
            RuleFor(x => x.IdentityNumber).NotEmpty().MaximumLength(20);
            RuleFor(x => x.Address).MaximumLength(500);
        }
    }

    public class UpdateUserCommandHandler(AuthDbContext dbContext) : IRequestHandler<UpdateUserCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);
            if (user is null)
                return ServiceResult.ErrorAsNotFound();

            var emailExists = await dbContext.Users.AnyAsync(u => u.Email == request.Email && u.Id != request.Id, cancellationToken);
            if (emailExists)
                return ServiceResult.Error("Bu e-posta adresi başka bir kullanıcı tarafından kullanılıyor.", HttpStatusCode.Conflict);

            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            user.Email = request.Email;
            user.PhoneNumber = request.PhoneNumber;
            user.IdentityNumber = request.IdentityNumber;
            user.Address = request.Address;
            user.Updated = DateTime.UtcNow;
            user.UpdatedBy = "System";

            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult.SuccessAsNoContent();
        }
    }

    public static class UpdateUserEndpoint
    {
        public static RouteGroupBuilder MapUpdateUserEndpoint(this RouteGroupBuilder group)
        {
            group.MapPut("/{id:guid}", async (Guid id, UpdateUserCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command with { Id = id });
                return result.ToGenericResult();
            })
            .WithName("UpdateUser")
            .MapToApiVersion(1, 0)
            .AddEndpointFilter<ValidationFilter<UpdateUserCommand>>();

            return group;
        }
    }
}
