using Microsoft.EntityFrameworkCore;
using Zurvan.Context;

namespace Zurvan.Repository
{
    public class ServiceContextRepository(EsbDbContext dbContext)
    {
        public async Task<Entities.Service?> GetServiceByServiceName(string serviceName,string version)
        {
            var service = await dbContext.Services.Include(x=>x.ServiceSecurityScheme.SecurityScheme)
                .Include(x => x.Operations)
                .ThenInclude(endpoint => endpoint.Headers)
                .FirstOrDefaultAsync(x =>
                x.Name.ToLower() == serviceName.ToLower() && x.Version.ToLower() == version);
            return service;
        }



        public async Task<IList<Entities.Service>> GetServices()
        {
            var service = await dbContext.Services
                .Include(x => x.ServiceSecurityScheme.SecurityScheme)
                .Include(x => x.Operations)
                .ThenInclude(endpoint => endpoint.Headers)
                .Include(x => x.Operations)
                .ThenInclude(endpoint => endpoint.Parameters)
                //.ThenInclude(param => param.Schema)
                .ToListAsync();

            return service;
        }



        public async Task<Entities.Service> AddService(Entities.Service service)
        {
            // add کامل graph
            await dbContext.Services.AddAsync(service);

            // save
            await dbContext.SaveChangesAsync();

            return service;
        }
    }
}
