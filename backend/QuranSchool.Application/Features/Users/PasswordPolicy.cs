using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Enums;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Users;

/// <summary>The rules for every new password. Passwords from before these rules keep working.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;

    /// <summary>Admins can see and change everything.</summary>
    public const int MinAdminLength = 12;

    /// <summary>A very short name, like "al", can be part of a good password by chance.</summary>
    private const int MinNameLength = 4;

    private const int MinDifferentCharacters = 4;

    /// <summary>The words that people try first. Numbers and signs around them do not help: "test1234!" is refused too.</summary>
    private static readonly HashSet<string> CommonWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "pass", "password", "passw0rd", "passe", "motdepasse", "mdp", "secret", "test", "testtest", "abc", "abcd", "abcde",
        "abcdef", "abcdefg", "abcdefgh", "qwer", "qwerty", "qwertyui", "qwertyuiop", "azer", "azerty", "azertyui",
        "azertyuiop", "q2w3e4r", "q2w3e4r5t", "q2w3e4r5t6y", "iloveyou", "jetaime", "hello", "bonjour", "welcome", "bienvenue",
        "salam", "admin", "administrator", "administrateur", "user", "student", "teacher", "parent", "eleve", "élève",
        "enseignant", "school", "ecole", "école", "quran", "coran", "bismillah", "assahaba", "companions"
    };

    /// <summary>Returns what is wrong with the password, or null when it can be used.</summary>
    public static Error? Check(string password, string username, string fullName, UserRole role)
    {
        if (role == UserRole.Admin && password.Length < MinAdminLength)
        {
            return DomainErrors.User.ShortAdminPassword;
        }

        if (password.Length < MinLength)
        {
            return DomainErrors.User.ShortPassword;
        }

        return IsEasy(password, [username.Trim(), .. fullName.Split(' ')]) ? DomainErrors.User.EasyPassword : null;
    }

    private static bool IsEasy(string password, IEnumerable<string> names)
    {
        var letters = password.Where(char.IsLetter).ToArray();
        // Only numbers and signs: a birthday or a phone number.
        if (letters.Length == 0 || password.Distinct().Count() < MinDifferentCharacters)
        {
            return true;
        }

        var start = password.IndexOf(letters[0]);
        var word = password[start..(password.LastIndexOf(letters[^1]) + 1)];
        return CommonWords.Contains(word) ||
            names.Any(name => name.Length >= MinNameLength && password.Contains(name, StringComparison.OrdinalIgnoreCase));
    }
}
