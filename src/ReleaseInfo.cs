using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ContasAPagar
{
    /// <summary>Versão publicada no GitHub e as conferências feitas antes de instalá-la. Sem interface nem rede.</summary>
    public class ReleaseInfo
    {
        public const string ExeName = "ContasAPagar.exe";
        private const string ExpectedProduct = "Contas a Pagar";

        public string VersionString;
        public string DownloadUrl;
        public string ReleaseNotes;
        public string HtmlUrl;
        /// <summary>SHA-256 em hexadecimal informado pela API do GitHub, ou null se desconhecido.</summary>
        public string Sha256;
        /// <summary>Tamanho informado pela API do GitHub, ou 0 se desconhecido.</summary>
        public long Size;

        public bool IsZip
        {
            get { return DownloadUrl != null && DownloadUrl.EndsWith(".zip", StringComparison.OrdinalIgnoreCase); }
        }

        [DataContract]
        private class ApiRelease
        {
            [DataMember(Name = "tag_name")] public string TagName = null;
            [DataMember(Name = "body")] public string Body = null;
            [DataMember(Name = "html_url")] public string HtmlUrl = null;
            [DataMember(Name = "assets")] public List<ApiAsset> Assets = null;
        }

        [DataContract]
        private class ApiAsset
        {
            [DataMember(Name = "name")] public string Name = null;
            [DataMember(Name = "browser_download_url")] public string Url = null;
            [DataMember(Name = "digest")] public string Digest = null;
            [DataMember(Name = "size")] public long Size = 0;
        }

        /// <summary>Interpreta a resposta de /releases/latest. Lança exceção se a versão não for reconhecida.</summary>
        public static ReleaseInfo FromApi(Stream json)
        {
            var api = (ApiRelease)new DataContractJsonSerializer(typeof(ApiRelease)).ReadObject(json);
            var release = new ReleaseInfo
            {
                VersionString = VersionFromTag(api.TagName),
                ReleaseNotes = (api.Body ?? "").Replace("\r\n", "\n"),
                HtmlUrl = IsGitHubUrl(api.HtmlUrl) ? api.HtmlUrl : null
            };

            var assets = (api.Assets ?? new List<ApiAsset>())
                .Where(a => a != null && a.Name != null && IsGitHubUrl(a.Url)).ToList();
            ApiAsset asset =
                assets.FirstOrDefault(a => string.Equals(a.Name, ExeName, StringComparison.OrdinalIgnoreCase)) ??
                assets.FirstOrDefault(a => a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
            if (asset != null)
            {
                release.DownloadUrl = asset.Url;
                release.Size = asset.Size;
                Match digest = Regex.Match(asset.Digest ?? "", "^sha256:([0-9a-fA-F]{64})$");
                if (digest.Success) release.Sha256 = digest.Groups[1].Value;
            }
            return release;
        }

        /// <summary>Interpreta o redirecionamento de github.com/.../releases/latest (.../releases/tag/v1.2.3).</summary>
        public static ReleaseInfo FromRedirect(string location, string repo)
        {
            Match m = Regex.Match(location ?? "", @"/releases/tag/([^/?#]+)$");
            if (!m.Success) throw new InvalidDataException("Não foi possível obter a versão mais recente via GitHub.");
            string tag = m.Groups[1].Value;
            return new ReleaseInfo
            {
                VersionString = VersionFromTag(Uri.UnescapeDataString(tag)),
                DownloadUrl = "https://github.com/" + repo + "/releases/download/" + tag + "/" + ExeName,
                ReleaseNotes = "Atualização automática obtida via GitHub Releases.",
                HtmlUrl = IsGitHubUrl(location) ? location : null
            };
        }

        private static string VersionFromTag(string tag)
        {
            string version = (tag ?? "").Trim().TrimStart('v', 'V');
            if (ParseVersion(version) == null)
                throw new InvalidDataException("Versão publicada não reconhecida: \"" + tag + "\".");
            return version;
        }

        private static bool IsGitHubUrl(string url)
        {
            Uri uri;
            return Uri.TryCreate(url, UriKind.Absolute, out uri)
                && uri.Scheme == Uri.UriSchemeHttps
                && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsNewerVersion(string currentVer, string remoteVer)
        {
            Version current = ParseVersion(currentVer), remote = ParseVersion(remoteVer);
            return current != null && remote != null && remote > current;
        }

        /// <summary>Lê "1.2", "v1.2.3" ou "1.2.3.0" sempre com quatro números. Null se não for uma versão.</summary>
        private static Version ParseVersion(string text)
        {
            if (!Regex.IsMatch(text ?? "", @"^[vV]?\d{1,8}(\.\d{1,8}){0,3}$")) return null;
            int[] n = text.TrimStart('v', 'V').Split('.').Select(int.Parse).Concat(new[] { 0, 0, 0 }).Take(4).ToArray();
            return new Version(n[0], n[1], n[2], n[3]);
        }

        /// <summary>Confere tamanho e SHA-256 do arquivo baixado com o que o GitHub informou.</summary>
        public void VerifyDownload(string path)
        {
            if (Size > 0 && new FileInfo(path).Length != Size)
                throw new InvalidDataException("O arquivo baixado está incompleto. Tente novamente.");
            if (Sha256 != null && !string.Equals(ComputeSha256(path), Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("O arquivo baixado não confere com o publicado no GitHub. Tente novamente.");
        }

        /// <summary>Confere se o .exe é este programa e se é mesmo da versão anunciada.</summary>
        public void VerifyExecutable(string path)
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
            Version found = ParseVersion(info.FileVersion);
            if (info.ProductName != ExpectedProduct || found == null || !found.Equals(ParseVersion(VersionString)))
                throw new InvalidDataException("O arquivo baixado não é a versão " + VersionString + " do programa.");
        }

        public static string ComputeSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
            {
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
            }
        }
    }
}
