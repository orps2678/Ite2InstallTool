using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Web.Administration;
using ITE2ToolLib.Models;

namespace ITE2ToolLib.Managers
{
    public class IisManager
    {
        // 實例方法：因為這些方法通常需要保持狀態或作為服務注入
        public List<IisInfo> LoadIisInfo()
        {
            var list = new List<IisInfo>();
            try
            {
                using (var mgr = new ServerManager())
                {
                    foreach (var site in mgr.Sites)
                    {
                        string bindings = string.Join("; ", site.Bindings.Select(b => b.BindingInformation + " [" + b.Protocol + "]"));
                        // 安全取得根應用程式的路徑
                        var rootApp = site.Applications.FirstOrDefault(a => a.Path == "/");
                        string sitePath = rootApp?.VirtualDirectories.FirstOrDefault()?.PhysicalPath;
                        string siteVersion = GetDirectoryMainDllVersion(sitePath, site.Name);
                        list.Add(new IisInfo
                        {
                            Type = "Site",
                            Name = site.Name,
                            Status = site.State.ToString(),
                            Binding = bindings,
                            AppPool = rootApp?.ApplicationPoolName,
                            PhysicalPath = sitePath ?? "-",
                            Version = siteVersion
                        });
                        foreach (var app in site.Applications)
                        {
                            if (app.Path == "/") continue;
                            string appPath = app.VirtualDirectories.FirstOrDefault()?.PhysicalPath;
                            string appVersion = GetDirectoryMainDllVersion(appPath, app.ApplicationPoolName ?? app.Path.TrimStart('/'));
                            list.Add(new IisInfo
                            {
                                Type = "App",
                                Name = site.Name + app.Path,
                                Status = "-",
                                Binding = "-",
                                AppPool = app.ApplicationPoolName,
                                PhysicalPath = appPath ?? "-",
                                Version = appVersion
                            });
                        }
                    }
                    foreach (var pool in mgr.ApplicationPools)
                    {
                        list.Add(new IisInfo
                        {
                            Type = "AppPool",
                            Name = pool.Name,
                            Status = pool.State.ToString(),
                            Binding = "-",
                            AppPool = pool.Name,
                            PhysicalPath = "-",
                            Version = "-"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadIisInfo failed: {ex.Message}");
                list.Add(new IisInfo { Type = "Error", Name = "IIS 未安裝或無法連接", Status = ex.Message, Binding = "-", AppPool = "-", PhysicalPath = "-", Version = "-" });
            }
            return list;
        }

        public List<IisInfo> LoadSitesInfo()
        {
            var list = new List<IisInfo>();
            try
            {
                using (var mgr = new ServerManager())
                {
                    foreach (var site in mgr.Sites)
                    {
                        string bindings = string.Join("; ", site.Bindings.Select(b => b.BindingInformation + " [" + b.Protocol + "]"));
                        // 安全取得根應用程式的路徑
                        var rootApp = site.Applications.FirstOrDefault(a => a.Path == "/");
                        string sitePath = rootApp?.VirtualDirectories.FirstOrDefault()?.PhysicalPath;
                        string siteVersion = GetDirectoryMainDllVersion(sitePath, site.Name);
                        list.Add(new IisInfo
                        {
                            Type = "Site",
                            Name = site.Name,
                            Status = site.State.ToString(),
                            Binding = bindings,
                            AppPool = rootApp?.ApplicationPoolName,
                            PhysicalPath = sitePath ?? "-",
                            Version = siteVersion
                        });
                        foreach (var app in site.Applications)
                        {
                            if (app.Path == "/") continue;
                            string appPath = app.VirtualDirectories.FirstOrDefault()?.PhysicalPath;
                            string appVersion = GetDirectoryMainDllVersion(appPath, app.ApplicationPoolName ?? app.Path.TrimStart('/'));
                            list.Add(new IisInfo
                            {
                                Type = "App",
                                Name = site.Name + app.Path,
                                Status = "-",
                                Binding = "-",
                                AppPool = app.ApplicationPoolName,
                                PhysicalPath = appPath ?? "-",
                                Version = appVersion
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadSitesInfo failed: {ex.Message}");
                list.Add(new IisInfo { Type = "Error", Name = "IIS 未安裝或無法連接", Status = ex.Message, Binding = "-", AppPool = "-", PhysicalPath = "-", Version = "-" });
            }
            return list;
        }

        public List<IisInfo> LoadAppPoolsInfo()
        {
            var list = new List<IisInfo>();
            try
            {
                using (var mgr = new ServerManager())
                {
                    foreach (var pool in mgr.ApplicationPools)
                    {
                        list.Add(new IisInfo
                        {
                            Type = "AppPool",
                            Name = pool.Name,
                            Status = pool.State.ToString(),
                            Binding = "-",
                            AppPool = pool.Name,
                            PhysicalPath = "-",
                            Version = "-"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadAppPoolsInfo failed: {ex.Message}");
                list.Add(new IisInfo { Type = "Error", Name = "IIS 未安裝或無法連接", Status = ex.Message, Binding = "-", AppPool = "-", PhysicalPath = "-", Version = "-" });
            }
            return list;
        }

        public static void StartSite(string siteName)
        {
            using (var mgr = new ServerManager())
            {
                var site = mgr.Sites[siteName];
                if (site != null && site.State != ObjectState.Started)
                    site.Start();
            }
        }

        public static void StopSite(string siteName)
        {
            using (var mgr = new ServerManager())
            {
                var site = mgr.Sites[siteName];
                if (site != null && site.State != ObjectState.Stopped)
                    site.Stop();
            }
        }

        public static bool RestartSite(string siteName, int maxRetry = 10, int retryIntervalMs = 1000)
        {
            try
            {
                using (var mgr = new ServerManager())
                {
                    var site = mgr.Sites[siteName];
                    if (site == null)
                    {
                        Debug.WriteLine($"RestartSite: Site '{siteName}' not found");
                        return false;
                    }

                    StopSiteAndWait(site, siteName);
                    return TryStartSiteWithRetry(site, siteName, maxRetry, retryIntervalMs);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RestartSite failed for '{siteName}': {ex.Message}");
                return false;
            }
        }

        private static void StopSiteAndWait(Site site, string siteName, int timeoutSeconds = 30)
        {
            if (site.State == ObjectState.Stopped)
                return;

            site.Stop();
            bool stopped = WaitForSiteState(site, ObjectState.Stopped, timeoutSeconds);
            if (!stopped)
            {
                Debug.WriteLine($"RestartSite: Failed to stop site '{siteName}' within timeout");
            }
        }

        private static bool TryStartSiteWithRetry(Site site, string siteName, int maxRetry, int retryIntervalMs)
        {
            for (int retry = 0; retry < maxRetry; retry++)
            {
                if (TryStartSiteOnce(site, siteName, retry))
                    return true;

                System.Threading.Thread.Sleep(retryIntervalMs);
                if (site.State == ObjectState.Started)
                    return true;
            }
            return false;
        }

        private static bool TryStartSiteOnce(Site site, string siteName, int retryCount)
        {
            try
            {
                if (site.State != ObjectState.Started)
                {
                    site.Start();
                }
                return WaitForSiteState(site, ObjectState.Started, 30);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RestartSite retry {retryCount} failed for '{siteName}': {ex.Message}");
                return false;
            }
        }

        private static bool WaitForSiteState(Site site, ObjectState targetState, int timeoutSeconds)
        {
            for (int waited = 0; waited < timeoutSeconds && site.State != targetState; waited++)
            {
                System.Threading.Thread.Sleep(1000);
            }
            return site.State == targetState;
        }

        public static void StartAppPool(string poolName)
        {
            using (var mgr = new ServerManager())
            {
                var pool = mgr.ApplicationPools[poolName];
                if (pool != null && pool.State != ObjectState.Started)
                    pool.Start();
            }
        }

        public static void StopAppPool(string poolName)
        {
            using (var mgr = new ServerManager())
            {
                var pool = mgr.ApplicationPools[poolName];
                if (pool != null && pool.State != ObjectState.Stopped)
                    pool.Stop();
            }
        }

        public void BackupIISFolders(List<IisInfo> items, string backupRoot)
        {
            foreach (var item in items)
            {
                string srcPath = item.PhysicalPath;
                if (string.IsNullOrWhiteSpace(srcPath) || !Directory.Exists(srcPath)) continue;
                string dateTag = DateTime.Now.ToString("yyyyMMdd");
                string baseName = item.Name + "_bak" + dateTag;
                string destFolder = Path.Combine(backupRoot, baseName);
                int idx = 1;
                while (Directory.Exists(destFolder))
                {
                    destFolder = Path.Combine(backupRoot, baseName + "_" + idx);
                    idx++;
                }
                CopyDirectory(srcPath, destFolder);
            }
        }

        private void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (var file in Directory.GetFiles(sourceDir))
            {
                string dest = Path.Combine(destDir, Path.GetFileName(file));
                File.Copy(file, dest, true);
            }
            foreach (var dir in Directory.GetDirectories(sourceDir))
            {
                string dest = Path.Combine(destDir, Path.GetFileName(dir));
                CopyDirectory(dir, dest);
            }
        }

        private static string GetDirectoryMainDllVersion(string path, string name = null)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return string.Empty;
            try
            {
                var dllFiles = Directory.GetFiles(path, "*.dll");
                string mainDll = null;
                if (!string.IsNullOrWhiteSpace(name))
                {
                    // 優先尋找與 name 相同名稱的 DLL
                    mainDll = dllFiles.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals(name, StringComparison.OrdinalIgnoreCase));
                    if (mainDll == null)
                    {
                        // 次選: 包含 name 字串
                        mainDll = dllFiles.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
                    }
                }
                if (mainDll == null)
                    mainDll = dllFiles.FirstOrDefault();
                if (mainDll == null)
                    mainDll = Directory.GetFiles(path, "*.exe").FirstOrDefault();
                if (mainDll != null)
                {
                    var ver = FileVersionInfo.GetVersionInfo(mainDll);
                    return ver.FileVersion;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetDirectoryMainDllVersion failed for path '{path}': {ex.Message}");
            }
            return string.Empty;
        }
    }
}
