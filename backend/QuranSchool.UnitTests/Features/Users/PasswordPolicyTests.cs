using FluentAssertions;
using QuranSchool.Application.Features.Users;
using QuranSchool.Domain.Enums;
using QuranSchool.Domain.Errors;
using Xunit;

namespace QuranSchool.UnitTests.Features.Users;

public class PasswordPolicyTests
{
    [Theory]
    [InlineData("river 72", UserRole.Student)]
    [InlineData("river 72", UserRole.Teacher)]
    [InlineData("contest 48", UserRole.Student)]
    [InlineData("blue river 7", UserRole.Admin)]
    public void Check_ShouldAccept_LongEnoughPasswords(string password, UserRole role) =>
        PasswordPolicy.Check(password, "amine.h", "Yusuf Al Haddad", role).Should().BeNull();

    [Fact]
    public void Check_ShouldRefuse_ShortPasswords()
    {
        PasswordPolicy.Check("river 7", "amine.h", "Yusuf Al Haddad", UserRole.Parent).Should().Be(DomainErrors.User.ShortPassword);
        PasswordPolicy.Check("blue river7", "amine.h", "Yusuf Al Haddad", UserRole.Admin).Should().Be(DomainErrors.User.ShortAdminPassword);
    }

    [Theory]
    [InlineData("Password123")]
    [InlineData("AZERTY123")]
    [InlineData("zzzzzzzzzz")]
    [InlineData("Amine.H2026")]
    [InlineData("haddad 2026")]
    [InlineData("abc12345")]
    [InlineData("!test1234")]
    [InlineData("École2026")]
    [InlineData("12341234")]
    [InlineData("06 12 34 56 78")]
    [InlineData("        ")]
    [InlineData("abababab")]
    public void Check_ShouldRefuse_EasyPasswords(string password) =>
        PasswordPolicy.Check(password, "amine.h", "Yusuf Al Haddad", UserRole.Student).Should().Be(DomainErrors.User.EasyPassword);

    [Fact]
    public void Check_ShouldIgnore_VeryShortUsernames() =>
        PasswordPolicy.Check("small river", "al", "Al", UserRole.Student).Should().BeNull();
}
