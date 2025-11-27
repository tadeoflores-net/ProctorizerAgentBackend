using System.Net;
using System.Text;

/// <summary>
/// Punto de entrada principal de la aplicación nativa.
/// Administra el hook de teclado global, el escáner de procesos
/// y un servidor HTTP
/// </summary>
class Program
{
    private static string _lastEvent = "None";
    private static bool _running = true;

    private static HttpListener? _listener;
    private static readonly UninstallerService _uninstaller = new UninstallerService();

    static void Main()
    {
        Console.WriteLine("Inicializando KeyboardHook, ProcessScanner y ScreenSecurityManager...");

        using var keyboardHook = InitializeKeyboardHook();
        using var processScanner = InitializeProcessScanner();
        using var screenSecurity = new ScreenSecurityManager();

        try
        {
            keyboardHook.Start();
            processScanner.Start();
            screenSecurity.Start();

            Console.WriteLine("Servicios iniciados correctamente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al iniciar servicios: {ex.Message}");
        }

        // Servidor HTTP en un hilo separado
        Task.Run(StartHttpServer);

        // Mantener viva la aplicación
        Application.ApplicationExit += (_, _) => Shutdown(keyboardHook, processScanner, screenSecurity);
        Application.Run();
    }

    // ------------------------ Inicialización ------------------------

    private static KeyboardHook InitializeKeyboardHook()
    {
        var hook = new KeyboardHook();

        hook.OnPrintScreenDetected += LogEvent;
        hook.OnWinShiftSDetected += LogEvent;

        return hook;
    }

    private static ProcessScanner InitializeProcessScanner()
    {
        var scanner = new ProcessScanner();

        scanner.OnSnippingToolDetected += LogEvent;

        return scanner;
    }

    // ------------------------ Logging ------------------------

    private static void LogEvent(string msg)
    {
        try
        {
            _lastEvent = msg;
            Console.WriteLine($"[EVENT] {msg}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error registrando evento: {ex.Message}");
        }
    }

    // ------------------------ Shutdown ------------------------

    private static void Shutdown(KeyboardHook hook, ProcessScanner scanner, ScreenSecurityManager security)
    {
        _running = false;

        try { _listener?.Stop(); } catch { }
        try { _listener?.Close(); } catch { }

        hook.Dispose();
        scanner.Dispose();
        security.Dispose();
    }

    // ------------------------ HTTP Server ------------------------

    private static void StartHttpServer()
    {
        _listener = new HttpListener();

        try
        {
            _listener.Prefixes.Add("http://localhost:5050/");
            _listener.Start();
            Console.WriteLine("HTTP Server escuchando en http://localhost:5050/");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"No se pudo iniciar el servidor HTTP: {ex.Message}");
            return;
        }

        while (_running)
        {
            try
            {
                var ctxTask = _listener.GetContextAsync();
                ctxTask.Wait();

                var context = ctxTask.Result;

                ThreadPool.QueueUserWorkItem(_ => HandleRequest(context));
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch
            {
                Thread.Sleep(100);
            }
        }
    }

    private static void HandleRequest(HttpListenerContext context)
    {
        try
        {
            var request = context.Request;
            var response = context.Response;

            string body;

            switch (request.Url?.AbsolutePath)
            {
                case "/health":
                    body = "OK";
                    break;

                case "/event":
                    string evt = _lastEvent;
                    _lastEvent = "None";

                    body = $"{{\"event\":\"{evt}\"}}";
                    break;

                case "/uninstall":
                    bool ok = _uninstaller.StartUninstallRoutine();

                    // Señalar shutdown
                    _running = false;

                    // Cerrar listener después de responder
                    Task.Run(() =>
                    {
                        Thread.Sleep(200);
                        try { _listener?.Stop(); } catch { }
                        try { _listener?.Close(); } catch { }
                    });

                    body = ok ? "Uninstall started" : "Uninstall failed";
                    break;

                default:
                    response.StatusCode = 404;
                    body = "Not Found";
                    break;
            }

            byte[] buffer = Encoding.UTF8.GetBytes(body);
            response.ContentLength64 = buffer.Length;

            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.OutputStream.Close();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error procesando request: {ex.Message}");
        }
    }
}
