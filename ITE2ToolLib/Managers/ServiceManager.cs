using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.ServiceProcess;
using System.Xml.Schema;
using ITE2ToolLib.Models;

namespace ITE2ToolLib.Managers
{
    public class ServiceManager
    {
        public List<ServiceInfo> LoadIte2Services()
        {
            try
            {
                // 1. 取得所有服務並轉為 LINQ 查詢 (Cast 是因為舊版的 ServiceController 不直接支援 LINQ)
                return ServiceController.GetServices()
                    .Where(svc => 
                        svc.ServiceName.StartsWith("ite2", StringComparison.OrdinalIgnoreCase) ||
                        svc.DisplayName.StartsWith("ite2", StringComparison.OrdinalIgnoreCase) ||
                        svc.ServiceName.StartsWith("mailSender", StringComparison.OrdinalIgnoreCase))
                    .Select(svc => 
                    {
                        // 2. 加工：在這裡執行原本迴圈內的邏輯
                        string path = GetServiceExecutablePath(svc.ServiceName);
                        ServiceStartType startType = ParseServiceStartType(GetServiceStartType(svc.ServiceName));
                        string version = string.Empty;
                        DateTime? lastWrite = null;

                        if (!string.IsNullOrEmpty(path) && File.Exists(path))
                        {
                            try
                            {
                                var verInfo = FileVersionInfo.GetVersionInfo(path);
                                version = verInfo.FileVersion;
                                lastWrite = File.GetLastWriteTime(path);
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"Failed to get version info for {path}: {ex.Message}");
                            }
                        }

                        // 3. 輸出：建立新的 ServiceInfo 物件
                        return new ServiceInfo
                        {
                            ServiceName = svc.ServiceName,
                            Status = svc.Status.ToString(),
                            InstallPath = path,
                            StartType = startType,
                            Version = version,
                            LastWriteTime = lastWrite
                        };
                    })
                    .ToList(); // 4. 最後結合成 List
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadIte2Services failed: {ex.Message}");
                return new List<ServiceInfo>();
            }
        }

        public static bool StartService(string serviceName, int timeoutSeconds = 30)
        {
            try
            {
                using (var controller = new ServiceController(serviceName))
                {
                    if (controller.Status != ServiceControllerStatus.Running)
                    {
                        controller.Start();
                        controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(timeoutSeconds));
                    }
                }
                return true;
            }
            catch (System.ServiceProcess.TimeoutException ex)
            {
                Debug.WriteLine($"StartService timeout: {serviceName} - {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"StartService failed: {serviceName} - {ex.Message}");
                return false;
            }
        }

        public static bool StopService(string serviceName, int timeoutSeconds = 30)
        {
            try
            {
                using (var controller = new ServiceController(serviceName))
                {
                    if (controller.Status != ServiceControllerStatus.Stopped)
                    {
                        controller.Stop();
                        controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(timeoutSeconds));
                    }
                }
                return true;
            }
            catch (System.ServiceProcess.TimeoutException ex)
            {
                Debug.WriteLine($"StopService timeout: {serviceName} - {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"StopService failed: {serviceName} - {ex.Message}");
                return false;
            }
        }

        public static bool RestartService(string serviceName, int maxRetry = 10, int retryIntervalMs = 1000)
        {
            try
            {
                using (var controller = new ServiceController(serviceName))
                {
                    if (controller.Status != ServiceControllerStatus.Stopped)
                    {
                        try
                        {
                            controller.Stop();
                            controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                        }
                        catch (Exception exStop)
                        {
                            Debug.WriteLine($"Stop phase failed before restart: {serviceName} - {exStop.Message}");
                        }
                    }
                    int retry = 0;
                    while (retry < maxRetry)
                    {
                        try
                        {
                            controller.Start();
                            controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
                            return true;
                        }
                        catch (Exception exStart)
                        {
                            Debug.WriteLine($"Retry {retry} start failed: {serviceName} - {exStart.Message}");
                            System.Threading.Thread.Sleep(retryIntervalMs);
                            controller.Refresh();
                            if (controller.Status == ServiceControllerStatus.Running)
                                return true;
                            retry++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RestartService outer failed: {serviceName} - {ex.Message}");
            }
            return false;
        }

        public static void SetServiceStartType(string serviceName, ServiceStartType startType)
        {
            string wmiType = "Manual";
            switch (startType)
            {
                case ServiceStartType.Auto:
                    wmiType = "Automatic";
                    break;
                case ServiceStartType.Manual:
                    wmiType = "Manual";
                    break;
                case ServiceStartType.Disabled:
                    wmiType = "Disabled";
                    break;
            }
            // 轉義單引號以防止 WMI 查詢注入
            string escapedName = serviceName.Replace("'", "\\'");
            using (var service = new ManagementObject($"Win32_Service.Name='{escapedName}'"))
            {
                var inParams = service.GetMethodParameters("ChangeStartMode");
                inParams["StartMode"] = wmiType;
                service.InvokeMethod("ChangeStartMode", inParams, null);
            }
        }

        public void BackupServiceFolders(List<ServiceInfo> services, string backupRoot)
        {
            foreach (var svc in services)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(svc.InstallPath) || !Directory.Exists(Path.GetDirectoryName(svc.InstallPath)))
                        continue;
                    string srcFolder = Path.GetDirectoryName(svc.InstallPath);
                    string dateTag = DateTime.Now.ToString("yyyyMMdd");
                    string baseName = Path.GetFileName(srcFolder) + "_bak" + dateTag;
                    string destFolder = Path.Combine(backupRoot, baseName);
                    int idx = 1;
                    while (Directory.Exists(destFolder))
                    {
                        destFolder = Path.Combine(backupRoot, baseName + "_" + idx);
                        idx++;
                    }
                    CopyDirectory(srcFolder, destFolder);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"BackupServiceFolders failed for {svc.ServiceName}: {ex.Message}");
                }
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

        private static string GetServiceExecutablePath(string serviceName)
        {
            try
            {
                // 轉義單引號以防止 WMI 查詢注入
                string escapedName = serviceName.Replace("'", "\\'");
                using (var searcher = new ManagementObjectSearcher($"SELECT PathName FROM Win32_Service WHERE Name='{escapedName}'"))
                using (var results = searcher.Get())
                {
                    // WMI 查詢 Name 是唯一鍵，最多只會有一筆結果
                    var obj = results.Cast<ManagementObject>().FirstOrDefault();
                    if (obj == null) return string.Empty;

                    using (obj)
                    {
                        var path = obj["PathName"]?.ToString();
                        if (string.IsNullOrEmpty(path)) return string.Empty;

                        int exeIndex = path.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                        if (exeIndex > 0)
                        {
                            return path.Substring(0, exeIndex + 4).Trim('"');
                        }
                        return path.Trim('"');
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetServiceExecutablePath failed for {serviceName}: {ex.Message}");
            }
            return string.Empty;
        }

        private static string GetServiceStartType(string serviceName)
        {
            try
            {
                // 轉義單引號以防止 WMI 查詢注入
                string escapedName = serviceName.Replace("'", "\\'");
                using (var searcher = new ManagementObjectSearcher($"SELECT StartMode FROM Win32_Service WHERE Name='{escapedName}'"))
                using (var results = searcher.Get())
                {
                    // WMI 查詢 Name 是唯一鍵，最多只會有一筆結果
                    var obj = results.Cast<ManagementObject>().FirstOrDefault();
                    if (obj == null) return string.Empty;

                    using (obj)
                    {
                        return obj["StartMode"]?.ToString() ?? string.Empty;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetServiceStartType failed for {serviceName}: {ex.Message}");
            }
            return string.Empty;
        }

        private static ServiceStartType ParseServiceStartType(string startType)
        {
            if (string.Equals(startType, "Auto", StringComparison.OrdinalIgnoreCase) || string.Equals(startType, "Automatic", StringComparison.OrdinalIgnoreCase))
                return ServiceStartType.Auto;
            if (string.Equals(startType, "Manual", StringComparison.OrdinalIgnoreCase))
                return ServiceStartType.Manual;
            if (string.Equals(startType, "Disabled", StringComparison.OrdinalIgnoreCase))
                return ServiceStartType.Disabled;
            return ServiceStartType.Manual;
        }
    }
}
