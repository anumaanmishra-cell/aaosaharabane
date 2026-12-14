namespace SevaSetu.Api;

public static class AuthCookies
{
    public const string Refresh = "ss_refresh";

    public static void Set(HttpResponse response, string token, bool https, bool development)
    {
        response.Cookies.Append(Refresh, token, Options(https, development));
    }

    public static void Clear(HttpResponse response, bool https, bool development)
    {
        response.Cookies.Delete(Refresh, Options(https, development));
    }

    static CookieOptions Options(bool https, bool development) => new()
    {
        HttpOnly = true,
        Secure = https,
        SameSite = https && !development ? SameSiteMode.None : SameSiteMode.Lax,
        Path = "/api/v1/auth",
        MaxAge = TimeSpan.FromDays(14)
    };
}
