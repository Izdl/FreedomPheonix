using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Numerics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

[assembly: AssemblyTitle("Discord AutoPatch")]
[assembly: AssemblyDescription("Discord AutoPatch by izdl")]
[assembly: AssemblyProduct("Discord")]
[assembly: AssemblyCompany("izdl")]
[assembly: AssemblyCopyright("Made by izdl - https://github.com/Izdl")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace DiscordAutoPatch
{
    // BLAKE2b-512 (unkeyed), used by minisign prehashed signatures.
    public static class Blake2b
    {
        static readonly ulong[] IV = new ulong[]
        {
            0x6a09e667f3bcc908UL, 0xbb67ae8584caa73bUL, 0x3c6ef372fe94f82bUL, 0xa54ff53a5f1d36f1UL,
            0x510e527fade682d1UL, 0x9b05688c2b3e6c1fUL, 0x1f83d9abfb41bd6bUL, 0x5be0cd19137e2179UL
        };

        static readonly int[][] Sigma = new int[][]
        {
            new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 },
            new int[] { 14, 10, 4, 8, 9, 15, 13, 6, 1, 12, 0, 2, 11, 7, 5, 3 },
            new int[] { 11, 8, 12, 0, 5, 2, 15, 13, 10, 14, 3, 6, 7, 1, 9, 4 },
            new int[] { 7, 9, 3, 1, 13, 12, 11, 14, 2, 6, 5, 10, 4, 0, 15, 8 },
            new int[] { 9, 0, 5, 7, 2, 4, 10, 15, 14, 1, 11, 12, 6, 8, 3, 13 },
            new int[] { 2, 12, 6, 10, 0, 11, 8, 3, 4, 13, 7, 5, 15, 14, 1, 9 },
            new int[] { 12, 5, 1, 15, 14, 13, 4, 10, 0, 7, 6, 3, 9, 2, 8, 11 },
            new int[] { 13, 11, 7, 14, 12, 1, 3, 9, 5, 0, 15, 4, 8, 6, 2, 10 },
            new int[] { 6, 15, 14, 9, 11, 3, 0, 8, 12, 2, 13, 7, 1, 4, 10, 5 },
            new int[] { 10, 2, 8, 4, 7, 6, 1, 5, 15, 11, 9, 14, 3, 12, 13, 0 },
            new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 },
            new int[] { 14, 10, 4, 8, 9, 15, 13, 6, 1, 12, 0, 2, 11, 7, 5, 3 }
        };

        static ulong RotR(ulong x, int n)
        {
            return (x >> n) | (x << (64 - n));
        }

        static void G(ulong[] v, int a, int b, int c, int d, ulong x, ulong y)
        {
            v[a] = v[a] + v[b] + x;
            v[d] = RotR(v[d] ^ v[a], 32);
            v[c] = v[c] + v[d];
            v[b] = RotR(v[b] ^ v[c], 24);
            v[a] = v[a] + v[b] + y;
            v[d] = RotR(v[d] ^ v[a], 16);
            v[c] = v[c] + v[d];
            v[b] = RotR(v[b] ^ v[c], 63);
        }

        static void Compress(ulong[] h, byte[] block, ulong t, bool last)
        {
            ulong[] m = new ulong[16];
            for (int i = 0; i < 16; i++) m[i] = BitConverter.ToUInt64(block, i * 8);
            ulong[] v = new ulong[16];
            for (int i = 0; i < 8; i++) { v[i] = h[i]; v[i + 8] = IV[i]; }
            v[12] ^= t;
            if (last) v[14] = ~v[14];
            for (int r = 0; r < 12; r++)
            {
                int[] s = Sigma[r];
                G(v, 0, 4, 8, 12, m[s[0]], m[s[1]]);
                G(v, 1, 5, 9, 13, m[s[2]], m[s[3]]);
                G(v, 2, 6, 10, 14, m[s[4]], m[s[5]]);
                G(v, 3, 7, 11, 15, m[s[6]], m[s[7]]);
                G(v, 0, 5, 10, 15, m[s[8]], m[s[9]]);
                G(v, 1, 6, 11, 12, m[s[10]], m[s[11]]);
                G(v, 2, 7, 8, 13, m[s[12]], m[s[13]]);
                G(v, 3, 4, 9, 14, m[s[14]], m[s[15]]);
            }
            for (int i = 0; i < 8; i++) h[i] ^= v[i] ^ v[i + 8];
        }

        public static byte[] Hash512(byte[] data)
        {
            ulong[] h = (ulong[])IV.Clone();
            h[0] ^= 0x01010040UL; // digest length 64, key length 0, fanout 1, depth 1
            byte[] block = new byte[128];
            int len = data.Length;
            int offset = 0;
            ulong t = 0;
            while (len - offset > 128)
            {
                Array.Copy(data, offset, block, 0, 128);
                t += 128;
                Compress(h, block, t, false);
                offset += 128;
            }
            int rem = len - offset;
            Array.Clear(block, 0, 128);
            if (rem > 0) Array.Copy(data, offset, block, 0, rem);
            t += (ulong)rem;
            Compress(h, block, t, true);
            byte[] outBytes = new byte[64];
            for (int i = 0; i < 8; i++)
            {
                byte[] w = BitConverter.GetBytes(h[i]);
                Array.Copy(w, 0, outBytes, i * 8, 8);
            }
            return outBytes;
        }
    }

    // Ed25519 signature verification (RFC 8032), using System.Numerics.BigInteger.
    public static class Ed25519
    {
        static readonly BigInteger P = BigInteger.Pow(2, 255) - 19;
        static readonly BigInteger L = BigInteger.Pow(2, 252) + BigInteger.Parse("27742317777372353535851937790883648493");
        static BigInteger D;
        static BigInteger I;
        static Point Base;

        struct Point
        {
            public BigInteger X, Y, Z, T;
        }

        static Ed25519()
        {
            D = Mod(-121665 * ModPow(121666, P - 2, P), P);
            I = ModPow(2, (P - 1) / 4, P);
            BigInteger bx = BigInteger.Parse("15112221349535400772501151409588531511454012693041857206046113283949847762202");
            BigInteger by = BigInteger.Parse("46316835694926478169428394003475163141307993866256225615783033603165251855960");
            Base = new Point();
            Base.X = bx;
            Base.Y = by;
            Base.Z = BigInteger.One;
            Base.T = Mod(bx * by, P);
        }

        static BigInteger Mod(BigInteger a, BigInteger m)
        {
            BigInteger r = a % m;
            if (r.Sign < 0) r += m;
            return r;
        }

        static BigInteger ModPow(BigInteger a, BigInteger e, BigInteger m)
        {
            BigInteger result = BigInteger.One;
            a = Mod(a, m);
            while (e > 0)
            {
                if (!(e & 1).IsZero) result = (result * a) % m;
                a = (a * a) % m;
                e >>= 1;
            }
            return result;
        }

        static BigInteger FromLE(byte[] b, int offset, int len)
        {
            byte[] t = new byte[len + 1];
            Array.Copy(b, offset, t, 0, len);
            t[len] = 0;
            return new BigInteger(t);
        }

        static bool Decompress(byte[] enc, out Point p)
        {
            p = new Point();
            if (enc == null || enc.Length != 32) return false;
            byte[] b = new byte[32];
            Array.Copy(enc, b, 32);
            int sign = (b[31] >> 7) & 1;
            b[31] &= 0x7F;
            BigInteger y = FromLE(b, 0, 32);
            if (y >= P) return false;
            BigInteger y2 = Mod(y * y, P);
            BigInteger v = Mod(D * y2 + 1, P);
            BigInteger u = Mod(y2 - 1, P);
            BigInteger x2 = Mod(u * ModPow(v, P - 2, P), P);
            BigInteger x = ModPow(x2, (P + 3) / 8, P);
            if (Mod(x * x - x2, P).Sign != 0)
            {
                x = Mod(x * I, P);
                if (Mod(x * x - x2, P).Sign != 0) return false;
            }
            if (x.IsZero && sign == 1) return false;
            if ((int)(x & 1) != sign) x = P - x;
            p.X = x;
            p.Y = y;
            p.Z = BigInteger.One;
            p.T = Mod(x * y, P);
            return true;
        }

        static Point AddPoints(Point p, Point q)
        {
            BigInteger A = Mod((p.Y - p.X) * (q.Y - q.X), P);
            BigInteger B = Mod((p.Y + p.X) * (q.Y + q.X), P);
            BigInteger C = Mod(p.T * 2 * D * q.T, P);
            BigInteger DD = Mod(p.Z * 2 * q.Z, P);
            BigInteger E = Mod(B - A, P);
            BigInteger F = Mod(DD - C, P);
            BigInteger G = Mod(DD + C, P);
            BigInteger H = Mod(B + A, P);
            Point r = new Point();
            r.X = Mod(E * F, P);
            r.Y = Mod(G * H, P);
            r.T = Mod(E * H, P);
            r.Z = Mod(F * G, P);
            return r;
        }

        static Point ScalarMult(BigInteger s, Point p)
        {
            Point acc = new Point();
            acc.X = BigInteger.Zero;
            acc.Y = BigInteger.One;
            acc.Z = BigInteger.One;
            acc.T = BigInteger.Zero;
            for (int i = 255; i >= 0; i--)
            {
                acc = AddPoints(acc, acc);
                if (!((s >> i) & 1).IsZero) acc = AddPoints(acc, p);
            }
            return acc;
        }

        static bool EqualPoints(Point a, Point b)
        {
            return Mod(a.X * b.Z - b.X * a.Z, P).IsZero && Mod(a.Y * b.Z - b.Y * a.Z, P).IsZero;
        }

        public static bool Verify(byte[] message, byte[] publicKey, byte[] signature)
        {
            if (message == null || publicKey == null || signature == null) return false;
            if (publicKey.Length != 32 || signature.Length != 64) return false;
            byte[] rEnc = new byte[32];
            Array.Copy(signature, 0, rEnc, 0, 32);
            BigInteger s = FromLE(signature, 32, 32);
            if (s >= L) return false;
            Point a, r;
            if (!Decompress(publicKey, out a)) return false;
            if (!Decompress(rEnc, out r)) return false;
            byte[] hashInput = new byte[64 + message.Length];
            Array.Copy(rEnc, 0, hashInput, 0, 32);
            Array.Copy(publicKey, 0, hashInput, 32, 32);
            Array.Copy(message, 0, hashInput, 64, message.Length);
            byte[] digest;
            using (SHA512 sha = SHA512.Create()) digest = sha.ComputeHash(hashInput);
            BigInteger k = Mod(FromLE(digest, 0, 64), L);
            Point lhs = ScalarMult(s, Base);
            Point rhs = AddPoints(r, ScalarMult(k, a));
            return EqualPoints(lhs, rhs);
        }
    }

    // minisign verification of a release's SHA256SUMS (prehashed Ed25519 + global signature).
    public static class MiniSign
    {
        // PhoeCord's release keys (crates/phoecord-installer/update-key.pub and update-key-2.pub).
        public const string KEY1 = "RWT1APOBGIWIzPEi+JyxirIEYBNnBN8ZMtkGmneGBuYA6NooYEEJS0Ag";
        public const string KEY2 = "RWSsiSqMUxeX7GcdpoG1IOuEHM/VIJWXe9x/8SkHJ0RI8cYX/VLjlyTD";

        static string[] Lines(string text)
        {
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        public static bool VerifySums(byte[] sums, string sigText, string version)
        {
            try
            {
                string[] lines = Lines(sigText);
                if (lines.Length < 4) return false;
                byte[] blob = Convert.FromBase64String(lines[1].Trim());
                if (blob.Length != 74) return false;
                if (blob[0] != (byte)'E' || blob[1] != (byte)'D') return false; // prehashed only
                byte[] keyId = new byte[8];
                Array.Copy(blob, 2, keyId, 0, 8);
                byte[] sig = new byte[64];
                Array.Copy(blob, 10, sig, 0, 64);
                if (!lines[2].StartsWith("trusted comment: ")) return false;
                string comment = lines[2].Substring(17);
                if (comment.TrimEnd() != "phoecord " + version) return false;
                byte[] globalSig = Convert.FromBase64String(lines[3].Trim());
                if (globalSig.Length != 64) return false;
                byte[] digest = Blake2b.Hash512(sums);
                byte[] commentBytes = Encoding.UTF8.GetBytes(comment);
                byte[] globalMsg = new byte[64 + commentBytes.Length];
                Array.Copy(sig, 0, globalMsg, 0, 64);
                Array.Copy(commentBytes, 0, globalMsg, 64, commentBytes.Length);

                string[] keys = new string[] { KEY1, KEY2 };
                foreach (string keyB64 in keys)
                {
                    byte[] kb = Convert.FromBase64String(keyB64);
                    if (kb.Length != 42) continue;
                    bool same = true;
                    for (int i = 0; i < 8; i++)
                    {
                        if (kb[2 + i] != keyId[i]) { same = false; break; }
                    }
                    if (!same) continue;
                    byte[] pub = new byte[32];
                    Array.Copy(kb, 10, pub, 0, 32);
                    if (!Ed25519.Verify(digest, pub, sig)) continue;
                    if (!Ed25519.Verify(globalMsg, pub, globalSig)) continue;
                    return true;
                }
                return false;
            }
            catch { return false; }
        }
    }

    static class Program
    {
        const string RepoPage = "https://github.com/Nanda070/phoecord";
        const string ApiUrl = "https://api.github.com/repos/Nanda070/phoecord/releases?per_page=20";
        const int CheckEverySeconds = 3600;
        const long ZipLimit = 400L * 1024 * 1024;

        static string Root()
        {
            return AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        }

        static string DataDir()
        {
            return Path.Combine(Root(), @"data\autopatch");
        }

        static long Now()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        static void Log(string line)
        {
            try
            {
                Directory.CreateDirectory(DataDir());
                File.AppendAllText(Path.Combine(DataDir(), "autopatch.log"),
                    DateTime.Now.ToString("s") + " " + line + "\r\n");
            }
            catch { }
        }

        static long LastCheck()
        {
            try
            {
                string p = Path.Combine(DataDir(), "state.txt");
                if (!File.Exists(p)) return 0;
                foreach (string line in File.ReadAllLines(p))
                {
                    if (line.StartsWith("last_check="))
                    {
                        long v;
                        if (long.TryParse(line.Substring(11).Trim(), out v)) return v;
                    }
                }
            }
            catch { }
            return 0;
        }

        static void SetLastCheck(long t)
        {
            try
            {
                Directory.CreateDirectory(DataDir());
                File.WriteAllText(Path.Combine(DataDir(), "state.txt"), "last_check=" + t.ToString() + "\r\n");
            }
            catch { }
        }

        static int Main(string[] args)
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                if (args.Length > 0 && args[0] == "--verify-sums")
                {
                    if (args.Length < 4) return 1;
                    bool ok = MiniSign.VerifySums(File.ReadAllBytes(args[1]), File.ReadAllText(args[2]), args[3]);
                    return ok ? 0 : 2;
                }
                if (args.Length > 0 && args[0] == "--check-now") return CheckJob(true);
                if (args.Length > 0 && args[0] == "--check") return CheckJob(false);
                if (args.Length > 0 && args[0] == "--apply") { ApplyPending(); return 0; }
                ApplyPending();
                SpawnCheck();
                return 0;
            }
            catch (Exception ex)
            {
                try { Log("fatal: " + ex.Message); } catch { }
                return 0;
            }
        }

        static void SpawnCheck()
        {
            if (Now() - LastCheck() < CheckEverySeconds) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Assembly.GetExecutingAssembly().Location;
                psi.Arguments = "--check";
                psi.WorkingDirectory = Root();
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }
        }

        static int CheckJob(bool force)
        {
            Mutex mutex = null;
            bool owned = false;
            try
            {
                mutex = new Mutex(false, "Local\\DiscordAutoPatch");
                try { owned = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { owned = true; }
                if (!owned) return 0;
                long now = Now();
                if (!force && now - LastCheck() < CheckEverySeconds) return 0;
                SetLastCheck(now);
                CheckForUpdate();
                return 0;
            }
            catch (Exception ex)
            {
                Log("check error: " + ex.Message);
                return 0;
            }
            finally
            {
                if (owned) { try { mutex.ReleaseMutex(); } catch { } }
                if (mutex != null) { try { mutex.Dispose(); } catch { } }
            }
        }

        static int[] GetInstalledVersion()
        {
            string exe = Path.Combine(Root(), @"engine\engine.exe");
            if (!File.Exists(exe)) return null;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.Arguments = "--version";
                psi.WorkingDirectory = Root();
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.EnvironmentVariables["NO_COLOR"] = "1";
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.Start();
                    System.Threading.Tasks.Task<string> to = p.StandardOutput.ReadToEndAsync();
                    System.Threading.Tasks.Task<string> te = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(8000))
                    {
                        try { p.Kill(); } catch { }
                        return null;
                    }
                    p.WaitForExit();
                    return ParseVersion(to.Result + " " + te.Result);
                }
            }
            catch { return null; }
        }

        static int[] ParseVersion(string s)
        {
            if (s == null) return null;
            Match m = Regex.Match(s, @"(\d+)\.(\d+)\.(\d+)");
            if (!m.Success) return null;
            int major, minor, patch;
            if (!int.TryParse(m.Groups[1].Value, out major)) return null;
            if (!int.TryParse(m.Groups[2].Value, out minor)) return null;
            if (!int.TryParse(m.Groups[3].Value, out patch)) return null;
            return new int[] { major, minor, patch };
        }

        static string VersionText(int[] v)
        {
            return v[0] + "." + v[1] + "." + v[2];
        }

        static int CompareVersion(int[] a, int[] b)
        {
            for (int i = 0; i < 3; i++)
            {
                if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
            }
            return 0;
        }

        static void CheckForUpdate()
        {
            int[] installed = GetInstalledVersion();
            if (installed == null)
            {
                Log("check: could not read the installed PhoeCord version");
                return;
            }
            string installedText = VersionText(installed);
            bool apiOk = false;
            string apiError = "";
            int[] latest = null;
            string tag = null;
            try
            {
                string json = Encoding.UTF8.GetString(HttpGet(ApiUrl, 4 * 1024 * 1024, 15000));
                latest = LatestFromApi(json, installed, out tag);
                apiOk = true;
            }
            catch (Exception ex) { apiError = ex.Message; }

            if (!apiOk)
            {
                // GitHub's API limit: releases/latest/download is not rate-limited.
                try
                {
                    string sig = Encoding.UTF8.GetString(HttpGet(RepoPage + "/releases/latest/download/SHA256SUMS.minisig", 4096, 15000));
                    string comment = TrustedComment(sig);
                    if (comment.StartsWith("phoecord "))
                    {
                        string ver = comment.Substring(9);
                        Match m = Regex.Match(ver, @"^(\d+)\.(\d+)\.(\d+)$");
                        if (m.Success)
                        {
                            int[] v = new int[] { int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value) };
                            if (CompareVersion(v, installed) > 0)
                            {
                                latest = v;
                                tag = "v" + VersionText(v);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log("check: update lookup failed (" + apiError + "; " + ex.Message + ")");
                    return;
                }
            }

            if (latest == null || CompareVersion(latest, installed) <= 0)
            {
                Log("check: PhoeCord " + installedText + " is up to date");
                return;
            }
            string version = VersionText(latest);
            Log("check: PhoeCord " + version + " is available (installed " + installedText + ")");
            InstallUpdate(version, tag);
        }

        static int[] LatestFromApi(string json, int[] installed, out string tagOut)
        {
            tagOut = null;
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = 4 * 1024 * 1024;
            object parsed = ser.DeserializeObject(json);
            object[] releases = parsed as object[];
            if (releases == null) throw new Exception("unexpected release list");
            int[] best = null;
            foreach (object o in releases)
            {
                Dictionary<string, object> r = o as Dictionary<string, object>;
                if (r == null) continue;
                if (r.ContainsKey("draft") && Convert.ToBoolean(r["draft"])) continue;
                if (r.ContainsKey("prerelease") && Convert.ToBoolean(r["prerelease"])) continue;
                string tag = r.ContainsKey("tag_name") ? Convert.ToString(r["tag_name"]) : "";
                if (string.IsNullOrEmpty(tag) || tag.IndexOf('-') >= 0) continue;
                Match m = Regex.Match(tag, @"^v(\d+)\.(\d+)\.(\d+)$");
                if (!m.Success) continue;
                int[] v = new int[] { int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value) };
                if (CompareVersion(v, installed) <= 0) continue;
                if (best == null || CompareVersion(v, best) > 0)
                {
                    best = v;
                    tagOut = tag;
                }
            }
            return best;
        }

        static string TrustedComment(string sigText)
        {
            foreach (string raw in sigText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                if (raw.StartsWith("trusted comment: ")) return raw.Substring(17).TrimEnd();
            }
            return "";
        }

        static string FindHash(string sumsText, string fileName)
        {
            foreach (string raw in sumsText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                string[] parts = line.Split(new char[] { ' ', '\t' }, 2);
                if (parts.Length != 2) continue;
                string hash = parts[0].Trim();
                string name = parts[1].Trim();
                if (name.StartsWith("*")) name = name.Substring(1);
                if (!name.Equals(fileName, StringComparison.OrdinalIgnoreCase)) continue;
                if (hash.Length != 64) return null;
                foreach (char c in hash) if (!Uri.IsHexDigit(c)) return null;
                return hash.ToLowerInvariant();
            }
            return null;
        }

        static byte[] HttpGet(string url, int limit, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Discord-AutoPatch/1.0";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = true;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                if (resp.StatusCode != HttpStatusCode.OK) throw new Exception("HTTP " + (int)resp.StatusCode);
                if (resp.ContentLength > limit) throw new Exception("answer is too large");
                using (Stream s = resp.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buf = new byte[65536];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0)
                    {
                        if (ms.Length + n > limit) throw new Exception("answer is too large");
                        ms.Write(buf, 0, n);
                    }
                    return ms.ToArray();
                }
            }
        }

        static void DownloadFile(string url, string path, long limit, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Discord-AutoPatch/1.0";
            req.Timeout = 30000;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = true;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                if (resp.StatusCode != HttpStatusCode.OK) throw new Exception("HTTP " + (int)resp.StatusCode);
                if (resp.ContentLength > limit) throw new Exception("download is too large");
                using (Stream s = resp.GetResponseStream())
                using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] buf = new byte[131072];
                    int n;
                    long total = 0;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0)
                    {
                        total += n;
                        if (total > limit) throw new Exception("download is too large");
                        fs.Write(buf, 0, n);
                    }
                }
            }
        }

        static string HashFile(string path)
        {
            using (FileStream fs = File.OpenRead(path))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        static void InstallUpdate(string version, string tag)
        {
            if (string.IsNullOrEmpty(tag)) tag = "v" + version;
            string baseUrl = RepoPage + "/releases/download/" + tag + "/";
            string zipName = "phoecord-v" + version + "-windows-x86_64.zip";
            string zipPath = Path.Combine(DataDir(), "download.zip.part");
            try
            {
                byte[] sums = HttpGet(baseUrl + "SHA256SUMS", 1024 * 1024, 20000);
                string sigText = Encoding.UTF8.GetString(HttpGet(baseUrl + "SHA256SUMS.minisig", 4096, 20000));
                if (!MiniSign.VerifySums(sums, sigText, version))
                {
                    Log("update refused: SHA256SUMS.minisig does not verify for PhoeCord " + version);
                    return;
                }
                string expected = FindHash(Encoding.UTF8.GetString(sums), zipName);
                if (expected == null)
                {
                    Log("update refused: " + zipName + " is not listed in SHA256SUMS");
                    return;
                }
                Directory.CreateDirectory(DataDir());
                if (File.Exists(zipPath)) File.Delete(zipPath);
                DownloadFile(baseUrl + zipName, zipPath, ZipLimit, 300000);
                string actual = HashFile(zipPath);
                if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(zipPath); } catch { }
                    Log("update refused: " + zipName + " does not match SHA256SUMS");
                    return;
                }
                string staging = Path.Combine(DataDir(), "staging.tmp");
                ExtractEngine(zipPath, staging);
                string pending = Path.Combine(DataDir(), "pending");
                if (Directory.Exists(pending)) Directory.Delete(pending, true);
                File.WriteAllText(Path.Combine(DataDir(), "pending.txt"), "version=" + version + "\r\n");
                Directory.Move(staging, pending);
                try { File.Delete(zipPath); } catch { }
                Log("downloaded PhoeCord " + version + " (signature and SHA-256 checked); it installs at the next Discord start");
            }
            catch (Exception ex)
            {
                try { if (File.Exists(zipPath)) File.Delete(zipPath); } catch { }
                Log("update download failed: " + ex.Message);
            }
        }

        static void ExtractEntry(ZipArchiveEntry e, string dst)
        {
            using (Stream s = e.Open())
            using (FileStream fs = new FileStream(dst, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] buf = new byte[131072];
                int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
            }
        }

        static void ExtractEngine(string zipPath, string staging)
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
            Directory.CreateDirectory(staging);
            string lic = Path.Combine(staging, "licenses");
            Directory.CreateDirectory(lic);
            bool gotExe = false;
            bool gotDll = false;
            using (FileStream fs = File.OpenRead(zipPath))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string name = e.FullName.Replace('\\', '/').TrimStart('/');
                    if (name.EndsWith("/")) continue; // folder
                    string lower = name.ToLowerInvariant();
                    if (lower == "phoecord.exe")
                    {
                        ExtractEntry(e, Path.Combine(staging, "engine.exe"));
                        gotExe = true;
                    }
                    else if (lower == "loader/version.dll")
                    {
                        ExtractEntry(e, Path.Combine(staging, "version.dll"));
                        gotDll = true;
                    }
                    else if (lower == "license" || lower == "notice" || lower == "terms.md" || lower == "terms.ru.md")
                    {
                        ExtractEntry(e, Path.Combine(lic, e.Name));
                    }
                    else if (lower.StartsWith("licenses/") && lower.IndexOf('/', 9) < 0 && lower.EndsWith(".txt"))
                    {
                        ExtractEntry(e, Path.Combine(lic, e.Name));
                    }
                }
            }
            if (!gotExe || !gotDll)
            {
                try { Directory.Delete(staging, true); } catch { }
                throw new Exception("update archive is missing the engine or loader");
            }
        }

        static void ReplaceFile(string src, string dst)
        {
            string tmp = dst + ".autopatch-new";
            try
            {
                string parent = Path.GetDirectoryName(dst);
                if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                File.Copy(src, tmp, true);
                if (File.Exists(dst)) File.Delete(dst);
                File.Move(tmp, dst);
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                throw;
            }
        }

        static bool IsBusy()
        {
            string prefix = Root() + "\\";
            int me = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id == me) continue;
                    string path = p.MainModule.FileName;
                    if (string.IsNullOrEmpty(path)) continue;
                    if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                    string rel = path.Substring(prefix.Length);
                    if (rel.Equals("Discord.exe", StringComparison.OrdinalIgnoreCase)) continue; // this launcher
                    if (rel.Equals("AutoPatch.exe", StringComparison.OrdinalIgnoreCase)) continue;
                    if (rel.StartsWith(@"data\", StringComparison.OrdinalIgnoreCase)) continue;
                    return true;
                }
                catch { }
            }
            return false;
        }

        static void CleanPending()
        {
            try
            {
                string p = Path.Combine(DataDir(), "pending");
                if (Directory.Exists(p)) Directory.Delete(p, true);
            }
            catch { }
            try
            {
                string f = Path.Combine(DataDir(), "pending.txt");
                if (File.Exists(f)) File.Delete(f);
            }
            catch { }
        }

        static void ApplyPending()
        {
            try
            {
                string pfile = Path.Combine(DataDir(), "pending.txt");
                string pdir = Path.Combine(DataDir(), "pending");
                if (!File.Exists(pfile) || !Directory.Exists(pdir)) return;
                string version = "";
                foreach (string line in File.ReadAllLines(pfile))
                {
                    if (line.StartsWith("version=")) version = line.Substring(8).Trim();
                }
                string stagedExe = Path.Combine(pdir, "engine.exe");
                string stagedDll = Path.Combine(pdir, "version.dll");
                if (!File.Exists(stagedExe) || !File.Exists(stagedDll))
                {
                    Log("pending update is incomplete; discarded");
                    CleanPending();
                    return;
                }
                if (IsBusy())
                {
                    Log("pending PhoeCord " + version + " waits: Discord is running");
                    return;
                }
                string targetExe = Path.Combine(Root(), @"engine\engine.exe");
                string targetDll = Path.Combine(Root(), @"engine\loader\version.dll");
                string backupDir = Path.Combine(DataDir(), "backup");
                Directory.CreateDirectory(backupDir);
                string backupExe = Path.Combine(backupDir, "engine.exe");
                string backupDll = Path.Combine(backupDir, "version.dll");
                bool hadExe = File.Exists(targetExe);
                bool hadDll = File.Exists(targetDll);
                try
                {
                    if (hadExe) File.Copy(targetExe, backupExe, true);
                    if (hadDll) File.Copy(targetDll, backupDll, true);
                    ReplaceFile(stagedExe, targetExe);
                    ReplaceFile(stagedDll, targetDll);
                    string licSrc = Path.Combine(pdir, "licenses");
                    if (Directory.Exists(licSrc))
                    {
                        string licDst = Path.Combine(Root(), @"engine\licenses");
                        Directory.CreateDirectory(licDst);
                        foreach (string f in Directory.GetFiles(licSrc))
                        {
                            string name = Path.GetFileName(f);
                            if (name.Equals("SOURCE.txt", StringComparison.OrdinalIgnoreCase)) continue;
                            try { File.Copy(f, Path.Combine(licDst, name), true); } catch { }
                        }
                    }
                }
                catch (Exception ex)
                {
                    try { if (hadExe && File.Exists(backupExe)) ReplaceFile(backupExe, targetExe); } catch { }
                    try { if (hadDll && File.Exists(backupDll)) ReplaceFile(backupDll, targetDll); } catch { }
                    Log("could not install pending PhoeCord " + version + ": " + ex.Message);
                    return;
                }
                CleanPending();
                Log("installed PhoeCord " + version + " (previous engine kept in data\\autopatch\\backup)");
            }
            catch (Exception ex)
            {
                Log("apply error: " + ex.Message);
            }
        }
    }
}
