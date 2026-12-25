using System;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace FrontierParser.Core
{
    public sealed class ReleaseInfo
    {
        public ReleaseInfo(string tag, Version version, bool isBeta)
        {
            Tag = tag;
            Version = version;
            IsBeta = isBeta;
        }

        public string Tag { get; }
        public Version Version { get; }
        public bool IsBeta { get; }
    }

    /// <summary>Consulta as releases públicas do GitHub. Não baixa nem instala nada.</summary>
    public static class UpdateChecker
    {
        private static readonly Regex TagPattern = new Regex(@"^v?(\d+(?:\.\d+){1,3})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static async Task<ReleaseInfo?> GetLatestAsync(string repository, bool ignoreBeta, TimeSpan timeout)
        {
            using (var client = new HttpClient { Timeout = timeout })
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("FrontierParser");
                string json = await client.GetStringAsync("https://api.github.com/repos/" + repository + "/releases").ConfigureAwait(false);
                return SelectLatest(json, ignoreBeta);
            }
        }

        public static ReleaseInfo? SelectLatest(string json, bool ignoreBeta) =>
            JArray.Parse(json)
                .Where(release => release.Value<bool?>("draft") != true)
                .Select(release => Parse(release.Value<string>("tag_name"), release.Value<bool?>("prerelease") == true))
                .Where(release => release != null && !(ignoreBeta && release.IsBeta))
                .OrderByDescending(release => release!.Version)
                .ThenBy(release => release!.IsBeta)
                .FirstOrDefault();

        /// <summary>Compara como versão, não como texto: 1.10 é mais nova que 1.9.</summary>
        public static bool IsNewer(ReleaseInfo release, Version installed) => release.Version > Normalize(installed);

        private static ReleaseInfo? Parse(string? tag, bool isBeta)
        {
            Match match = TagPattern.Match(tag ?? "");
            return match.Success ? new ReleaseInfo(tag!, Normalize(Version.Parse(match.Groups[1].Value)), isBeta) : null;
        }

        // Version trata "1.0" e "1.0.0" como diferentes; aqui são a mesma versão.
        private static Version Normalize(Version version) =>
            new Version(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));
    }
}
