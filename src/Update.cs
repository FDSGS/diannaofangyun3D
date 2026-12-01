using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;

namespace CalmSight
{
    internal class UpdateInfo
    {
        public string Version;
        public string PageUrl;
        public string AssetUrl;
        public bool Newer;
    }

    /// <summary>从 GitHub Releases 读取最新版本，不联网时静默失败。</summary>
    internal static class Updater
    {
        public const string Version = "1.0.0";
        public const string RepoUrl = "https://github.com/FDSGS/diannaofangyun3D";

        private const string LatestApi = "https://api.github.com/repos/FDSGS/diannaofangyun3D/releases/latest";

        public static void Check(Action<UpdateInfo> done)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateInfo info = null;
                try { info = Fetch(); }
                catch { info = null; }
                if (done != null) done(info);
            });
        }

        private static UpdateInfo Fetch()
        {
            var req = (HttpWebRequest)WebRequest.Create(LatestApi);
            req.UserAgent = "CalmSight/" + Version;
            req.Timeout = 8000;
            req.ReadWriteTimeout = 8000;

            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream()))
            {
                string json = sr.ReadToEnd();
                string tag = Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                if (tag == null) return null;

                string version = tag.TrimStart('v', 'V').Trim();
                var info = new UpdateInfo
                {
                    Version = version,
                    PageUrl = Match(json, "\"html_url\"\\s*:\\s*\"([^\"]+)\""),
                    AssetUrl = Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.exe)\"")
                };
                info.Newer = Compare(version, Version) > 0;
                return info;
            }
        }

        private static string Match(string text, string pattern)
        {
            Match m = Regex.Match(text, pattern);
            return m.Success ? m.Groups[1].Value : null;
        }

        /// <summary>返回 a 比 b 大的段数，用于判断是否有更新。</summary>
        private static int Compare(string a, string b)
        {
            string[] pa = a.Split('.');
            string[] pb = b.Split('.');
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int va = i < pa.Length ? ParseInt(pa[i]) : 0;
                int vb = i < pb.Length ? ParseInt(pb[i]) : 0;
                if (va != vb) return va > vb ? 1 : -1;
            }
            return 0;
        }

        private static int ParseInt(string s)
        {
            int v;
            return int.TryParse(s, out v) ? v : 0;
        }
    }
}
