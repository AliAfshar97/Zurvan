using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Entities;

namespace Zurvan.Repository.Admin;

public class SecurityAdminRepository(EsbDbContext db)
{
    public Task<List<SecurityScheme>> GetSchemesAsync() =>
        db.SecuritySchemes.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

    public Task<SecurityScheme?> GetSchemeByIdAsync(int id) =>
        db.SecuritySchemes.FindAsync(id).AsTask();

    public async Task<SecurityScheme> CreateSchemeAsync(SecurityScheme scheme)
    {
        db.SecuritySchemes.Add(scheme);
        await db.SaveChangesAsync();
        return scheme;
    }

    public async Task UpdateSchemeAsync(SecurityScheme scheme)
    {
        db.SecuritySchemes.Update(scheme);
        await db.SaveChangesAsync();
    }

    public async Task DeleteSchemeAsync(int id)
    {
        var scheme = await db.SecuritySchemes.FindAsync(id);
        if (scheme is null) return;
        db.SecuritySchemes.Remove(scheme);
        await db.SaveChangesAsync();
    }

    public Task<List<ServiceSecurityScheme>> GetServiceSchemesAsync() =>
        db.ServiceSecuritySchemes
            .AsNoTracking()
            .Include(s => s.SecurityScheme)
            .OrderBy(s => s.Id)
            .ToListAsync();

    public async Task<ServiceSecurityScheme> CreateServiceSchemeAsync(ServiceSecurityScheme scheme)
    {
        db.ServiceSecuritySchemes.Add(scheme);
        await db.SaveChangesAsync();
        return scheme;
    }

    public async Task UpdateServiceSchemeAsync(ServiceSecurityScheme scheme)
    {
        db.ServiceSecuritySchemes.Update(scheme);
        await db.SaveChangesAsync();
    }

    public async Task DeleteServiceSchemeAsync(int id)
    {
        var scheme = await db.ServiceSecuritySchemes.FindAsync(id);
        if (scheme is null) return;
        db.ServiceSecuritySchemes.Remove(scheme);
        await db.SaveChangesAsync();
    }
}
