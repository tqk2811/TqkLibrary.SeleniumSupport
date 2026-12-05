using OpenQA.Selenium.Chrome;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TqkLibrary.SeleniumSupport
{
    /// <summary>
    /// 
    /// </summary>
    public static class GoogleLoginExtension
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="dirPath"></param>
        /// <param name="email"></param>
        /// <param name="pass"></param>
        /// <param name="recovery"></param>
        /// <param name="timeout"></param>
        /// <param name="intervalTime"></param>
        public static void GenerateExtension(string dirPath, string email, string pass, string recovery, int timeout = 60000, int intervalTime = 500)
        {
            string inject_ = Resource.GoogleLogin_Ext_inject
              .Replace("{email}", ProxyLoginExtension.EscapeJsString(email))
              .Replace("{pass}", ProxyLoginExtension.EscapeJsString(pass))
              .Replace("{recovery}", ProxyLoginExtension.EscapeJsString(recovery))
              .Replace("{timeout}", timeout.ToString(System.Globalization.CultureInfo.InvariantCulture))
              .Replace("{intervalTime}", intervalTime.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (Directory.Exists(dirPath)) try { Directory.Delete(dirPath, true); } catch { }

            var dirInfo = Directory.CreateDirectory(dirPath);

            using StreamWriter manifet = new StreamWriter(Path.Combine(dirInfo.FullName, "manifest.json"));
            manifet.Write(Resource.GoogleLogin_Ext_manifest);

            using StreamWriter inject = new StreamWriter(Path.Combine(dirInfo.FullName, "inject.js"));
            inject.Write(inject_);

            using StreamWriter background = new StreamWriter(Path.Combine(dirInfo.FullName, "background.js"));
            background.Write(Resource.GoogleLogin_Ext_background);
        }
    }
}
