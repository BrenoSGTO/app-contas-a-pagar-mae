using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace ContasAPagar.Tests
{
    public static class AtualizacaoTests
    {
        private const string Base = "https://github.com/" + AppInfo.GitHubRepo + "/releases/download/v9.8.7/";

        private static ReleaseInfo Parse(string json)
        {
            return ReleaseInfo.FromApi(new MemoryStream(Encoding.UTF8.GetBytes(json)));
        }

        private static string Asset(string name, string url, string digest)
        {
            return "{\"url\":\"https://api.github.com/x\",\"name\":\"" + name + "\",\"size\":5,\"digest\":" + digest + ",\"browser_download_url\":\"" + url + "\"}";
        }

        [Test]
        public static void ComparaVersoes()
        {
            Check.True(ReleaseInfo.IsNewerVersion("1.3.0", "1.3.1"), "correção");
            Check.True(ReleaseInfo.IsNewerVersion("1.9.0", "1.10.0"), "numérica, não alfabética");
            Check.True(ReleaseInfo.IsNewerVersion("1.3.0", "v2"), "tag curta");
            Check.True(!ReleaseInfo.IsNewerVersion("1.3.0", "1.3"), "mesma versão com menos números");
            Check.True(!ReleaseInfo.IsNewerVersion("1.3.0", "1.3.0.0"), "mesma versão com mais números");
            Check.True(!ReleaseInfo.IsNewerVersion("1.3.0", "1.2.9"), "anterior");
            Check.True(!ReleaseInfo.IsNewerVersion("1.3.0", "releases"), "texto não é versão");
            Check.True(!ReleaseInfo.IsNewerVersion("1.3.0", ""), "vazia");
        }

        [Test]
        public static void LeRespostaDaApi()
        {
            string hash = new string('a', 64);
            var r = Parse("{\"html_url\":\"https://github.com/x/y/releases/tag/v9.8.7\",\"author\":{\"html_url\":\"https://github.com/autor\"}," +
                "\"tag_name\":\"v9.8.7\",\"body\":\"Linha 1\\r\\n\\\"aspas\\\" \\u00e7\",\"assets\":[" +
                Asset("Instalador-ContasAPagar.zip", Base + "Instalador-ContasAPagar.zip", "null") + "," +
                Asset("ContasAPagar.exe", Base + "ContasAPagar.exe", "\"sha256:" + hash + "\"") + "]}");
            Check.Equal("9.8.7", r.VersionString);
            Check.Equal(Base + "ContasAPagar.exe", r.DownloadUrl);
            Check.Equal(hash, r.Sha256);
            Check.Equal(5L, r.Size);
            Check.Equal("Linha 1\n\"aspas\" ç", r.ReleaseNotes);
            Check.Equal("https://github.com/x/y/releases/tag/v9.8.7", r.HtmlUrl);
        }

        [Test]
        public static void IgnoraDownloadForaDoGitHub()
        {
            var r = Parse("{\"tag_name\":\"v9.8.7\",\"assets\":[" +
                Asset("ContasAPagar.exe", "https://exemplo.invalid/ContasAPagar.exe", "null") + "," +
                Asset("ContasAPagar.exe", "http://github.com/ContasAPagar.exe", "null") + "]}");
            Check.Equal(null, r.DownloadUrl);
        }

        [Test]
        public static void LeRedirecionamentoSemApi()
        {
            var r = ReleaseInfo.FromRedirect("https://github.com/" + AppInfo.GitHubRepo + "/releases/tag/v9.8.7", AppInfo.GitHubRepo);
            Check.Equal("9.8.7", r.VersionString);
            Check.Equal(Base + "ContasAPagar.exe", r.DownloadUrl);
            // Repositório sem versões redireciona para /releases
            Check.Throws<InvalidDataException>(() => ReleaseInfo.FromRedirect("https://github.com/x/y/releases", "x/y"));
            Check.Throws<InvalidDataException>(() => ReleaseInfo.FromRedirect(null, "x/y"));
        }

        [Test]
        public static void RecusaDownloadIncompletoOuAlterado(string folder)
        {
            string file = Path.Combine(folder, "a.exe");
            File.WriteAllText(file, "abc");
            const string abc = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
            new ReleaseInfo { Size = 3, Sha256 = abc }.VerifyDownload(file);
            new ReleaseInfo().VerifyDownload(file);
            Check.Throws<InvalidDataException>(() => new ReleaseInfo { Size = 4 }.VerifyDownload(file));
            Check.Throws<InvalidDataException>(() => new ReleaseInfo { Size = 3, Sha256 = new string('0', 64) }.VerifyDownload(file));
        }

        [Test]
        public static void RecusaArquivoQueNaoEOProgramaOuAVersaoAnunciada(string folder)
        {
            string self = Assembly.GetExecutingAssembly().Location; // compilado com o mesmo AssemblyInfo
            new ReleaseInfo { VersionString = AppInfo.Version }.VerifyExecutable(self);
            Check.Throws<InvalidDataException>(() => new ReleaseInfo { VersionString = "9.8.7" }.VerifyExecutable(self));

            string html = Path.Combine(folder, "pagina.exe");
            File.WriteAllText(html, "<html>erro</html>");
            Check.Throws<InvalidDataException>(() => new ReleaseInfo { VersionString = AppInfo.Version }.VerifyExecutable(html));
            string other = Path.Combine(Environment.SystemDirectory, "notepad.exe");
            Check.Throws<InvalidDataException>(() => new ReleaseInfo { VersionString = AppInfo.Version }.VerifyExecutable(other));
        }

        private static string[] Files(string folder, string old, string source)
        {
            string target = Path.Combine(folder, "App.exe"), src = Path.Combine(folder, "baixado.exe");
            if (old != null) File.WriteAllText(target, old);
            File.WriteAllText(src, source);
            return new[] { src, target };
        }

        [Test]
        public static void TrocaGuardaAVersaoAnteriorEPermiteVoltar(string folder)
        {
            string[] f = Files(folder, "v1", "v2");
            File.WriteAllText(ExecutableSwap.BackupPath(f[1]), "v0");
            ExecutableSwap.Replace(f[0], f[1]);
            Check.Equal("v2", File.ReadAllText(f[1]));
            Check.Equal("v1", File.ReadAllText(ExecutableSwap.BackupPath(f[1])));
            Check.True(!File.Exists(f[1] + ".new"), "sem sobra");

            Check.True(ExecutableSwap.Rollback(f[1]), "voltou");
            Check.Equal("v1", File.ReadAllText(f[1]));
            Check.True(!ExecutableSwap.Rollback(f[1]), "não há mais para onde voltar");
            Check.Equal("v1", File.ReadAllText(f[1]));

            File.WriteAllText(f[1] + ".old.abc", "sobra da 1.3.0");
            ExecutableSwap.CleanUp(f[1]);
            Check.Equal(2, Directory.GetFiles(folder).Length, "restam o programa e o baixado");
        }

        [Test]
        public static void PrimeiraInstalacaoNaoPrecisaDeVersaoAnterior(string folder)
        {
            string[] f = Files(folder, null, "v1");
            ExecutableSwap.Replace(f[0], f[1]);
            Check.Equal("v1", File.ReadAllText(f[1]));
        }

        [Test]
        public static void FalhaNaTrocaMantemOProgramaAtual(string folder)
        {
            string[] f = Files(folder, "v1", "v2");
            // Origem inacessível: falha antes de tocar no programa
            using (new FileStream(f[0], FileMode.Open, FileAccess.Read, FileShare.None))
                Check.Throws<IOException>(() => ExecutableSwap.Replace(f[0], f[1]));
            Check.Equal("v1", File.ReadAllText(f[1]));

            // Programa atual bloqueado: não dá para renomear
            using (new FileStream(f[1], FileMode.Open, FileAccess.Read, FileShare.Read))
                Check.Throws<IOException>(() => ExecutableSwap.Replace(f[0], f[1]));
            Check.Equal("v1", File.ReadAllText(f[1]));
            Check.True(!File.Exists(f[1] + ".new"), "sem sobra");
        }
    }
}
