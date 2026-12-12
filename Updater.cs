// PilMonitor — güncelleme: GitHub'daki surum.txt'yi okur; daha yeni sürüm varsa kaynak kodu indirip bu bilgisayarda derler.
// Git klonunda (klasörde .git varsa) zip yerine "git pull --ff-only" kullanılır. Derleme başarısız olursa eski sürüm kalır.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Threading;
using System.Windows.Forms;

namespace PilMonitor
{
    public static class Updater
    {
        // The repository updates come from. A fork changes this line.
        public const string Repo = "alisencerefeturk/pil-monitor";
        public const string Branch = "main";

        public static string AppDir { get { return Path.GetDirectoryName(Application.ExecutablePath); } }
        static string WorkDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PilMonitor", "guncelleme"); } }

        public static string Current { get { return BuildInfo.Version; } }
        public static string Latest;     // last version seen on GitHub, null until the first check succeeds
        public static bool Available { get { return Latest != null && Compare(Latest, Current) > 0; } }

        static int Compare(string a, string b)
        {
            Version va, vb;
            if (!Version.TryParse(a, out va)) return -1;
            if (!Version.TryParse(b, out vb)) return 1;
            return va.CompareTo(vb);
        }

        static WebClient Client()
        {
            // .NET 4 defaults to TLS 1.0, which GitHub refuses.
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var wc = new WebClient();
            wc.Headers[HttpRequestHeader.UserAgent] = "PilMonitor";
            return wc;
        }

        // Returns the version on GitHub (and stores it in Latest). Throws on network errors.
        public static string Check()
        {
            using (var wc = Client())
            {
                wc.Headers[HttpRequestHeader.CacheControl] = "no-cache";
                string s = wc.DownloadString("https://raw.githubusercontent.com/" + Repo + "/" + Branch + "/surum.txt").Trim();
                Version v;
                if (!Version.TryParse(s, out v)) throw new Exception("surum.txt okunamadı: " + s);
                Latest = s;
                return s;
            }
        }

        public static bool IsGitClone { get { return Directory.Exists(Path.Combine(AppDir, ".git")); } }

        // Fetches, builds and starts the new version, which replaces this one. Runs on a worker thread.
        // progress gets short Turkish status lines. Returns only on error (the caller then shows the message).
        public static void Install(Action<string> progress, bool closeOthers = false)
        {
            string work = WorkDir;
            if (Directory.Exists(work)) Directory.Delete(work, true);
            Directory.CreateDirectory(work);
            string stage;   // folder whose files are copied over AppDir once the new exe runs

            if (IsGitClone)
            {
                progress("Değişiklikler çekiliyor…");
                Run("git", "-C \"" + AppDir + "\" pull --ff-only", 120000);
                stage = Path.Combine(work, "yeni");
                Directory.CreateDirectory(stage);
                progress("Derleniyor…");
                Run("powershell", "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(AppDir, "build.ps1") + "\" -NoStop -Out \"" + Path.Combine(stage, "PilMonitor.exe") + "\"", 180000);
            }
            else
            {
                progress("İndiriliyor…");
                string zip = Path.Combine(work, "kaynak.zip");
                using (var wc = Client()) wc.DownloadFile("https://codeload.github.com/" + Repo + "/zip/refs/heads/" + Branch, zip);
                string ex = Path.Combine(work, "kaynak");
                ZipFile.ExtractToDirectory(zip, ex);
                var dirs = Directory.GetDirectories(ex);
                if (dirs.Length != 1 || !File.Exists(Path.Combine(dirs[0], "build.ps1"))) throw new Exception("İndirilen paket beklenen biçimde değil.");
                stage = dirs[0];
                progress("Derleniyor…");
                Run("powershell", "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(stage, "build.ps1") + "\" -NoStop", 180000);
            }
            string exe = Path.Combine(stage, "PilMonitor.exe");
            if (!File.Exists(exe)) throw new Exception("Derleme çıktı üretmedi.");
            progress("Yeniden başlatılıyor…");
            if (closeOthers)
            {
                int me = Process.GetCurrentProcess().Id;
                foreach (var p in Process.GetProcessesByName("PilMonitor"))
                {
                    try { if (p.Id != me && string.Equals(p.MainModule.FileName, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(5000); } }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            Process.Start(new ProcessStartInfo(exe, "--apply-update \"" + stage + "\" \"" + AppDir + "\" " + Process.GetCurrentProcess().Id) { UseShellExecute = false, WorkingDirectory = stage });
        }

        static void Run(string file, string args, int timeoutMs)
        {
            var psi = new ProcessStartInfo(file, args)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8
            };
            using (var p = Process.Start(psi))
            {
                var err = p.StandardError.ReadToEndAsync();
                string output = p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } throw new Exception(Path.GetFileName(file) + " zaman aşımına uğradı."); }
                if (p.ExitCode != 0)
                {
                    string msg = (err.Result + "\n" + output).Trim();
                    var lines = msg.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
                    throw new Exception(string.Join("\n", lines.Skip(Math.Max(0, lines.Length - 4))));
                }
            }
        }

        public static void RunFromCommandLine(bool force)
        {
            string log = Path.Combine(WorkDir, "son-guncelleme.txt");
            Action<string> write = s => { try { Directory.CreateDirectory(WorkDir); File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + s + "\r\n"); } catch { } };
            try
            {
                if (!force)
                {
                    Check();
                    if (!Available) { write("güncel: " + Current); return; }
                }
                // The tray copy of this exe keeps the file locked: close it once the new build is ready.
                Install(write, true);
            }
            catch (Exception e) { write("HATA: " + e.Message); }
        }

        // Second half, run by the NEW exe: wait for the old one to exit, copy the new files over, start it from AppDir.
        public static void Apply(string stage, string target, int oldPid)
        {
            try { using (var p = Process.GetProcessById(oldPid)) p.WaitForExit(20000); } catch { }
            string log = Path.Combine(WorkDir, "son-guncelleme.txt");
            try
            {
                foreach (var src in Directory.GetFiles(stage, "*", SearchOption.AllDirectories))
                {
                    string rel = src.Substring(stage.Length).TrimStart('\\');
                    if (rel.StartsWith(".git")) continue;
                    string dst = Path.Combine(target, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    for (int i = 0; ; i++)
                    {
                        try { File.Copy(src, dst, true); break; }
                        catch (IOException) { if (i >= 20) throw; Thread.Sleep(250); }   // the old exe may still be closing
                    }
                }
                File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " güncellendi: " + BuildInfo.Version + "\r\n");
            }
            catch (Exception e)
            {
                try { File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " HATA: " + e.Message + "\r\n"); } catch { }
            }
            Process.Start(new ProcessStartInfo(Path.Combine(target, "PilMonitor.exe")) { UseShellExecute = false, WorkingDirectory = target });
        }
    }
}
