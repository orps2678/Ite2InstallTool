using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Web.Administration;
using Ite2InstallTool;

namespace Ite2InstallTool
{
    public class IISManager
    {
        public List<IISInfo> LoadIISInfo()
        {
            var list = new List<IISInfo>();
            using (var mgr = new ServerManager())
            {
                foreach (var site in mgr?.Sites)
                {
                    string bindings = string.Join("; ", site.Bindings.Select(b => b.BindingInformation + " [" + b.Protocol + "]"));
                    string sitePath = site.Applications[0]?.VirtualDirectories[0]?.PhysicalPath;
                    string siteVersion = GetDirectoryMainDllVersion(sitePath, site.Name);
                    list.Add(new IISInfo
                    {
                        Type = "Site",
                        Name = site.Name,
                        Status = site.State.ToString(),
                        Binding = bindings,
                        AppPool = site.Applications[0]?.ApplicationPoolName,
                        PhysicalPath = sitePath,
                        Version = siteVersion
                    });
                    foreach (var app in site.Applications)
                    {
                        if (app.Path == "/") continue;
                        string appPath = app.VirtualDirectories[0]?.PhysicalPath;
                        string appVersion = GetDirectoryMainDllVersion(appPath, app.ApplicationPoolName ?? app.Path.TrimStart('/'));
                        list.Add(new IISInfo
                        {
                            Type = "App",
                            Name = site.Name + app.Path,
                            Status = "-",
                            Binding = "-",
                            AppPool = app.ApplicationPoolName,
                            PhysicalPath = appPath,
                            Version = appVersion
                        });
                    }
                }
                foreach (var pool in mgr.ApplicationPools)
                {
                    list.Add(new IISInfo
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
            return list;
        }

        public List<IISInfo> LoadSitesInfo()
        {
            var list = new List<IISInfo>();
            try
            {
                using (var mgr = new ServerManager())
                {
                    foreach (var site in mgr?.Sites)
                    {
                        string bindings = string.Join("; ", site.Bindings.Select(b => b.BindingInformation + " [" + b.Protocol + "]"));
                        string sitePath = site.Applications[0]?.VirtualDirectories[0]?.PhysicalPath;
                        string siteVersion = GetDirectoryMainDllVersion(sitePath, site.Name);
                        list.Add(new IISInfo
                        {
                            Type = "Site",
                            Name = site.Name,
                            Status = site.State.ToString(),
                            Binding = bindings,
                            AppPool = site.Applications[0]?.ApplicationPoolName,
                            PhysicalPath = sitePath,
                            Version = siteVersion
                        });
                        foreach (var app in site.Applications)
                        {
                            if (app.Path == "/") continue;
                            string appPath = app.VirtualDirectories[0]?.PhysicalPath;
                            string appVersion = GetDirectoryMainDllVersion(appPath, app.ApplicationPoolName ?? app.Path.TrimStart('/'));
                            list.Add(new IISInfo
                            {
                                Type = "App",
                                Name = site.Name + app.Path,
                                Status = "-",
                                Binding = "-",
                                AppPool = app.ApplicationPoolName,
                                PhysicalPath = appPath,
                                Version = appVersion
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                list.Add(new IISInfo { Type = "Error", Name = "IIS 未安裝或無法存取", Status = ex.Message, Binding = "-", AppPool = "-", PhysicalPath = "-", Version = "-" });
            }
            return list;
        }

        public List<IISInfo> LoadAppPoolsInfo()
        {
            var list = new List<IISInfo>();
            try
            {
                using (var mgr = new ServerManager())
                {
                    foreach (var pool in mgr.ApplicationPools)
                    {
                        list.Add(new IISInfo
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
                list.Add(new IISInfo { Type = "Error", Name = "IIS 未安裝或無法存取", Status = ex.Message, Binding = "-", AppPool = "-", PhysicalPath = "-", Version = "-" });
            }
            return list;
        }

        public void StartSite(string siteName)
        {
            using (var mgr = new ServerManager())
            {
                var site = mgr.Sites[siteName];
                if (site != null && site.State != ObjectState.Started)
                    site.Start();
            }
        }

        public void StopSite(string siteName)
        {
            using (var mgr = new ServerManager())
            {
                var site = mgr.Sites[siteName];
                if (site != null && site.State != ObjectState.Stopped)
                    site.Stop();
            }
        }

        public bool RestartSite(string siteName, int maxRetry = 10, int retryIntervalMs = 1000)
        {
            using (var mgr = new ServerManager())
            {
                var site = mgr.Sites[siteName];
                if (site == null) return false;
                // Stop if not stopped
                if (site.State != ObjectState.Stopped)
                {
                    site.Stop();
                    int stopWait = 0;
                    while (site.State != ObjectState.Stopped && stopWait < 30)
                    {
                        System.Threading.Thread.Sleep(1000);
                        site = mgr.Sites[siteName];
                        stopWait++;
                    }
                }
                // Try start with retry
                int retry = 0;
                while (retry < maxRetry)
                {
                    try
                    {
                        site.Start();
                        int startWait = 0;
                        while (site.State != ObjectState.Started && startWait < 30)
                        {
                            System.Threading.Thread.Sleep(1000);
                            site = mgr.Sites[siteName];
                            startWait++;
                        }
                        if (site.State == ObjectState.Started)
                            return true;
                    }
                    catch { }
                    System.Threading.Thread.Sleep(retryIntervalMs);
                    site = mgr.Sites[siteName];
                    if (site.State == ObjectState.Started)
                        return true;
                    retry++;
                }
                return false;
            }
        }

        public void StartAppPool(string poolName)
        {
            using (var mgr = new ServerManager())
            {
                var pool = mgr.ApplicationPools[poolName];
                if (pool != null && pool.State != ObjectState.Started)
                    pool.Start();
            }
        }

        public void StopAppPool(string poolName)
        {
            using (var mgr = new ServerManager())
            {
                var pool = mgr.ApplicationPools[poolName];
                if (pool != null && pool.State != ObjectState.Stopped)
                    pool.Stop();
            }
        }

        public void BackupIISFolders(List<IISInfo> items, string backupRoot)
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

        private string GetDirectoryMainDllVersion(string path, string name = null)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return string.Empty;
            try
            {
                var dllFiles = Directory.GetFiles(path, "*.dll");
                string mainDll = null;
                if (!string.IsNullOrWhiteSpace(name))
                {
                    // 優先尋找與 name 相同或類似的 DLL
                    mainDll = dllFiles.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals(name, StringComparison.OrdinalIgnoreCase));
                    if (mainDll == null)
                    {
                        // 類似: 包含 name 字串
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
            catch { }
            return string.Empty;
        }
    }
}
