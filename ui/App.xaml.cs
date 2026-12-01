using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Input;

namespace BaddiePlayer;

/// <summary>Gère le démarrage de l’application et de son backend local.</summary>
public partial class App : Application
{
    private Process? _backend;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        StartBackendIfNeeded();

        try
        {
            var cursorUri = new Uri("pack://application:,,,/Assets/mouse.cur", UriKind.Absolute);
            using var cursorStream = Application.GetResourceStream(cursorUri)?.Stream
                ?? throw new FileNotFoundException("Cursor resource not found.", cursorUri.ToString());
            Mouse.OverrideCursor = new Cursor(cursorStream);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Curseur non chargé : " + ex.Message);
        }
    }

    /// <summary>Vérifie si un service accepte les connexions sur le port local indiqué.</summary>
    private static bool PortOpen(int port)
    {
        try { using var c = new TcpClient("127.0.0.1", port); return true; }
        catch { return false; }
    }

    /// <summary>Démarre le premier backend JAR adjacent à l’application si nécessaire.</summary>
    private void StartBackendIfNeeded()
    {
        if (PortOpen(8080)) return;

        string exeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
        string dir = Path.Combine(exeDir, "backend");
        string? jar = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.jar").FirstOrDefault() : null;
        if (jar == null)
        {
            MessageBox.Show("Backend introuvable.\nJe cherche un fichier .jar dans :\n" + dir);
            return;
        }

        try
        {
            _backend = Process.Start(new ProcessStartInfo("java", $"-jar \"{jar}\"")
            {
                WorkingDirectory = dir,
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Impossible de lancer Java (commande « java ») :\n" + ex.Message);
            return;
        }

        Exit += (_, _) =>
        {
            try { if (_backend is { HasExited: false }) _backend.Kill(true); } catch { }
        };

        for (int i = 0; i < 60; i++)
        {
            if (PortOpen(8080)) return;
            if (_backend is { HasExited: true })
            {
                MessageBox.Show($"Le backend s'est arrêté au démarrage (code {_backend.ExitCode}).\nLance-le à la main avec « java -jar app.jar » pour voir l'erreur.");
                return;
            }
            Thread.Sleep(500);
        }
        MessageBox.Show("Le backend ne répond pas après 30 secondes.");
    }
}