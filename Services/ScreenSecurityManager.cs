using System.Diagnostics;
using System.Runtime.InteropServices;

public class ScreenSecurityManager : IDisposable
{
    private IntPtr _keyboardHook = IntPtr.Zero;
    private readonly LowLevelKeyboardProc _keyboardCallback;
    private readonly System.Threading.Timer _processMonitor;

    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    /// <summary>
    /// Lista de procesos que deben ser terminados si se ejecutan.
    /// </summary>
    private readonly HashSet<string> _blockedApps = new()
    {
        "SnippingTool.exe",
        "SnipAndSketch.exe",
        "obs64.exe",
        "obs32.exe",
        "ShareX.exe",
        "ScreenToGif.exe",
        "GameBar.exe"
    };

    /// <summary>
    /// Teclas que deben bloquearse directamente.
    /// </summary>
    private readonly Keys[] _blockedKeys =
    {
        Keys.PrintScreen
    };

    public ScreenSecurityManager()
    {
        _keyboardCallback = HandleKeyboardEvent;

        // Escaneo de procesos cada 700ms
        _processMonitor = new System.Threading.Timer(KillForbiddenApps, null, Timeout.Infinite, 700);
    }

    /// <summary>
    /// Inicia el hook global de teclado y el escaneo de procesos.
    /// </summary>
    public void Start()
    {
        _keyboardHook = InstallKeyboardHook(_keyboardCallback);
        _processMonitor.Change(0, 700);
        Console.WriteLine("[SECURITY] ScreenSecurityManager iniciado.");
    }

    /// <summary>
    /// Detiene el hook y el monitor de procesos.
    /// </summary>
    public void Stop()
    {
        if (_keyboardHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_keyboardHook);
        }

        _processMonitor.Change(Timeout.Infinite, Timeout.Infinite);
        Console.WriteLine("[SECURITY] ScreenSecurityManager detenido.");
    }

    /// <summary>
    /// Maneja eventos del teclado y bloquea combinaciones prohibidas.
    /// </summary>
    private IntPtr HandleKeyboardEvent(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0)
            return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);

        int message = (int)wParam;

        if (message == WM_KEYDOWN || message == WM_SYSKEYDOWN)
        {
            Keys key = (Keys)Marshal.ReadInt32(lParam);

            // Bloqueo de teclas específicas
            if (_blockedKeys.Contains(key))
            {
                Console.WriteLine("[BLOCKED] PrintScreen");
                return (IntPtr)1;
            }

            if (IsWinShiftS(key))
            {
                Console.WriteLine("[BLOCKED] Win + Shift + S");
                return (IntPtr)1;
            }

            if (IsWinG(key))
            {
                Console.WriteLine("[BLOCKED] Win + G");
                return (IntPtr)1;
            }
        }

        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private bool IsWinShiftS(Keys key)
    {
        return key == Keys.S &&
               Control.ModifierKeys.HasFlag(Keys.Shift) &&
               (Control.ModifierKeys.HasFlag(Keys.LWin) || Control.ModifierKeys.HasFlag(Keys.RWin));
    }

    private bool IsWinG(Keys key)
    {
        return key == Keys.G &&
               (Control.ModifierKeys.HasFlag(Keys.LWin) || Control.ModifierKeys.HasFlag(Keys.RWin));
    }

    /// <summary>
    /// Cierra procesos prohibidos de forma periódica.
    /// </summary>
    private void KillForbiddenApps(object? state)
    {
        foreach (var process in Process.GetProcesses())
        {
            string name = process.ProcessName + ".exe";

            if (_blockedApps.Contains(name))
            {
                try
                {
                    Console.WriteLine($"[BLOCKED] Closing {name}");
                    process.Kill();
                }
                catch
                {
                    // Ignorar errores de acceso denegado
                }
            }
        }
    }

    public void Dispose()
    {
        Stop();
        _processMonitor.Dispose();
    }

    // ---------------- Win32 API ----------------

    private IntPtr InstallKeyboardHook(LowLevelKeyboardProc callback)
    {
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;

        return SetWindowsHookEx(
            WH_KEYBOARD_LL,
            callback,
            GetModuleHandle(curModule?.ModuleName),
            0
        );
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        LowLevelKeyboardProc lpfn,
        IntPtr hMod,
        uint dwThreadId
    );

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk,
        int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
