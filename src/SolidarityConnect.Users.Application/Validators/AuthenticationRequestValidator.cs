using FluentValidation;
using SolidarityConnect.Users.Application.Contracts.Dto;

namespace SolidarityConnect.Users.Application.Validators
{
    public class AuthenticationRequestValidator : AbstractValidator<UserForAuthenticationDTO>
    {
        public AuthenticationRequestValidator()
        {
            RuleFor(p => p.Email)
                .NotEmpty()
                    .WithMessage("Email is required.");

            RuleFor(p => p.Password)
                .NotEmpty()
                    .WithMessage("Password is required.");
        }
    }
}