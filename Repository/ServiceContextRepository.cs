using EsbOne.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EsbOne.Repository
{
    public class ServiceContextRepository
    {
        private readonly EsbDbContext _dbContext;
        public ServiceContextRepository(EsbDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Entities.Service?> GetServiceByServiceName(string serviceName,string version)
        {
            var service = await _dbContext.Services.Include(x=>x.ServiceSecurityScheme.SecurityScheme)
                .Include(x => x.Operations)
                .ThenInclude(endpoint => endpoint.Headers)
                .FirstOrDefaultAsync(x =>
                x.Name.ToLower() == serviceName.ToLower() && x.Version.ToLower() == version);
            return service;
        }



        public async Task<IList<Entities.Service>> GetServices()
        {
            var service = await _dbContext.Services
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
            await _dbContext.Services.AddAsync(service);

            // save
            await _dbContext.SaveChangesAsync();

            return service;
        }
    }
}
