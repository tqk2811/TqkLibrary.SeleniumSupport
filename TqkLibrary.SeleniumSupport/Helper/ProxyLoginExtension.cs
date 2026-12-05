using System.IO.Compression;
using OpenQA.Selenium.Chrome;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace TqkLibrary.SeleniumSupport
{
    /// <summary>
    /// 
    /// </summary>
    public static class ProxyLoginExtension
    {
        /// <summary>
        /// 
        /// </summary>
        /// <exception cref="ArgumentNullException"></exception>
        public static void GenerateExtension(string path, string host, string port, string? username = null, string? password = null, bool isPacked = true)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentNullException(nameof(path));
            if (string.IsNullOrEmpty(host)) throw new ArgumentNullException(nameof(host));
            if (string.IsNullOrEmpty(port)) throw new ArgumentNullException(nameof(port));
            //{port} is an unquoted number in background.js: only a valid port number may be injected
            if (!ushort.TryParse(port, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out ushort portNumber) || portNumber == 0)
                throw new ArgumentOutOfRangeException(nameof(port), port, "port must be a number in 1..65535");
            //if (string.IsNullOrEmpty(username)) throw new ArgumentNullException(nameof(username));
            //if (string.IsNullOrEmpty(password)) throw new ArgumentNullException(nameof(password));

            string background_ = ReplaceTokens(Resource.ProxyLogin_Ext_background, new Dictionary<string, string>()
            {
                { "host", EscapeJsString(host) },
                { "port", portNumber.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                { "username", EscapeJsString(username) },
                { "password", EscapeJsString(password) },
            });

            if (isPacked)
            {
                if (File.Exists(path)) try { File.Delete(path); } catch { }

                using FileStream fileStream = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read);
                using ZipArchive zipArchive = new ZipArchive(fileStream, ZipArchiveMode.Create);
                using (var stream = zipArchive.CreateEntry("manifest.json").Open())
                {
                    var buffer = Encoding.UTF8.GetBytes(Resource.ProxyLogin_Ext_manifest);
                    stream.Write(buffer, 0, buffer.Length);
                }
                using (var stream = zipArchive.CreateEntry("background.js").Open())
                {
                    var buffer = Encoding.UTF8.GetBytes(background_);
                    stream.Write(buffer, 0, buffer.Length);
                }
            }
            else
            {
                //never delete the directory recursively (a wrong path would wipe user data): only our own files are (over)written
                Directory.CreateDirectory(path);

                File.WriteAllText(Path.Combine(path, "background.js"), background_);
                File.WriteAllText(Path.Combine(path, "manifest.json"), Resource.ProxyLogin_Ext_manifest);
            }
        }

        /// <summary>
        /// Escape a value for use inside a double-quoted JavaScript string literal in the extension templates
        /// (a password containing " or \ would otherwise break or inject into the script).
        /// </summary>
        internal static string EscapeJsString(string? value)
        {
            string json = Newtonsoft.Json.JsonConvert.ToString(value ?? string.Empty);
            return json.Substring(1, json.Length - 2);
        }

        static readonly Regex _tokenRegex = new Regex(@"\{(\w+)\}", RegexOptions.Compiled);
        /// <summary>
        /// Replace every {token} of <paramref name="template"/> in a single pass, so a value that itself
        /// contains "{otherToken}" is never substituted again. Unknown tokens are kept as is.
        /// </summary>
        internal static string ReplaceTokens(string template, IReadOnlyDictionary<string, string> values)
            => _tokenRegex.Replace(template, m => values.TryGetValue(m.Groups[1].Value, out string? value) ? value : m.Value);

        /// <summary>
        /// 
        /// </summary>
        /// <exception cref="ArgumentNullException"></exception>
        public static void GenerateExtension(string filepath, string host, int port, string? username = null, string? password = null, bool isPacked = true)
          => GenerateExtension(filepath, host, port.ToString(System.Globalization.CultureInfo.InvariantCulture), username, password, isPacked);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="chromeOptions"></param>
        /// <param name="filepath"></param>
        /// <param name="host"></param>
        /// <param name="port"></param>
        /// <param name="username"></param>
        /// <param name="password"></param>
        /// <exception cref="ArgumentNullException"></exception>
        public static void AddProxyLoginExtension(this ChromeOptions chromeOptions, string filepath, string host, string port, string? username = null, string? password = null)
        {
            GenerateExtension(filepath, host, port, username, password, true);
            chromeOptions.AddExtension(filepath);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="chromeOptions"></param>
        /// <param name="filepath"></param>
        /// <param name="host"></param>
        /// <param name="port"></param>
        /// <param name="username"></param>
        /// <param name="password"></param>
        /// <exception cref="ArgumentNullException"></exception>
        public static void AddProxyLoginExtension(this ChromeOptions chromeOptions, string filepath, string host, int port, string? username = null, string? password = null)
            => AddProxyLoginExtension(chromeOptions, filepath, host, port.ToString(System.Globalization.CultureInfo.InvariantCulture), username, password);
    }
}