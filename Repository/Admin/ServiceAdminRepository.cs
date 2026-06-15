using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Entities;

namespace Zurvan.Repository.Admin;

public class ServiceAdminRepository(EsbDbContext db)
{
    public Task<List<Entities.Service>> GetAllAsync() =>
        db.Services
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Version)
            .ToListAsync();

    public Task<Entities.Service?> GetByIdAsync(int id) =>
        db.Services
            .Include(s => s.ServiceSecurityScheme)
            .ThenInclude(ss => ss!.SecurityScheme)
            .Include(s => s.Operations)
            .ThenInclude(o => o.Headers)
            .Include(s => s.Operations)
            .ThenInclude(o => o.Parameters)
            .Include(s => s.Contacts)
            .Include(s => s.Document)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<Entities.Service> CreateAsync(Entities.Service service)
    {
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return service;
    }

    public async Task UpdateAsync(Entities.Service service)
    {
        db.Services.Update(service);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null) return;
        db.Services.Remove(service);
        await db.SaveChangesAsync();
    }

    public Task<List<Operation>> GetAllOperationsAsync() =>
        db.Operations
            .AsNoTracking()
            .Include(o => o.Service)
            .OrderBy(o => o.Service!.Name)
            .ThenBy(o => o.Service!.Version)
            .ThenBy(o => o.Priority)
            .ThenBy(o => o.Path)
            .ToListAsync();

    public Task<Operation?> GetOperationAsync(int id) =>
        db.Operations
            .Include(o => o.Headers)
            .Include(o => o.Parameters)
            .FirstOrDefaultAsync(o => o.Id == id);

    public Task<Operation?> GetOperationWithServiceAsync(int id) =>
        db.Operations
            .AsNoTracking()
            .Include(o => o.Headers)
            .Include(o => o.Parameters)
            .Include(o => o.Service)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<Operation> CreateOperationAsync(Operation operation)
    {
        db.Operations.Add(operation);
        await db.SaveChangesAsync();
        return operation;
    }

    public async Task UpdateOperationAsync(Operation operation)
    {
        db.Operations.Update(operation);
        await db.SaveChangesAsync();
    }

    public async Task DeleteOperationAsync(int id)
    {
        var operation = await db.Operations.FindAsync(id);
        if (operation is null) return;
        db.Operations.Remove(operation);
        await db.SaveChangesAsync();
    }

    public async Task<Header> AddHeaderAsync(Header header)
    {
        db.Headers.Add(header);
        await db.SaveChangesAsync();
        return header;
    }

    public async Task DeleteHeaderAsync(int id)
    {
        var header = await db.Headers.FindAsync(id);
        if (header is null) return;
        db.Headers.Remove(header);
        await db.SaveChangesAsync();
    }

    public async Task<OperationParameter> AddParameterAsync(OperationParameter parameter)
    {
        db.OperationParameters.Add(parameter);
        await db.SaveChangesAsync();
        return parameter;
    }

    public async Task DeleteParameterAsync(int id)
    {
        var parameter = await db.OperationParameters.FindAsync(id);
        if (parameter is null) return;
        db.OperationParameters.Remove(parameter);
        await db.SaveChangesAsync();
    }
}
