using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Publimatik.Marketing.Application.Interfaces.Auth;
using Publimatik.Marketing.Domain.Interfaces.Security; // ✅ Nouvelle interface Domain
using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Publimatik.Marketing.Application.Services.Auth
{
    /// <summary>
    /// Service de gestion des tokens JWT
    /// </summary>
    public class JwtTokenService : IJwtTokenService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<JwtTokenService> _logger;
        private readonly ITokenRevocationStore _revocationStore;
        private static readonly ConcurrentDictionary<Guid, HashSet<string>> _userTokens = new();

        public JwtTokenService(IConfiguration configuration, ILogger<JwtTokenService> logger, ITokenRevocationStore revocationStore)
        {
            _configuration = configuration;
            _logger = logger;
            _revocationStore = revocationStore;
        }

        public string GenerateJwtToken(Guid userId, string email, string name, string role)
        {
            try
            {
                var secretKey = _configuration["Jwt:SecretKey"];
                if (string.IsNullOrEmpty(secretKey))
                {
                    throw new InvalidOperationException("JWT SecretKey not configured");
                }

                var key = Encoding.ASCII.GetBytes(secretKey);
                var securityKey = new SymmetricSecurityKey(key);
                var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

                var jti = Guid.NewGuid().ToString();
                var claims = new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                    new Claim(JwtRegisteredClaimNames.Email, email),
                    new Claim(JwtRegisteredClaimNames.Name, name ?? string.Empty),
                    new Claim("role", role),
                    new Claim(JwtRegisteredClaimNames.Jti, jti),
                    new Claim(JwtRegisteredClaimNames.Iat, 
                        new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds().ToString(), 
                        ClaimValueTypes.Integer64)
                };

                var expirationMinutes = Convert.ToDouble(_configuration["Jwt:ExpirationMinutes"] ?? "60");
                var token = new JwtSecurityToken(
                    issuer: _configuration["Jwt:Issuer"],
                    audience: _configuration["Jwt:Audience"],
                    claims: claims,
                    expires: DateTime.UtcNow.AddMinutes(expirationMinutes),
                    signingCredentials: credentials
                );

                var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

                // Associer le token à l'utilisateur
                if (!_userTokens.ContainsKey(userId))
                {
                    _userTokens[userId] = new HashSet<string>();
                }
                _userTokens[userId].Add(tokenString);

                _logger.LogDebug("Token JWT généré avec succès pour l'utilisateur {UserId}", userId);
                return tokenString;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la génération du token JWT pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<bool> ValidateTokenAsync(string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                {
                    return false;
                }

                // Vérifier si le token est révoqué
                if (await _revocationStore.IsTokenRevokedAsync(token))
                {
                    _logger.LogDebug("Token révoqué détecté");
                    return false;
                }

                var tokenHandler = new JwtSecurityTokenHandler();
                var secretKey = _configuration["Jwt:SecretKey"];
            
                if (string.IsNullOrEmpty(secretKey))
                {
                    _logger.LogError("JWT SecretKey not configured");
                    return false;
                }

                var key = Encoding.ASCII.GetBytes(secretKey);
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = _configuration["Jwt:Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero // Pas de tolérance pour l'expiration
                };

                tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);
                var jwt = validatedToken as JwtSecurityToken;
                var jti = jwt?.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;
                if (!string.IsNullOrEmpty(jti) && await _revocationStore.IsJtiRevokedAsync(jti))
                {
                    _logger.LogDebug("JTI révoqué détecté");
                    return false;
                }
                return validatedToken != null;
            }
            catch (SecurityTokenExpiredException)
            {
                _logger.LogDebug("Token JWT expiré");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Validation de token JWT échouée");
                return false;
            }
        }

        public Dictionary<string, string> ExtractClaimsFromToken(string token)
        {
            var claims = new Dictionary<string, string>();
        
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
            
                if (!tokenHandler.CanReadToken(token))
                {
                    return claims;
                }

                var jsonToken = tokenHandler.ReadJwtToken(token);
            
                foreach (var claim in jsonToken.Claims)
                {
                    claims[claim.Type] = claim.Value;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors de l'extraction des claims du token");
            }

            return claims;
        }

        public async Task RevokeTokenAsync(string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                { return; }
            
                // Supprimer le token des tokens actifs de l'utilisateur
                var claims = ExtractClaimsFromToken(token);
                Guid? userId = null;
                if (claims.TryGetValue(JwtRegisteredClaimNames.Sub, out var userIdStr) && Guid.TryParse(userIdStr, out var parsedUser))
                {
                    userId = parsedUser;
                    if (_userTokens.TryGetValue(parsedUser, out var userTokenSet))
                    {
                        userTokenSet.Remove(token);
                    }
                }
                string? jtiValue = null;
                if (claims.TryGetValue(JwtRegisteredClaimNames.Jti, out var jtiRaw)) jtiValue = jtiRaw;
                DateTime? exp = null;
                var handler = new JwtSecurityTokenHandler();
                if (handler.CanReadToken(token))
                {
                    var jwtTok = handler.ReadJwtToken(token);
                    exp = jwtTok.ValidTo.ToUniversalTime();
                }
                await _revocationStore.AddRevokedTokenAsync(token, jtiValue, userId, exp);

                _logger.LogDebug("Token révoqué avec succès");
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la révocation du token");
                throw;
            }
        }

        public async Task RevokeAllUserTokensAsync(Guid userId)
        {
            try
            {
                // Marquer tout pour l'utilisateur
                await _revocationStore.RevokeAllUserTokensAsync(userId);
                _userTokens.TryRemove(userId, out _);
                _logger.LogInformation("Tous les tokens de l'utilisateur {UserId} révoqués", userId);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la révocation de tous les tokens pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        /// <summary>
        /// Nettoie les anciens tokens révoqués pour éviter une fuite mémoire
        /// </summary>
        private static void CleanupRevokedTokens() { /* obsolète - conservé pour compat éventuelle */ }
    }
}
