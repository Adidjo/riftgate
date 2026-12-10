using System.Security.Cryptography;
using System.Text;
using Riftgate.Services;

namespace Riftgate.Tests;

/// <summary>
/// Tests für die Passwortverschlüsselung mit DPAPI.
/// </summary>
public class CredentialProtectorTests
{
    [Fact]
    public void ProtectThenUnprotect_ReturnsOriginalPassword()
    {
        const string password = "Sehr-geheim! äöü 123";

        var encrypted = CredentialProtector.Protect(password);
        var plain = CredentialProtector.Unprotect(encrypted);
        try
        {
            Assert.Equal(password, Encoding.UTF8.GetString(plain));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    [Fact]
    public void Protect_ResultDoesNotContainPlainText()
    {
        const string password = "KlartextSollNichtVorkommen";

        var encrypted = CredentialProtector.Protect(password);

        var asText = Encoding.UTF8.GetString(encrypted);
        Assert.DoesNotContain(password, asText);
        Assert.DoesNotContain(password, Convert.ToBase64String(encrypted));
    }

    [Fact]
    public void CanUnprotect_TrueForOwnBlob()
    {
        Assert.True(CredentialProtector.CanUnprotect(CredentialProtector.Protect("abc")));
    }

    [Fact]
    public void CanUnprotect_FalseForForeignOrBrokenBlob()
    {
        // Simuliert ein Passwort von einem anderen PC: DPAPI kann es nicht entschlüsseln
        var foreign = RandomNumberGenerator.GetBytes(200);

        Assert.False(CredentialProtector.CanUnprotect(foreign));
    }
}
