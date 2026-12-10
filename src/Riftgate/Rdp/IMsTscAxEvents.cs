using System.Runtime.InteropServices;

namespace Riftgate.Rdp;

/// <summary>
/// Ereignis-Schnittstelle des RDP-ActiveX-Controls (dispinterface IMsTscAxEvents aus mstscax.dll),
/// von Hand nachgebaut statt per COMReference/AxImp.
/// </summary>
/// <remarks>
/// Es sind nur die Ereignisse aufgeführt, die Riftgate braucht. Ruft das Control ein anderes
/// Ereignis auf, antwortet .NET mit "Member nicht gefunden"; das Control ignoriert das.
/// Die DispIds stammen aus der Microsoft-Dokumentation zu IMsTscAxEvents.
/// </remarks>
[ComImport]
[Guid("336D5562-EFA8-482E-8CB3-C5C0FC7A7DB6")]
[InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
public interface IMsTscAxEvents
{
    [DispId(1)]
    void OnConnecting();

    [DispId(2)]
    void OnConnected();

    [DispId(3)]
    void OnLoginComplete();

    [DispId(4)]
    void OnDisconnected(int discReason);

    [DispId(10)]
    void OnFatalError(int errorCode);

    [DispId(11)]
    void OnWarning(int warningCode);

    [DispId(23)]
    void OnLogonError(int lError);
}
