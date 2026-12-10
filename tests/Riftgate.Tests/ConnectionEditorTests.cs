using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Tests für den Verbindungsdialog: Prüfung der Eingaben und Passwort ändern/entfernen.
/// </summary>
public class ConnectionEditorTests
{
    [Fact]
    public void Validate_RequiresHostAndValidPort()
    {
        var editor = new ConnectionEditorViewModel();
        Assert.False(editor.Validate());

        editor.Host = "server";
        editor.PortText = "70000";
        Assert.False(editor.Validate());
        Assert.True(editor.HasError);

        editor.PortText = "3390";
        Assert.True(editor.Validate());
        Assert.False(editor.HasError);
    }

    [Fact]
    public void EmptyName_UsesHostAsName()
    {
        var editor = new ConnectionEditorViewModel { Host = " srv01 " };
        var target = new ConnectionNode();

        editor.ApplyTo(target);

        Assert.Equal("srv01", target.Name);
        Assert.Equal("srv01", target.Host);
    }

    [Fact]
    public void SwitchingProtocol_ChangesDefaultPortOnly()
    {
        var editor = new ConnectionEditorViewModel();
        Assert.Equal("3389", editor.PortText);

        editor.IsSsh = true;
        Assert.Equal("22", editor.PortText);

        // Ein eigener Port bleibt beim Umschalten erhalten
        editor.PortText = "2222";
        editor.IsSsh = false;
        Assert.Equal("2222", editor.PortText);
    }

    [Fact]
    public void ExistingPassword_IsKeptWhenNothingEntered()
    {
        var blob = CredentialProtector.Protect("alt");
        var model = new ConnectionNode { Host = "h", EncryptedPassword = blob };
        var editor = new ConnectionEditorViewModel(model);

        Assert.True(editor.ShowStoredPasswordInfo);
        editor.ApplyTo(model);

        Assert.Same(blob, model.EncryptedPassword);
    }

    [Fact]
    public void RemovePassword_RemovesIt()
    {
        var model = new ConnectionNode { Host = "h", EncryptedPassword = CredentialProtector.Protect("alt") };
        var editor = new ConnectionEditorViewModel(model);

        editor.RemovePasswordCommand.Execute(null);
        Assert.True(editor.ShowPasswordInput);
        editor.ApplyTo(model);

        Assert.Null(model.EncryptedPassword);
    }

    [Fact]
    public void RemoveThenEnterNew_StoresOnlyEncryptedNewPassword()
    {
        var model = new ConnectionNode { Host = "h", EncryptedPassword = CredentialProtector.Protect("alt") };
        var editor = new ConnectionEditorViewModel(model);

        editor.RemovePasswordCommand.Execute(null);
        editor.SetNewPassword("neu");
        editor.ApplyTo(model);

        var plain = CredentialProtector.Unprotect(model.EncryptedPassword!);
        Assert.Equal("neu", System.Text.Encoding.UTF8.GetString(plain));
        System.Security.Cryptography.CryptographicOperations.ZeroMemory(plain);
    }

    [Fact]
    public void UnreadablePassword_ShowsInputInsteadOfStoredInfo()
    {
        var model = new ConnectionNode { Host = "h", EncryptedPassword = [1, 2, 3], IsPasswordUnreadable = true };
        var editor = new ConnectionEditorViewModel(model);

        Assert.False(editor.ShowStoredPasswordInfo);
        Assert.True(editor.ShowPasswordInput);
        Assert.True(editor.IsPasswordUnreadable);
    }
}
