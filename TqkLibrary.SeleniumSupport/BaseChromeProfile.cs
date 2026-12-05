using Newtonsoft.Json;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using TqkLibrary.SeleniumSupport.Helper;
using TqkLibrary.SeleniumSupport.Helper.WaitHeplers;
using TqkLibrary.SeleniumSupport.Interfaces;

namespace TqkLibrary.SeleniumSupport
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="change"></param>
    public delegate void RunningStateChange(bool change);
    /// <summary>
    /// 
    /// </summary>
    public abstract partial class BaseChromeProfile
    {
        /// <summary>
        /// 
        /// </summary>
        public bool HideCommandPromptWindow { get; set; } = true;
        /// <summary>
        /// 
        /// </summary>
        public TimeSpan CommandTimeout { get; set; } = TimeSpan.FromMinutes(3);


        /// <summary>
        /// 
        /// </summary>
        public bool IsOpenChrome
        {
            get { return ChromeDriver != null || IsProcessAlive(_process); }
        }
        /// <summary>
        ///
        /// </summary>
        public bool IsOpenProcess { get { return IsProcessAlive(_process); } }

        //takes a snapshot so a concurrent detach (Process_Exited/CloseChromeAsync) cannot cause NRE
        static bool IsProcessAlive(Process? process)
        {
            if (process is null) return false;
            try { return !process.HasExited; }
            catch (InvalidOperationException) { return false; }//disposed or not associated
        }

        /// <summary>
        /// 
        /// </summary>
        public bool IsOpenSelenium { get { return IsOpenChrome && ChromeDriver != null; } }

        /// <summary>
        /// 
        /// </summary>
        public event RunningStateChange? StateChange;


        /// <summary>
        /// 
        /// </summary>
        public virtual ChromeDriver? ChromeDriver { get; private set; }



        /// <summary>
        /// 
        /// </summary>
        protected virtual ChromeDriverService? _service { get; private set; }
        /// <summary>
        /// 
        /// </summary>
        protected virtual Process? _process { get; private set; }
        /// <summary>
        /// 
        /// </summary>
        protected virtual IControlChromeProcess? _remoteChromeProcess { get; private set; }


        /// <summary>
        /// <strong>AddArguments:</strong>
        /// <para>
        /// --no-sandbox<br/>
        /// --disable-notifications<br/>
        /// --disable-web-security<br/>
        /// --disable-translate<br/>
        /// --disable-blink-features<br/>
        /// --disable-blink-features=AutomationControlled<br/>
        /// --disable-popup-blocking<br/>
        /// --disable-infobars<br/>
        /// --ignore-certificate-errors<br/>
        /// --allow-running-insecure-content
        /// </para>
        ///
        /// <strong>AddExcludedArgument:</strong>
        /// <para>
        /// enable-automation
        /// </para>
        ///
        /// <strong>AddAdditionalCapability:</strong>
        /// <para>
        /// useAutomationExtension false
        /// </para>
        ///
        /// <strong>AddUserProfilePreference:</strong>
        /// <para>
        /// credentials_enable_service false<br/>
        /// profile.password_manager_enabled false
        /// </para>
        /// </summary>
        /// <returns></returns>
        public virtual ChromeOptions DefaultChromeOptions(string? BinaryLocation = null)
        {
            ChromeOptions options = new ChromeOptions();
            if (!string.IsNullOrEmpty(BinaryLocation)) options.BinaryLocation = BinaryLocation;
            options.AddArguments("--no-sandbox");
            options.AddArgument("--disable-notifications");//disable noti
            options.AddArgument("--disable-web-security");
            options.AddArgument("--disable-translate");//disable ask for translate
            options.AddArgument("--disable-blink-features");
            options.AddArgument("--disable-blink-features=AutomationControlled");
            options.AddArgument("--disable-popup-blocking");//disable ask permision for clipboard,....
            options.AddArgument("--disable-infobars");//remove 'Chrome is being controlled by.....'
            options.AddArgument("--ignore-certificate-errors");//ignore ssl error
            options.AddArgument("--allow-running-insecure-content");
            options.AddAdditionalOption("useAutomationExtension", false);
            options.AddExcludedArgument("enable-automation");

            //disable ask password
            options.AddUserProfilePreference("credentials_enable_service", false);
            options.AddUserProfilePreference("profile.password_manager_enabled", false);

            return options;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="chromeOptions"></param>
        /// <param name="chromeDriverService"></param>
        /// <returns></returns>
        public virtual bool OpenChrome(ChromeOptions chromeOptions, ChromeDriverService chromeDriverService)
        {
            if (!IsOpenChrome)
            {
                if (chromeOptions is null) throw new ArgumentNullException(nameof(chromeOptions));
                if (chromeDriverService is null) throw new ArgumentNullException(nameof(chromeDriverService));
                try
                {
                    ChromeDriver = new ChromeDriver(chromeDriverService, chromeOptions, CommandTimeout);
                    _service = chromeDriverService;
                }
                finally
                {
                    StateChange?.Invoke(IsOpenChrome);
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="remoteChromeProcess"></param>
        /// <param name="chromeDriverService"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public virtual async Task<bool> OpenChromeConnectExistedDebugAsync(
            IControlChromeProcess remoteChromeProcess,
            ChromeDriverService chromeDriverService,
            CancellationToken cancellationToken = default
            )
        {
            if (!IsOpenChrome)
            {
                if (remoteChromeProcess is null)
                    throw new ArgumentNullException(nameof(remoteChromeProcess));
                if (chromeDriverService is null)
                    throw new ArgumentNullException(nameof(chromeDriverService));

                if (!await remoteChromeProcess.GetIsOpenChromeAsync(cancellationToken))
                    await remoteChromeProcess.OpenChromeAsync(null, cancellationToken);

                ChromeOptions chromeOptions = await remoteChromeProcess.GetChromeOptionsAsync(cancellationToken);
                if (chromeOptions is null)
                    throw new InvalidOperationException($"{typeof(IControlChromeProcess).FullName}.{nameof(IControlChromeProcess.GetChromeOptionsAsync)} return null");

                try
                {
                    ChromeDriver = new ChromeDriver(chromeDriverService, chromeOptions, CommandTimeout);
                    _remoteChromeProcess = remoteChromeProcess;
                    _service = chromeDriverService;
                }
                finally
                {
                    StateChange?.Invoke(IsOpenChrome);
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="Arguments"></param>
        /// <param name="ChromePath"></param>
        /// <returns>
        /// The started Chrome process, or null if Chrome is already open.
        /// The caller owns the returned <see cref="Process"/> and is responsible for disposing it;
        /// this class never disposes it (it only stops tracking it when Chrome exits or is closed).
        /// </returns>
        public virtual Process? OpenChromeWithoutSelenium(string Arguments, string? ChromePath = null)
        {
            if (!IsOpenChrome)
            {
                Process process = new Process();
                if (!File.Exists(ChromePath)) ChromePath = ChromeDriverUpdater.GetChromePath();
                process.StartInfo.FileName = ChromePath!;
                process.StartInfo.WorkingDirectory = new FileInfo(process.StartInfo.FileName).Directory!.FullName;
                process.StartInfo.Arguments = Arguments;
                process.EnableRaisingEvents = true;
                process.Exited += Process_Exited;
                //hold the lock until StateChange(true) is raised so a Process_Exited firing right after Start
                //cannot detach first and raise StateChange(false) before StateChange(true)
                lock (_processLock)
                {
                    try
                    {
                        process.Start();
                    }
                    catch
                    {
                        process.Exited -= Process_Exited;
                        process.Dispose();
                        throw;
                    }
                    _process = process;
                    StateChange?.Invoke(true);
                }
                return process;
            }
            return null;
        }

        private readonly object _processLock = new object();

        /// <summary>
        /// Atomically detach the current process (stop tracking it). The process itself is owned by
        /// whoever received it from <see cref="OpenChromeWithoutSelenium"/>, so it is not disposed here.
        /// </summary>
        private Process? DetachProcess(Process? expected = null)
        {
            lock (_processLock)
            {
                Process? process = _process;
                if (process is null) return null;
                if (expected is not null && !ReferenceEquals(process, expected)) return null;
                _process = null;
                process.Exited -= Process_Exited;
                return process;
            }
        }

        const int _closeWaitMilliseconds = 5000;

        /// <returns>true if <paramref name="task"/> completed within the timeout and before cancellation</returns>
        static async Task<bool> WaitTaskAsync(Task task, int milliseconds, CancellationToken cancellationToken)
        {
            if (task.IsCompleted) return true;
            using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            Task delay = Task.Delay(milliseconds, cts.Token);
            Task done = await Task.WhenAny(task, delay).ConfigureAwait(false);
            cts.Cancel();
            return done == task;
        }

        private void Process_Exited(object? sender, EventArgs e)
        {
            //CloseChromeAsync may already have detached this process; do not dispose: the caller of OpenChromeWithoutSelenium owns it
            Process? process = DetachProcess(sender as Process);
            if (process is null) return;
            StateChange?.Invoke(IsOpenChrome);
        }

        /// <summary>
        /// Yêu cầu đóng "mềm" các cửa sổ của tiến trình Chrome đang chạy.
        /// Mặc định (cross-platform): kill tiến trình. Bản Windows (WindowsChromeProfile)
        /// override để gửi WM_CLOSE cho từng cửa sổ.
        /// </summary>
        /// <param name="process"></param>
        protected virtual void RequestCloseProcessWindows(Process process)
        {
            try { process.Kill(); } catch { }
        }

        /// <summary>
        ///
        /// </summary>
        /// <returns></returns>
        public virtual async Task CloseChromeAsync(CancellationToken cancellationToken = default)
        {
            if (IsOpenChrome)
            {
                Process? process = DetachProcess();
                //raise StateChange exactly once: only if this call actually closed something
                //(Process_Exited raises it itself when it wins the detach race)
                bool raiseStateChange = false;
                try
                {
                    if (process is not null)
                    {
                        raiseStateChange = true;
                        //not disposed here: the caller of OpenChromeWithoutSelenium owns the process
                        TaskCompletionSource<object?> exited = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
                        EventHandler onExited = (s, e) => exited.TrySetResult(null);
                        process.Exited += onExited;
                        try
                        {
                            if (!IsProcessAlive(process)) exited.TrySetResult(null);
                            if (!exited.Task.IsCompleted)
                            {
                                //soft close first, kill if it does not exit within 5s (or on cancel)
                                try { RequestCloseProcessWindows(process); } catch { }
                                if (!await WaitTaskAsync(exited.Task, _closeWaitMilliseconds, cancellationToken).ConfigureAwait(false))
                                {
                                    try { process.Kill(); } catch { }
                                    //bounded wait after kill: Kill may fail (access denied...) and the process may never exit
                                    if (!await WaitTaskAsync(exited.Task, _closeWaitMilliseconds, cancellationToken).ConfigureAwait(false))
                                        cancellationToken.ThrowIfCancellationRequested();//otherwise give up waiting silently
                                }
                            }
                        }
                        finally
                        {
                            process.Exited -= onExited;
                        }
                    }
                    else
                    {
                        raiseStateChange = ChromeDriver is not null || _service is not null || _remoteChromeProcess is not null;
                        if (ChromeDriver is not null)
                        {
                            try
                            {
                                var handlers = ChromeDriver.WindowHandles;
                                foreach (var item in handlers)
                                {
                                    ChromeDriver.SwitchTo().Window(item);
                                    ChromeDriver.Close();
                                }
                            }
                            catch (Exception) { }
                        }
                        ChromeDriver?.Quit();
                        ChromeDriver = null;
                        _service?.Dispose();
                        _service = null;
                        Task? task = _remoteChromeProcess?.CloseChromeAsync(cancellationToken);
                        if (task is not null) await task;
                        _remoteChromeProcess = null;
                    }
                }
                finally
                {
                    if (raiseStateChange) StateChange?.Invoke(IsOpenChrome);
                }
            }
        }


        /// <summary>
        /// 
        /// </summary>
        protected static readonly Random rd = new Random();
        //Random is not thread-safe and rd is shared by every profile running in parallel
        static int NextRandom(int min, int max)
        {
            lock (rd) return rd.Next(min, max);
        }
        /// <summary>
        /// 
        /// </summary>
        public virtual void Delay(int min, int max, CancellationToken cancellationToken = default)
        {
            Delay(NextRandom(min, max), cancellationToken);
        }
        /// <summary>
        /// 
        /// </summary>
        public virtual void Delay(int time, CancellationToken cancellationToken = default)
        {
            DelayAsync(time, cancellationToken).ConfigureAwait(false).GetAwaiter().GetResult();
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public virtual Task DelayAsync(int time, CancellationToken cancellationToken = default)
        {
            return Task.Delay(time, cancellationToken);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public virtual Task DelayAsync(int min, int max, CancellationToken cancellationToken = default)
        {
            return DelayAsync(NextRandom(min, max), cancellationToken);
        }



        /// <summary>
        /// 
        /// </summary>
        /// <param name="by"></param>
        /// <returns></returns>
        public virtual ReadOnlyCollection<IWebElement> FindElements(By by)
        {
            if (ChromeDriver is null) throw new InvalidOperationException($"{nameof(ChromeDriver)} is null, need start chrome first");
            return ChromeDriver.FindElements(by);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="cssSelector"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public virtual ReadOnlyCollection<IWebElement> FindElements(string cssSelector)
        {
            if (ChromeDriver is null) throw new InvalidOperationException($"{nameof(ChromeDriver)} is null, need start chrome first");
            return ChromeDriver.FindElements(cssSelector);
        }



        /// <summary>
        /// 
        /// </summary>
        /// <param name="webElement"></param>
        /// <returns></returns>
        public virtual FrameSwitch FrameSwitch(IWebElement webElement) => new FrameSwitch(ChromeDriver!, webElement);
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public virtual TabSwitch TabSwitchFromUrl(string url, bool isCloseOnDispose = true) => TabSwitch.FromUrl(ChromeDriver!, url, isCloseOnDispose);
        /// <summary>
        /// 
        /// </summary>
        /// <param name="tabId"></param>
        /// <param name="isCloseOnDispose"></param>
        /// <returns></returns>
        public virtual TabSwitch TabSwitchFromExistTab(string tabId, bool isCloseOnDispose = true) => TabSwitch.FromExistTab(ChromeDriver!, tabId, isCloseOnDispose);
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public virtual WaitHelper WaitHelper(CancellationToken cancellationToken) => new WaitHelper(this, cancellationToken);

        /// <summary>
        /// 
        /// </summary>
        public virtual void InitUndectedChromeDriver()
        {
            if (ChromeDriver is null) throw new InvalidOperationException($"{nameof(ChromeDriver)} is null, need start chrome first");

            var parameters = new Dictionary<string, object?>
            {
                ["source"] = "Object.defineProperty(navigator, 'webdriver', { get: () => undefined })"
            };
            this.ChromeDriver.ExecuteCdpCommand("Page.addScriptToEvaluateOnNewDocument", parameters);

            parameters = new Dictionary<string, object?>
            {
                ["source"] = @"
let objectToInspect = window;
let result = [];
while(objectToInspect !== null){ 
    result = result.concat(Object.getOwnPropertyNames(objectToInspect));
    objectToInspect = Object.getPrototypeOf(objectToInspect); 
}
result.forEach(p => p.match(/.+_.+_(Array|Promise|Symbol)/ig) && delete window[p] && console.log('removed',p))"
            };
            this.ChromeDriver.ExecuteCdpCommand("Page.addScriptToEvaluateOnNewDocument", parameters);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static int GetFreePort()
        {
            //let the OS pick a free port instead of guessing in a loop
            System.Net.Sockets.TcpListener listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                return ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            finally
            {
                listener.Stop();
            }
        }
    }
}