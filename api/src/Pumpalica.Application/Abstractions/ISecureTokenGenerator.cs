namespace Pumpalica.Application.Abstractions;

/// <summary>Random opaque tokens (refresh, invitation, e-mail links). Only the hash is ever stored.</summary>
public interface ISecureTokenGenerator
{
    SecureToken Generate();

    string Hash(string token);
}

public sealed record SecureToken(string Value, string Hash);
