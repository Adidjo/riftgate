using Velopack;

namespace Riftgate;

/// <summary>
/// Einstiegspunkt der App. Eine eigene Main-Methode statt der automatisch erzeugten aus App.xaml,
/// weil hier der Velopack-Bootstrap (Installation/Updates) als Erstes laufen muss.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Velopack zuerst: Bei Installation, Update oder Deinstallation ruft der Installer die App mit
        // speziellen Argumenten auf; dann erledigt Velopack seine Arbeit und beendet den Prozess hier.
        // Beim normalen Start kehrt Run() sofort zurück.
        VelopackApp.Build().Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
