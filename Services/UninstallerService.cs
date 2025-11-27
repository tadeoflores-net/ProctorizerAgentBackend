using System;
using System.Diagnostics;
using System.IO;

public class UninstallerService
{
    public bool StartUninstallRoutine()
    {
        try
        {
            string exePath = Process.GetCurrentProcess().MainModule!.FileName!;
            string batPath = Path.Combine(Path.GetTempPath(), "delete_agent.bat");

            // Creamos un bat que espere a que el exe muera y luego lo borre
            File.WriteAllText(batPath, $@"
                @echo off
                :loop
                tasklist | find ""{Path.GetFileName(exePath)}"" >nul
                if not errorlevel 1 (
                    timeout /t 1 >nul
                    goto loop
                )
                del /F /Q ""{exePath}""
                del /F /Q ""{batPath}""
                ");

            // Ejecutar el BAT sin ventana
            Process.Start(new ProcessStartInfo
            {
                FileName = batPath,
                CreateNoWindow = true,
                UseShellExecute = false
            });

            Console.WriteLine("[UNINSTALL] Rutina creada, cerrando aplicación...");

            // Cierra la app para liberar el exe
            Environment.Exit(0);

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine("[UNINSTALL] Error: " + ex.Message);
            return false;
        }
    }
}

