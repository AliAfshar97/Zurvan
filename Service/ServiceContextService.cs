using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;

using Azure.Core;

using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Exceptions;
using EsbOne.Repository;

using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EsbOne.Service;

public class ServiceContextService
{
    private readonly ServiceContextRepository _serviceContextRepository;

    public ServiceContextService(ServiceContextRepository serviceContextRepository)
    {
        _serviceContextRepository = serviceContextRepository;
    }

    public async Task<Entities.Service?> GetServiceByServiceName(string serviceName, string version)
    {
        var service = await _serviceContextRepository.GetServiceByServiceName(serviceName, version);
        return service;
    }
}