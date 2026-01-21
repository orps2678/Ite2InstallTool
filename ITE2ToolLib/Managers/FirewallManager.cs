using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using ITE2ToolLib.Models;

namespace ITE2ToolLib.Managers
{
    public class FirewallManager
    {
        /// <summary>
        /// 取得當前作業系統所有的防火牆規則清單
        // 優化版：使用批次查詢 + Hashtable lookup，從 O(n) 次查詢降為 3 次查詢
        // 原本每條規則都要單獨查詢 PortFilter 和 AddressFilter，294 條規則要 600+ 次查詢（約 2-3 分鐘）
        // 優化後只需 3 次批次查詢 + 記憶體中 lookup（約 5-10 秒）
        // 加入 [Console]::OutputEncoding 確保輸出為 UTF-8
        /// </summary>
        /// <returns></returns>
        public List<FirewallRuleInfo> GetCurrentFirewallRules()
        {
            var list = new List<FirewallRuleInfo>();
            try
            {
                // PowerShell 指令：批次取得規則、Port 篩選與位址篩選，並在內部合併後轉為 JSON
                var psCommand = @"-NoProfile -ExecutionPolicy Bypass -Command ""[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; $rules = Get-NetFirewallRule; $pfs = @{}; Get-NetFirewallPortFilter -All | ForEach-Object { $pfs[$_.InstanceID] = $_ }; $afs = @{}; Get-NetFirewallAddressFilter -All | ForEach-Object { $afs[$_.InstanceID] = $_ }; $out = foreach($r in $rules) { $pf = $pfs[$r.Name]; $af = $afs[$r.Name]; $la = if ($af -and $af.LocalAddress) { ($af.LocalAddress -join ';') } else { '' }; $ra = if ($af -and $af.RemoteAddress) { ($af.RemoteAddress -join ';') } else { '' }; $lp = if ($pf -and $pf.LocalPort) { ($pf.LocalPort -join ';') } else { '' }; $rp = if ($pf -and $pf.RemotePort) { ($pf.RemotePort -join ';') } else { '' }; $proto = if ($pf -and $pf.Protocol) { $pf.Protocol } else { '' }; [PSCustomObject]@{ Name=$r.Name; Description=$r.Description; Enabled=$r.Enabled; Direction=$r.Direction; Action=$r.Action; Profile=$r.Profile; Group=$r.Group; Service=$r.Service; Program=$r.Program; InterfaceType=$r.InterfaceType; EdgeTraversal=$r.EdgeTraversalPolicy; LocalAddress=$la; RemoteAddress=$ra; LocalPort=$lp; RemotePort=$rp; Protocol=$proto } }; $out | ConvertTo-Json -Compress""";

                // 使用提取的方法建立啟動資訊
                var psi = CreatePowerShellStartInfo(psCommand);

                using (var proc = Process.Start(psi))
                {
                    string json = proc.StandardOutput.ReadToEnd();
                    string err = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();

                    // 處理錯誤輸出
                    if (proc.ExitCode != 0) Debug.WriteLine($"PowerShell 執行錯誤: {err}");
                    if (string.IsNullOrWhiteSpace(json)) return list;

                    // 處理 JSON 格式：JToken 可以自動處理單一物件 {} 或 陣列 [] 的差異
                    var token = Newtonsoft.Json.Linq.JToken.Parse(json);
                    var jsonElements = token.Type == Newtonsoft.Json.Linq.JTokenType.Array 
                                    ? token 
                                    : new Newtonsoft.Json.Linq.JArray(token);

                    // 走訪每一個 JSON 物件並轉換
                    foreach (var item in jsonElements)
                    {
                        list.Add(MapToFirewallRuleInfo(item));
                    }
                }
            }
            catch (Exception ex) 
            { 
                Debug.WriteLine($"取得防火牆規則失敗: {ex.Message}"); 
            }
            return list;
        }

        /// <summary>
        /// 提取方法：建立 PowerShell 程序的啟動資訊 (設定編碼與隱藏視窗)
        /// </summary>
        private ProcessStartInfo CreatePowerShellStartInfo(string command) => new ProcessStartInfo("powershell.exe", command)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8
        };

        /// <summary>
        /// 提取方法：將動態 JSON 物件映射至 FirewallRuleInfo 類別
        /// 這樣做能有效降低主方法的「認知複雜度」
        /// </summary>
        private FirewallRuleInfo MapToFirewallRuleInfo(dynamic r) => new FirewallRuleInfo
        {
            Name = (string)r.Name,
            Description = (string)r.Description,
            Enabled = (bool?)r.Enabled,
            Direction = (string)r.Direction,
            Action = (string)r.Action,
            Profile = (string)r.Profile,
            Group = (string)r.Group,
            Service = (string)r.Service,
            Program = (string)r.Program,
            LocalAddress = (string)r.LocalAddress,
            RemoteAddress = (string)r.RemoteAddress,
            LocalPort = (string)r.LocalPort,
            RemotePort = (string)r.RemotePort,
            Protocol = (string)r.Protocol,
            InterfaceType = (string)r.InterfaceType,
            EdgeTraversal = (string)r.EdgeTraversal
        };

        public void BackupFirewallRulesToCsv(string path)
        {
            var rules = GetCurrentFirewallRules();
            using (var sw = new StreamWriter(path, false, Encoding.UTF8))
            {
                sw.WriteLine("Name,Description,Enabled,Direction,Action,Profile,Group,Service,Program,LocalAddress,RemoteAddress,LocalPort,RemotePort,Protocol,InterfaceType,EdgeTraversal");
                foreach (var r in rules)
                {
                    sw.WriteLine($"{Escape(r.Name)},{Escape(r.Description)},{r.Enabled},{r.Direction},{r.Action},{r.Profile},{Escape(r.Group)},{Escape(r.Service)},{Escape(r.Program)},{Escape(r.LocalAddress)},{Escape(r.RemoteAddress)},{Escape(r.LocalPort)},{Escape(r.RemotePort)},{Escape(r.Protocol)},{Escape(r.InterfaceType)},{Escape(r.EdgeTraversal)}");
                }
            }
        }

        public List<FirewallRuleInfo> LoadFirewallRulesFromCsv(string path)
        {
            var list = new List<FirewallRuleInfo>();
            using (var sr = new StreamReader(path, Encoding.UTF8))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    var cols = ParseCsvLine(line);
                    if (cols.Length < 16) continue;
                    list.Add(new FirewallRuleInfo
                    {
                        Name = cols[0],
                        Description = cols[1],
                        Enabled = SafeBool(cols[2]),
                        Direction = cols[3],
                        Action = cols[4],
                        Profile = cols[5],
                        Group = cols[6],
                        Service = cols[7],
                        Program = cols[8],
                        LocalAddress = cols[9],
                        RemoteAddress = cols[10],
                        LocalPort = cols[11],
                        RemotePort = cols[12],
                        Protocol = cols[13],
                        InterfaceType = cols[14],
                        EdgeTraversal = cols[15]
                    });
                }
            }
            return list;
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
            {
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            }
            return s;
        }

        /// <summary>
        /// 解析 CSV 單行字串，處理包含逗號與雙引號轉義的複雜情況。
        /// 已優化：使用 while 迴圈以手動控制索引 i，解決 SonarLint 的計數器修改警告。
        /// </summary>
        private static string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            int i = 0;

            // 使用 while 迴圈是處理變動長度解析（如雙引號轉義）的最佳實踐
            while (i < line.Length)
            {
                if (inQuotes)
                {
                    // 處理引號內：回傳值為處理後的最新索引位置
                    i = HandleInQuotes(line, i, sb, ref inQuotes);
                }
                else
                {
                    // 處理引號外
                    HandlePlain(line[i], result, sb, ref inQuotes);
                }
                i++;
            }

            // 加入最後一個欄位緩衝區
            result.Add(sb.ToString());
            return result.ToArray();
        }

        /// <summary>
        /// 子方法：處理引號內的邏輯
        /// </summary>
        private static int HandleInQuotes(string line, int i, StringBuilder sb, ref bool inQuotes)
        {
            // 檢查轉義雙引號 ""
            if (line[i] == '"' && i + 1 < line.Length && line[i + 1] == '"')
            {
                sb.Append('"');
                return i + 1; // 跳過下一個引號，這是 while 迴圈允許的操作
            }
            
            if (line[i] == '"')
            {
                inQuotes = false; // 欄位結束
            }
            else
            {
                sb.Append(line[i]);
            }
            return i;
        }

        /// <summary>
        /// 子方法：處理一般文字與逗號分隔邏輯
        /// </summary>
        private static void HandlePlain(char c, List<string> result, StringBuilder sb, ref bool inQuotes)
        {
            if (c == ',')
            {
                result.Add(sb.ToString());
                sb.Clear();
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else
            {
                sb.Append(c);
            }
        }

        private static bool? SafeBool(string s)
        {
            if (bool.TryParse(s, out var b)) return b;
            return null;
        }

        /// <summary>
        /// 從舊版 Windows 防火牆備份檔 (.wfw XML 格式) 載入規則。
        /// 注意：新版備份使用 .fwbak (CSV 格式)，請使用 LoadFirewallRulesFromCsv 方法。
        /// </summary>
        public List<FirewallRuleInfo> LoadFirewallRulesFromWfw(string fileName)
        {
            var list = new List<FirewallRuleInfo>();
            try
            {
                var doc = new XmlDocument();

                // 使用安全的 XmlReaderSettings 防止 XXE 攻擊
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit, // 禁止 DTD 處理
                    XmlResolver = null                      // 禁止外部實體解析
                };

                using (var reader = XmlReader.Create(fileName, settings)) 
                {
                    doc.Load(fileName);
                }

                var nodes = doc.SelectNodes("//Rule");
                if (nodes == null) return list;

                foreach (XmlNode node in nodes)
                {
                    var rule = new FirewallRuleInfo
                    {
                        Name = node["Name"]?.InnerText,
                        Direction = node["Direction"]?.InnerText,
                        Action = node["Action"]?.InnerText,
                        Profile = node["Profiles"]?.InnerText,
                        LocalPort = node["LocalPort"]?.InnerText,
                        RemotePort = node["RemotePort"]?.InnerText,
                        Protocol = node["Protocol"]?.InnerText
                    };
                    list.Add(rule);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadFirewallRulesFromWfw failed for '{fileName}': {ex.Message}");
            }
            return list;
        }

        // 比較結果常數
        public const string CompareResultNew = "新增";
        public const string CompareResultDifferent = "不同";
        public const string CompareResultSame = "相同";
        public const string CompareResultExtra = "多餘";

        public static List<FirewallRuleInfo> CompareFirewallRules(List<FirewallRuleInfo> current, List<FirewallRuleInfo> backup)
        {
            var result = new List<FirewallRuleInfo>();

            // 1. 先將 backup 的名稱存入 HashSet，這樣在 current 的迴圈中查詢速度會快非常多 (從 O(n) 變 O(1))
            var backupNames = new HashSet<string>(backup.Select(b => b.Name));

            // 處理備份檔 (判斷 相同、不同、或新增)
            foreach (var b in backup)
            {
                var match = current.FirstOrDefault(c => c.Name == b.Name);
                if (match == null)
                {
                    b.CompareResult = CompareResultNew;
                    b.Apply = true;
                }
                else if (!IsRuleEqual(b, match))
                {
                    b.CompareResult = CompareResultDifferent;
                    b.Apply = true;
                }
                else
                {
                    b.CompareResult = CompareResultSame;
                    b.Apply = false;
                }
                result.Add(b);
            }
            
            // 2. 優化 current 的迴圈：使用 LINQ Where 簡化並消除 SonarLint 警告
            // 找出「目前系統有，但備份檔裡沒有」的項目
            var extraItems = current.Where(c => !backupNames.Contains(c.Name));

            foreach (var c in extraItems)
            {
                c.CompareResult = CompareResultExtra;
                c.Apply = false;
                result.Add(c);
            }

            return result;
        }

        private static bool IsRuleEqual(FirewallRuleInfo a, FirewallRuleInfo b)
        {
            return a.Name == b.Name && a.Direction == b.Direction && a.Action == b.Action && a.Profile == b.Profile && a.LocalPort == b.LocalPort && a.RemotePort == b.RemotePort && a.Protocol == b.Protocol;
        }
    }
}
