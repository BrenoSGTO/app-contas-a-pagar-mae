using System;
using System.IO;
using System.Threading;

namespace ContasAPagar
{
    /// <summary>Insiste em operações de arquivo que falham enquanto antivírus ou backup usam o arquivo.</summary>
    internal static class FileRetry
    {
        private const int Attempts = 5;
        private const int DelayMs = 120;

        public static void Run(Action action)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    action();
                    return;
                }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException) || attempt >= Attempts) throw;
                    Thread.Sleep(DelayMs);
                }
            }
        }
    }
}
