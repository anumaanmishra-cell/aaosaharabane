using SevaSetu.Application.Common;
using Xunit;

namespace SevaSetu.Application.Tests;

public class PasswordRuleTests
{
    [Theory]
    [InlineData("short1A")]
    [InlineData("alllowercase1")]
    [InlineData("ALLUPPERCASE1")]
    [InlineData("NoDigitsHere")]
    [InlineData("123456")]
    public void Weak_passwords_are_refused(string password) => Assert.False(PasswordRule.IsStrong(password));

    [Fact]
    public void Strong_password_is_accepted() => Assert.True(PasswordRule.IsStrong("Family@12345"));
}
