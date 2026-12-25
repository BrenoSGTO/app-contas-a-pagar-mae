using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace ContasAPagar
{
    /// <summary>
    /// Impede duas janelas do programa ao mesmo tempo: cada uma teria a sua cópia das contas
    /// na memória e a última a salvar apagaria as alterações da outra.
    /// </summary>
    internal static class SingleInstance
    {
        private static Mutex mutex;

        public static bool TryAcquire(int timeoutMs)
        {
            if (mutex != null) return true;
            var candidate = new Mutex(false, @"Local\ContasAPagarMae.Aplicativo");
            bool acquired;
            try
            {
                acquired = candidate.WaitOne(timeoutMs);
            }
            catch (AbandonedMutexException)
            {
                acquired = true; // o outro processo foi encerrado sem liberar
            }

            if (acquired) mutex = candidate;
            else candidate.Dispose();
            return acquired;
        }

        /// <summary>Libera para outro processo. Chamar na mesma thread que obteve.</summary>
        public static void Release()
        {
            if (mutex == null) return;
            mutex.ReleaseMutex();
            mutex.Dispose();
            mutex = null;
        }

        /// <summary>Traz para a frente a janela que já está aberta. Retorna false se não encontrar.</summary>
        public static bool ActivateOther()
        {
            using (Process current = Process.GetCurrentProcess())
            {
                foreach (Process p in Process.GetProcessesByName(current.ProcessName))
                {
                    using (p)
                    {
                        if (p.Id == current.Id || p.SessionId != current.SessionId) continue;
                        IntPtr window = p.MainWindowHandle;
                        if (window == IntPtr.Zero) continue;
                        if (IsIconic(window)) ShowWindow(window, 9 /* SW_RESTORE */);
                        SetForegroundWindow(window);
                        return true;
                    }
                }
            }
            return false;
        }

        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}
