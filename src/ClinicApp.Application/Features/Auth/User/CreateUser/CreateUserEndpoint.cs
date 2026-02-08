using ClinicApp.Domain.Modules.Auth.Entities;
using ClinicApp.Persistence.Modules.Auth;
using ClinicApp.Shared.Extensions;
using ClinicApp.Shared.Filters;
using ClinicApp.Shared.Result;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace ClinicApp.Application.Features.Auth.User.CreateUser
{
    // Command
    public record CreateUserCommand(
        string FirstName,
        string LastName,
        string Email,
        string Password,
        string PhoneNumber,
        string IdentityNumber,
        string Address) : IRequestByServiceResult<Guid>;

    // Response DTO
    public record CreateUserResponse(Guid Id);

    // Validator
    public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
    {
        public CreateUserCommandValidator()
        {
            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("Ad alanı zorunludur.")
                .MaximumLength(100).WithMessage("Ad alanı en fazla 100 karakter olabilir.");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("Soyad alanı zorunludur.")
                .MaximumLength(100).WithMessage("Soyad alanı en fazla 100 karakter olabilir.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta alanı zorunludur.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.")
                .MaximumLength(256).WithMessage("E-posta alanı en fazla 256 karakter olabilir.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Şifre alanı zorunludur.")
                .MinimumLength(6).WithMessage("Şifre en az 6 karakter olmalıdır.");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Telefon numarası alanı zorunludur.")
                .MaximumLength(20).WithMessage("Telefon numarası en fazla 20 karakter olabilir.");

            RuleFor(x => x.IdentityNumber)
                .NotEmpty().WithMessage("TC Kimlik No alanı zorunludur.")
                .MaximumLength(20).WithMessage("TC Kimlik No en fazla 20 karakter olabilir.");

            RuleFor(x => x.Address)
                .MaximumLength(500).WithMessage("Adres alanı en fazla 500 karakter olabilir.");
        }
    }

    // Handler
    public class CreateUserCommandHandler(AuthDbContext dbContext) : IRequestHandler<CreateUserCommand, ServiceResult<Guid>>
    {
        public async Task<ServiceResult<Guid>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
        {
            // Check if email already exists
            var existingUser = dbContext.Users.FirstOrDefault(u => u.Email == request.Email);
            if (existingUser is not null)
            {
                return ServiceResult<Guid>.Error("Bu e-posta adresi zaten kayıtlıdır.", HttpStatusCode.Conflict);
            }

            // Check if identity number already exists
            var existingIdentity = dbContext.Users.FirstOrDefault(u => u.IdentityNumber == request.IdentityNumber);
            if (existingIdentity is not null)
            {
                return ServiceResult<Guid>.Error("Bu TC Kimlik No zaten kayıtlıdır.", HttpStatusCode.Conflict);
            }

            // Generate password hash
            var (passwordHash, passwordSalt) = CreatePasswordHash(request.Password);

            var user = new Domain.Modules.Auth.Entities.User
            {
                Id = Guid.CreateVersion7(),
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                IdentityNumber = request.IdentityNumber,
                Address = request.Address,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Created = DateTime.UtcNow,
                CreatedBy = "System"
            };

            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync(cancellationToken);

            return ServiceResult<Guid>.SuccessAsCreated(user.Id, $"/api/v1/users/{user.Id}");
        }

        private static (string Hash, string Salt) CreatePasswordHash(string password)
        {
            using var hmac = new HMACSHA512();
            var salt = Convert.ToBase64String(hmac.Key);
            var hash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(password)));
            return (hash, salt);
        }
    }

    // Endpoint
    public static class CreateUserEndpoint
    {
        public static RouteGroupBuilder MapCreateUserEndpoint(this RouteGroupBuilder group)
        {
            group.MapPost("/", async (CreateUserCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command);
                return result.ToGenericResult();
            })
            .WithName("CreateUser")
            .MapToApiVersion(1, 0)
            .AddEndpointFilter<ValidationFilter<CreateUserCommand>>();

            return group;
        }
    }
}
