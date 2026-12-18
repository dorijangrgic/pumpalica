using Microsoft.AspNetCore.WebUtilities;
using Pumpalica.Api.Application.Security;
using System.Security.Cryptography;
using System.Text;

namespace Pumpalica.Api.Infrastructure.Security;

internal sealed class SecureTokenGenerator : ISecureTokenGenerator
{
    private const int TokenBytes = 32;

    public SecureToken Generate()
    {
        var value = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(TokenBytes));
        return new SecureToken(value, Hash(value));
    }

    public string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
