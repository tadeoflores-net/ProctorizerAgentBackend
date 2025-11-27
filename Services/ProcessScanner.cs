using System.Diagnostics;
using Timer = System.Threading.Timer;

/// <summary>
/// Escanea procesos en ejecución para detectar herramientas de captura de pantalla.
/// </summary>
public class ProcessScanner : IDisposable
{
    private readonly Timer _timer;

    /// <summary>
    /// Evento que se dispara cuando se detecta un proceso de captura.
    /// </summary>
    public event Action<string>? OnSnippingToolDetected;

    // Lista de procesos objetivo
    private readonly HashSet<string> _targets = new()
    {
        "SnippingTool.exe",
        "obs64.exe",
        "obs32.exe",
        "ShareX.exe",
        "ScreenToGif.exe",
        "FlashBack Pro.exe",
        "CamtasiaStudio.exe",
        "Bandicam.exe",
        "Debut.exe",
        "Dxtory.exe",
        "Action.exe",
        "Fraps.exe"
    };

    public ProcessScanner()
    {
        _timer = new Timer(ScanProcesses, null, Timeout.Infinite, 500);
    }

    public void Start()
    {
        _timer.Change(0, 500);
    }

    public void Stop()
    {
        _timer.Change(Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>
    /// Revisa los procesos activos y detecta si alguno coincide con la lista objetivo.
    /// </summary>
    private void ScanProcesses(object? state)
    {
        try
        {
            foreach (var p in Process.GetProcesses())
            {
                string fullName = p.ProcessName + ".exe";

                if (_targets.Contains(fullName))
                {
                    string msg = $"DetectedCaptureTool: {fullName} at {DateTime.Now:HH:mm:ss}";
                    OnSnippingToolDetected?.Invoke(msg);
                }
            }
        }
        catch
        {
            // Evita errores cuando un proceso no puede ser accedido
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
    }
}
