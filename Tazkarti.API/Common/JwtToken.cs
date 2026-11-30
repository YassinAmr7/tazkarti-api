namespace Tazkarti.API.Common;

public class JwtToken
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
