using FluentAssertions;
using QuranSchool.Application.Common;
using Xunit;

namespace QuranSchool.UnitTests.Common;

public class SchoolDateTests
{
    [Theory]
    // Winter: five hours behind the universal time
    [InlineData("2027-01-10T00:30:00Z", "2027-01-09")]
    [InlineData("2027-01-10T04:59:00Z", "2027-01-09")]
    [InlineData("2027-01-10T05:00:00Z", "2027-01-10")]
    // Summer: four hours
    [InlineData("2027-07-11T03:59:00Z", "2027-07-10")]
    [InlineData("2027-07-11T04:00:00Z", "2027-07-11")]
    public void At_ShouldChangeAtMidnightInQuebec(string utc, string date) =>
        SchoolDate.At(DateTimeOffset.Parse(utc).UtcDateTime).Should().Be(DateOnly.Parse(date));
}
