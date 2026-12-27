using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using SolidarityConnect.Users.Application.Abstractions.Persistence;
using SolidarityConnect.Users.Application.Abstractions.Services;
using SolidarityConnect.Users.Application.Contracts.Dto;
using SolidarityConnect.Users.Domain.Common;
using SolidarityConnect.Users.Domain.Entities;
using SolidarityConnect.Users.Shared.Logging;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SolidarityConnect.Users.Application.Services
{
    public class AuthenticationService : IAuthenticationUserService
    {
        private readonly IRepositoryUoW _repositoryUoW;
        private readonly UserManager<UserEntity> _userManager;
        private readonly IValidator<UserForAuthenticationDTO> _authenticationRequestValidator;

        public AuthenticationService(
            IRepositoryUoW repositoryUoW,
            UserManager<UserEntity> userManager,
            IValidator<UserForAuthenticationDTO> authenticationRequestValidator)
        {
            _repositoryUoW = repositoryUoW;
            _userManager = userManager;
            _authenticationRequestValidator = authenticationRequestValidator;
        }

        public async Task<Result<string>> Login(UserForAuthenticationDTO userEntity)
        {            
            var validationResult = await IsValidAuthenticationRequest(userEntity);
            if (!validationResult.Success)
                return Result<string>.Error(validationResult.Message);

            var message = LogMessages.InvalidLoginInputs();
            var response = await _repositoryUoW.UserRepository.GetByEmail(userEntity.Email!);
            if (response is null)
            {
                Log.Warning(message);
                return Result<string>.Error(message);
            }

            var isPasswordValid = await _repositoryUoW.UserRepository.CheckPassword(response, userEntity.Password!);
            if (!isPasswordValid)
            {
                Log.Warning(message);
                return Result<string>.Error(message);
            }

            var token = await CreateAccessTokenAsync(response);
            Log.Information(LogMessages.LoginUserSuccess(response));
            return Result<string>.Ok(token);
        }

        private JwtSecurityToken GenerateTokenOptions(SigningCredentials signingCredentials, List<Claim> claims)
        {
            var tokenOptions = new JwtSecurityToken
            (
                issuer: "PedroIghor",
                audience: "https://localhost:5001",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: signingCredentials
            );
            Log.Information(LogMessages.TokenGenerateSuccess());
            return tokenOptions;
        }
        private SymmetricSecurityKey JwtSecret() => new(Encoding.UTF8.GetBytes("EAA4Cf4JnqYwBP9MSZC8cHvMSvmShHZBU27qQxZBS3ORNSoIdEz3me0QHZABLNBiEWtDmVLZBVeMF8QZCd"));


        private async Task<string> CreateAccessTokenAsync(UserEntity user)
        {
            var signingCredentials = new SigningCredentials(JwtSecret(), SecurityAlgorithms.HmacSha256);
            var claims = await GetUserClaimsAsync(user);
            var tokenOptions = GenerateTokenOptions(signingCredentials, claims);

            return new JwtSecurityTokenHandler().WriteToken(tokenOptions);
        }

        private async Task<List<Claim>> GetUserClaimsAsync(UserEntity user)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Email, user.Email ?? "")
            };

            if (!string.IsNullOrWhiteSpace(user.UserName))
                claims.Add(new Claim(ClaimTypes.Name, user.UserName));

            if (!string.IsNullOrWhiteSpace(user.Name))
                claims.Add(new Claim(ClaimTypes.GivenName, user.Name));

            var roles = await _userManager.GetRolesAsync(user);

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            return claims;
        }

        private async Task<Result<UserForAuthenticationDTO>> IsValidAuthenticationRequest(UserForAuthenticationDTO userEntity)
        {
            var requestValidator = await _authenticationRequestValidator.ValidateAsync(userEntity);

            if (!requestValidator.IsValid)
            {
                string errorMessage = string.Join(" ", requestValidator.Errors.Select(e => e.ErrorMessage));
                errorMessage = errorMessage.Replace(Environment.NewLine, "");
                Log.Warning(errorMessage);
                return Result<UserForAuthenticationDTO>.Error(errorMessage);
            }

            return Result<UserForAuthenticationDTO>.Ok();
        }
    }
}