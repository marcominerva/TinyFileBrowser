using System.Text;
using System.Text.RegularExpressions;

namespace TinyFileBrowser.Authentication;

public partial class BasicAuthenticationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var authorization = context.Request.Headers.Authorization.ToString();

        if (!TryGetBasicCredentials(authorization, out var userName, out var password) ||
            userName != password)
        {
            context.Response.Headers.WWWAuthenticate = "Basic realm=\"File browser\"";
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            return;
        }

        await next(context);
    }

    private static bool TryGetBasicCredentials(string authorization, out string? userName, out string? password)
    {
        userName = null;
        password = null;

        if (!BasicAuthorizationHeaderRegex.IsMatch(authorization))
        {
            return false;
        }

        string[] values;
        try
        {
            values = Encoding.UTF8.GetString(Convert.FromBase64String(BasicAuthorizationHeaderRegex.Replace(authorization, "$1"))).Split(':', count: 2);
        }
        catch (FormatException)
        {
            return false;
        }

        userName = values.ElementAtOrDefault(0);
        password = values.ElementAtOrDefault(1);

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        return true;
    }

    [GeneratedRegex(@"Basic (.*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BasicAuthorizationHeaderRegex { get; }
}