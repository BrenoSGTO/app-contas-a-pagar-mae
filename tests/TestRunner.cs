using System;
using System.IO;
using System.Reflection;

namespace ContasAPagar.Tests
{
    [AttributeUsage(AttributeTargets.Method)]
    public class TestAttribute : Attribute { }

    /// <summary>
    /// Executor mínimo: o projeto só usa o compilador que já vem no Windows, sem pacotes externos.
    /// Cada teste recebe uma pasta temporária própria; os dados reais do usuário nunca são usados.
    /// </summary>
    public static class TestRunner
    {
        [STAThread]
        public static int Main()
        {
            string root = Path.Combine(Path.GetTempPath(), "ContasAPagarTestes-" + Guid.NewGuid().ToString("N"));
            int passed = 0, failed = 0;
            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (!method.IsDefined(typeof(TestAttribute), false)) continue;
                    string folder = Path.Combine(root, method.Name);
                    Directory.CreateDirectory(folder);
                    StorageService.DataFolderOverride = folder;
                    StorageService.Notify = (text, title, icon) => { throw new Exception("Aviso inesperado: " + text); };
                    try
                    {
                        method.Invoke(null, method.GetParameters().Length == 0 ? null : new object[] { folder });
                        passed++;
                    }
                    catch (TargetInvocationException ex)
                    {
                        failed++;
                        Console.WriteLine("FALHOU " + type.Name + "." + method.Name + ": " + ex.InnerException);
                    }
                }
            }
            try { Directory.Delete(root, true); } catch (IOException) { }
            Console.WriteLine("{0} teste(s) passaram, {1} falharam.", passed, failed);
            return failed == 0 && passed > 0 ? 0 : 1;
        }
    }

    public static class Check
    {
        public static void Equal<T>(T expected, T actual, string what = "")
        {
            if (!object.Equals(expected, actual))
                throw new Exception(string.Format("{0} esperado <{1}>, obtido <{2}>", what, expected, actual));
        }

        public static void True(bool condition, string what)
        {
            if (!condition) throw new Exception("Condição falsa: " + what);
        }

        public static T Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T ex) { return ex; }
            throw new Exception("Esperava " + typeof(T).Name);
        }
    }
}
