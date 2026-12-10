namespace Riftgate;

/// <summary>
/// Einstiegspunkt der App. Eine eigene Main-Methode statt der automatisch erzeugten aus App.xaml,
/// weil hier in Phase 7 der Velopack-Bootstrap (Installation/Updates) als Erstes laufen muss.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Phase 7: VelopackApp.Build().Run(); kommt hierher, vor allem anderen.

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
