using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.ServiceProcess;
using System.Configuration;
using ITE2ToolLib.Models;

namespace ITE2ToolLib.Managers
{
    /// <summary>
    /// Windows 服務管理器，提供服務的查詢、啟動、停止、重啟及備份功能
    /// </summary>
    public class ServiceManager
    {
        private static readonly string[] ServicePrefixes = LoadServicePrefixes();

        /// <summary>
        /// 從 App.config 載入服務名稱前綴
        /// </summary>
        private static string[] LoadServicePrefixes()
        {
            try
            {
                string prefixesConfig = ConfigurationManager.AppSettings["ServicePrefixes"];
                if (string.IsNullOrWhiteSpace(prefixesConfig))
                {
                    // 如果配置檔沒有設定，使用預設值
                    return new[] { "ite2", "mailSender" };
                }
                return prefixesConfig.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadServicePrefixes 失敗，使用預設值: {ex.Message}");
                return new[] { "ite2", "mailSender" };
            }
        }

        /// <summary>
        /// 檢查服務名稱或顯示名稱是否符合任一前綴
        /// </summary>
        private static bool IsMatchingService(ServiceController svc)
        {
            return ServicePrefixes.Any(prefix =>
                svc.ServiceName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                svc.DisplayName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// 載入所有 ITE2 相關服務（ServiceName 或 DisplayName 以 ite2 或 mailSender 開頭）
        /// </summary>
        /// <returns>服務資訊清單</returns>
        public List<ServiceInfo> LoadIte2Services()
        {
            try
            {
                // 1. 取得所有服務並轉為 LINQ 查詢 (Cast 是因為舊版的 ServiceController 不直接支援 LINQ)
                return ServiceController.GetServices()
                    .Where(IsMatchingService)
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

        /// <summary>
        /// 啟動指定的 Windows 服務
        /// </summary>
        /// <param name="serviceName">服務名稱</param>
        /// <param name="timeoutSeconds">等待啟動完成的逾時秒數，預設 30 秒</param>
        /// <returns>啟動成功回傳 true，否則回傳 false</returns>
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

        /// <summary>
        /// 停止指定的 Windows 服務
        /// </summary>
        /// <param name="serviceName">服務名稱</param>
        /// <param name="timeoutSeconds">等待停止完成的逾時秒數，預設 30 秒</param>
        /// <returns>停止成功回傳 true，否則回傳 false</returns>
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

        /// <summary>
        /// 重新啟動指定的 Windows 服務（先停止再啟動，含重試機制）
        /// </summary>
        /// <param name="serviceName">服務名稱</param>
        /// <param name="maxRetry">啟動失敗時的最大重試次數，預設 10 次</param>
        /// <param name="retryIntervalMs">每次重試的間隔毫秒數，預設 1000 毫秒</param>
        /// <returns>重啟成功回傳 true，否則回傳 false</returns>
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

        /// <summary>
        /// 設定服務的啟動類型（透過 WMI）
        /// </summary>
        /// <param name="serviceName">服務名稱</param>
        /// <param name="startType">啟動類型：Auto（自動）、Manual（手動）、Disabled（停用）</param>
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

        /// <summary>
        /// 備份服務的安裝資料夾到指定目錄
        /// </summary>
        /// <param name="services">要備份的服務清單</param>
        /// <param name="backupRoot">備份目的地根目錄</param>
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
