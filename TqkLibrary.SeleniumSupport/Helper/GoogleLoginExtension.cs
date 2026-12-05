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
            string inject_ = ProxyLoginExtension.ReplaceTokens(Resource.GoogleLogin_Ext_inject, new Dictionary<string, string>()
            {
                { "email", ProxyLoginExtension.EscapeJsString(email) },
                { "pass", ProxyLoginExtension.EscapeJsString(pass) },
                { "recovery", ProxyLoginExtension.EscapeJsString(recovery) },
                { "timeout", timeout.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                { "intervalTime", intervalTime.ToString(System.Globalization.CultureInfo.InvariantCulture) },
            });
            //never delete the directory recursively (a wrong path would wipe user data): only our own files are (over)written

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
