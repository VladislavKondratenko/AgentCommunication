using System.Globalization;
using AgentCommunication.Desktop.Features.Projects.Groups;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Projects.Groups;

public sealed class MemberCountTextTests
{
    [Theory(DisplayName = "Кількість учасників узгоджено за правилами мови")]
    [InlineData("uk", 1, "1 учасник")]
    [InlineData("uk", 2, "2 учасники")]
    [InlineData("uk", 5, "5 учасників")]
    [InlineData("uk", 11, "11 учасників")]
    [InlineData("uk", 14, "14 учасників")]
    [InlineData("uk", 21, "21 учасник")]
    [InlineData("uk", 112, "112 учасників")]
    [InlineData("uk", 0, "0 учасників")]
    [InlineData("en", 1, "1 member")]
    [InlineData("en", 2, "2 members")]
    [InlineData("en", 21, "21 members")]
    public void Format_AgreesNoun(string language, int memberCount, string expected)
    {
        CultureInfo.CurrentUICulture = new(language);

        string text = MemberCountText.Format(memberCount);

        Assert.Equal(expected, text);
    }
}
