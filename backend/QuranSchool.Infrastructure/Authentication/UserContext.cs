using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Domain.Enums;

namespace QuranSchool.Infrastructure.Authentication;

public class UserContext : IUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid UserId => 
        _httpContextAccessor.HttpContext?.User is not null &&
        Guid.TryParse(_httpContextAccessor.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) 
            ? userId 
            : Guid.Empty;

    public bool IsAdmin => _httpContextAccessor.HttpContext?.User.IsInRole(nameof(UserRole.Admin)) ?? false;

    public string ClientAddress => Describe(_httpContextAccessor.HttpContext?.Connection.RemoteIpAddress);

    /// <summary>One connection has a whole block of IPv6 addresses, so only the first half identifies it.</summary>
    public static string Describe(IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(), 0, 8)
            : address.ToString();
    }
}
