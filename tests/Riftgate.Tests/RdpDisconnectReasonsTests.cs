using System.Globalization;
using Riftgate.Rdp;

namespace Riftgate.Tests;

/// <summary>
/// Tests für die Übersetzung der RDP-Trenn-Codes in verständliche Meldungen.
/// </summary>
public class RdpDisconnectReasonsTests
{
    private static readonly CultureInfo German = new("de-CH");
    private static readonly CultureInfo English = new("en-US");

    [Fact]
    public void LocalDisconnect_IsNoError()
    {
        var info = RdpDisconnectReasons.Describe(RdpDisconnectReasons.LocalDisconnect, 0, null, German);

        Assert.False(info.IsError);
        Assert.Equal("Die Verbindung wurde getrennt.", info.Message);
    }

    [Fact]
    public void WrongPassword_IsErrorWithCode_InGermanAndEnglish()
    {
        var de = RdpDisconnectReasons.Describe(2055, 0, null, German);
        var en = RdpDisconnectReasons.Describe(2055, 0, null, English);

        Assert.True(de.IsError);
        Assert.Contains("Passwort", de.Message);
        Assert.Contains("Code 2055", de.Message);
        Assert.Contains("password", en.Message);
        Assert.Contains("Code 2055", en.Message);
    }

    [Fact]
    public void ServerDisconnect_UsesExtendedReasonWhenKnown()
    {
        var info = RdpDisconnectReasons.Describe(RdpDisconnectReasons.RemoteByServer, 3, null, German);

        Assert.Contains("Inaktivität", info.Message);
        Assert.False(info.IsError);
    }

    [Fact]
    public void UnknownCode_UsesWindowsTextAndShowsCode()
    {
        var info = RdpDisconnectReasons.Describe(99999, 7777, "Text von Windows", German);

        Assert.True(info.IsError);
        Assert.Equal("Text von Windows (Code 99999/7777)", info.Message);
    }

    [Fact]
    public void UnknownCode_WithoutWindowsText_HasGeneralMessage()
    {
        var info = RdpDisconnectReasons.Describe(99999, 0, null, English);

        Assert.True(info.IsError);
        Assert.Equal("The connection was closed unexpectedly. (Code 99999)", info.Message);
    }
}
