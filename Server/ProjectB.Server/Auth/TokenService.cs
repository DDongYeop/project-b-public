using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ProjectB.Server.Auth;

/// <summary>
/// 접속 토큰(JWT) 발급. 지금은 게스트 로그인(기기 ID)만. 출시 전에 Google Play 게임즈 / Apple 로그인을 붙인다.
/// 서명 키는 설정 Auth:SigningKey (운영에서는 환경 변수 Auth__SigningKey로 넣는다).
/// </summary>
public class TokenService
{
    public const string Issuer = "project-b";
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    private readonly SymmetricSecurityKey key;

    public TokenService(string signingKey)
    {
        if (string.IsNullOrEmpty(signingKey) || signingKey.Length < 32)
            throw new InvalidOperationException("Auth:SigningKey는 32자 이상이어야 합니다.");
        key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
    }

    public SymmetricSecurityKey Key => key;

    public string Issue(string playerId)
    {
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Issuer,
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, playerId) },
            expires: DateTime.UtcNow.Add(Lifetime),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
