namespace Pumpalica.Api.Application.Security;

/// <summary>Random opaque tokens (refresh, invitation, e-mail links). Only the hash is ever stored.</summary>
public interface ISecureTokenGenerator
{
    SecureToken Generate();

    string Hash(string token);
}
