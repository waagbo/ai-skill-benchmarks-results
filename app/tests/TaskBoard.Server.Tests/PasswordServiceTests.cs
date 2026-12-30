using TaskBoard.Server.Services;

namespace TaskBoard.Server.Tests;

[Trait("Type", "Unit")]
public sealed class PasswordServiceTests
{
    private readonly PasswordService passwords = new();

    [Fact]
    public void Verify_AcceptsTheCorrectPassword()
    {
        var hash = passwords.Hash("Passw0rd!");

        Assert.True(passwords.Verify("Passw0rd!", hash));
    }

    [Fact]
    public void Verify_RejectsAWrongPassword()
    {
        var hash = passwords.Hash("Passw0rd!");

        Assert.False(passwords.Verify("wrong", hash));
    }

    [Fact]
    public void Hash_UsesANewSaltForEachPassword()
    {
        var first = passwords.Hash("same-password");
        var second = passwords.Hash("same-password");

        Assert.NotEqual(first, second);
        Assert.True(passwords.Verify("same-password", first));
        Assert.True(passwords.Verify("same-password", second));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("pbkdf2-sha256$210000$bad$hash")]
    public void Verify_ReturnsFalseForMalformedHashes(string hash)
    {
        Assert.False(passwords.Verify("password", hash));
    }
}
