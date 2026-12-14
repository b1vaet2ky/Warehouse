using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using WarehouseApi.DTOs;
using WarehouseApi.Models;

namespace WarehouseApi.Security
{
    public class JwtService
    {
        private readonly IConfiguration configuration;

        public JwtService(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        public LoginResponse GenerateToken(ApiUser user)
        {
            string key = configuration["Jwt:Key"]
                ?? throw new InvalidOperationException(
                    "Секретный JWT-ключ не настроен.");

            string issuer = configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException(
                    "Параметр Jwt:Issuer не настроен.");

            string audience = configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException(
                    "Параметр Jwt:Audience не настроен.");

            int expiresMinutes =
                configuration.GetValue<int>(
                    "Jwt:ExpiresMinutes", 60);

            if (expiresMinutes <= 0)
            {
                throw new InvalidOperationException(
                    "Некорректный срок действия JWT.");
            }

            byte[] keyBytes = Convert.FromBase64String(key);

            if (keyBytes.Length < 32)
            {
                throw new InvalidOperationException(
                    "JWT-ключ должен содержать не менее 32 байт.");
            }

            var securityKey =
                new SymmetricSecurityKey(keyBytes);

            var credentials = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256);

            DateTime issuedAt = DateTime.UtcNow;

            DateTime expiresAt =
                issuedAt.AddMinutes(expiresMinutes);

            var claims = new List<Claim>
            {
                new Claim(
                    JwtRegisteredClaimNames.Sub,
                    user.Id.ToString()),

                new Claim(
                    JwtRegisteredClaimNames.UniqueName,
                    user.Login),

                new Claim(
                    "fullName",
                    user.FullName),

                new Claim(
                    "role",
                    user.Role),

                new Claim(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString()),

                new Claim(
                    JwtRegisteredClaimNames.Iat,
                    new DateTimeOffset(issuedAt)
                        .ToUnixTimeSeconds().ToString(),
                    ClaimValueTypes.Integer64)
            };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: issuedAt,
                expires: expiresAt,
                signingCredentials: credentials);

            string tokenString =
                new JwtSecurityTokenHandler()
                    .WriteToken(token);

            return new LoginResponse
            {
                Token = tokenString,

                TokenType = "Bearer",

                ExpiresAt = expiresAt,

                UserId = user.Id,

                Login = user.Login,

                FullName = user.FullName,

                Role = user.Role
            };
        }
    }
}