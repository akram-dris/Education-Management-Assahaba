using System.Text;

namespace QuranSchool.API;

/// <summary>Stops the backend from going online with settings that everybody knows.</summary>
public static class ProductionSettings
{
    private const int MinSecretLength = 32;

    public static void Check(IConfiguration configuration)
    {
        var secret = configuration["JWT_SECRET_KEY"] ?? string.Empty;
        if (Encoding.UTF8.GetByteCount(secret) < MinSecretLength || secret.StartsWith("your-super-secret", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Set JWT_SECRET_KEY to a random text of at least {MinSecretLength} characters. Anyone who knows it can log in as anyone.");
        }

        var connection = (configuration["DEFAULT_CONNECTION"] ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal);
        if (connection.Length == 0 || $"{connection};".Contains("Password=postgres;", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Set DEFAULT_CONNECTION, with a database password that is not the example.");
        }
    }
}
