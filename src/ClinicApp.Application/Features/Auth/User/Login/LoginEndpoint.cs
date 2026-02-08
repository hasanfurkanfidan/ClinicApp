using ClinicApp.Persistence.Modules.Auth;
using ClinicApp.Shared.Extensions;
using ClinicApp.Shared.Filters;
using ClinicApp.Shared.Result;
using ClinicApp.Shared.Token;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace ClinicApp.Application.Features.Auth.User.Login
{
    // Command
    public record LoginCommand(string Email, string Password) : IRequestByServiceResult<LoginResponse>;

    // Response DTO
    public record LoginResponse(string AccessToken, string RefreshToken, Guid UserId, string FullName);

    // Validator
    public class LoginCommandValidator : AbstractValidator<LoginCommand>
    {
        public LoginCommandValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta alanı zorunludur.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Şifre alanı zorunludur.");
        }
    }

    // Handler
    public class LoginCommandHandler(AuthDbContext dbContext, IJwtService jwtService) : IRequestHandler<LoginCommand, ServiceResult<LoginResponse>>
    {
        public async Task<ServiceResult<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var user = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

            if (user is null)
            {
                return ServiceResult<LoginResponse>.Error("E-posta veya şifre hatalı.", HttpStatusCode.Unauthorized);
            }

            if (!VerifyPasswordHash(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                return ServiceResult<LoginResponse>.Error("E-posta veya şifre hatalı.", HttpStatusCode.Unauthorized);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}")
            };

            var accessToken = jwtService.GenerateAccessToken(claims);
            var refreshToken = jwtService.GenerateRefreshToken();

            var response = new LoginResponse(
                AccessToken: accessToken,
                RefreshToken: refreshToken,
                UserId: user.Id,
                FullName: $"{user.FirstName} {user.LastName}"
            );

            return ServiceResult<LoginResponse>.SuccessAsOk(response);
        }

        private static bool VerifyPasswordHash(string password, string storedHash, string storedSalt)
        {
            var saltBytes = Convert.FromBase64String(storedSalt);
            using var hmac = new HMACSHA512(saltBytes);
            var computedHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(password)));
            return computedHash == storedHash;
        }
    }

    // Endpoint
    public static class LoginEndpoint
    {
        public static RouteGroupBuilder MapLoginEndpoint(this RouteGroupBuilder group)
        {
            group.MapPost("/login", async (LoginCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command);
                return result.ToGenericResult();
            })
            .WithName("Login")
            .MapToApiVersion(1, 0)
            .AddEndpointFilter<ValidationFilter<LoginCommand>>()
            .AllowAnonymous();

            return group;
        }
    }
}
