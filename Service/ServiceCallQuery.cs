using Microsoft.EntityFrameworkCore;
using Zurvan.Entities;

namespace Zurvan.Service;

public static class ServiceCallQuery
{
    private static readonly HashSet<string> ExcludedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/favicon.ico",
        "/robots.txt"
    };

    public static bool ShouldPersistToDatabase(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        if (ExcludedPaths.Contains(path))
            return false;

        // ESB routes are /{service}/{version}/...
        return path.Length > 1 && path.IndexOf('/', 1) > 0;
    }

    public static IQueryable<ServiceCallLog> WhereGatewayApiCalls(this IQueryable<ServiceCallLog> query)
    {
        return query.Where(x =>
            x.Path != null &&
            x.Path != "/favicon.ico" &&
            x.Path != "/robots.txt" &&
            EF.Functions.Like(x.Path, "%/%") &&
            x.Path.Length > 1
        );
    }
}
