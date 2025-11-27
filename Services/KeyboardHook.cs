using System.Diagnostics;
using System.Runtime.InteropServices;

/// <summary>
/// Captura teclas globales del sistema mediante un Low-Level Keyboard Hook.
/// Detecta específicamente PrintScreen y Win + Shift + S.
/// </summary>
public class KeyboardHook : IDisposable
{
    private IntPtr _hookId = IntPtr.Zero;
    private LowLevelKeyboardProc? _proc;

    // Constantes Win32
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;

    // Virtual keys
    private const int VK_SNAPSHOT = 0x2C; // PrintScreen
    private const int VK_SHIFT = 0x10;
    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;
    private const int VK_S = 0x53;

    /// <summary>
    /// Evento disparado cuando se detecta PrintScreen (con o sin ALT).
    /// </summary>
    public event Action<string>? OnPrintScreenDetected;

    /// <summary>
    /// Evento disparado cuando se detecta Win + Shift + S.
    /// </summary>
    public event Action<string>? OnWinShiftSDetected;

    /// <summary>
    /// Inicia el hook global del teclado.
    /// </summary>
    public void Start()
    {
        _proc = HookCallback;
        _hookId = SetHook(_proc);
    }

    /// <summary>
    /// Libera el hook global.
    /// </summary>
    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
            UnhookWindowsHookEx(_hookId);
    }

    /// <summary>
    /// Registra el hook low-level.
    /// </summary>
    private IntPtr SetHook(LowLevelKeyboardProc proc)
    {
        using var currentProcess = Process.GetCurrentProcess();
        using var currentModule = currentProcess.MainModule;

        return SetWindowsHookEx(
            WH_KEYBOARD_LL,
            proc,
            GetModuleHandle(currentModule?.ModuleName),
            0
        );
    }

    /// <summary>
    /// Callback de teclado que recibe todos los eventos de teclas del sistema.
    /// </summary>
    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
        {
            int vkCode = Marshal.ReadInt32(lParam);

            DetectPrintScreen(vkCode);
            DetectWinShiftS(vkCode);
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    /// <summary>
    /// Detecta PrintScreen y ALT + PrintScreen.
    /// </summary>
    private void DetectPrintScreen(int vkCode)
    {
        if (vkCode != VK_SNAPSHOT)
            return;

        bool altDown = (GetKeyState(0x12) & 0x8000) != 0; // ALT

        string message = altDown
            ? "ALT + PrintScreen detected"
            : "PrintScreen detected";

        OnPrintScreenDetected?.Invoke(message);
    }

    /// <summary>
    /// Detecta Win + Shift + S (snipping overlay).
    /// </summary>
    private void DetectWinShiftS(int vkCode)
    {
        bool shiftDown = (GetKeyState(VK_SHIFT) & 0x8000) != 0;
        bool winDown =
            (GetKeyState(VK_LWIN) & 0x8000) != 0 ||
            (GetKeyState(VK_RWIN) & 0x8000) != 0;

        if (shiftDown && winDown && vkCode == VK_S)
        {
            OnWinShiftSDetected?.Invoke("Win + Shift + S detected");
        }
    }

    // --- Native Win32 API bindings ---

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        LowLevelKeyboardProc lpfn,
        IntPtr hMod,
        uint dwThreadId
    );

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hHook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hHook,
        int nCode,
        IntPtr wParam,
        IntPtr lParam
    );

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int key);
}
