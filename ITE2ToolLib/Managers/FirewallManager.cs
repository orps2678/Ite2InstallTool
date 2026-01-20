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
        public List<FirewallRuleInfo> GetCurrentFirewallRules()
        {
            var list = new List<FirewallRuleInfo>();
            try
            {
                // 優化版：使用批次查詢 + Hashtable lookup，從 O(n) 次查詢降為 3 次查詢
                // 原本每條規則都要單獨查詢 PortFilter 和 AddressFilter，294 條規則要 600+ 次查詢（約 2-3 分鐘）
                // 優化後只需 3 次批次查詢 + 記憶體中 lookup（約 5-10 秒）
                // 加入 [Console]::OutputEncoding 確保輸出為 UTF-8
                var psCommand = @"-NoProfile -ExecutionPolicy Bypass -Command ""[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; $rules = Get-NetFirewallRule; $pfs = @{}; Get-NetFirewallPortFilter -All | ForEach-Object { $pfs[$_.InstanceID] = $_ }; $afs = @{}; Get-NetFirewallAddressFilter -All | ForEach-Object { $afs[$_.InstanceID] = $_ }; $out = foreach($r in $rules) { $pf = $pfs[$r.Name]; $af = $afs[$r.Name]; $la = if ($af -and $af.LocalAddress) { ($af.LocalAddress -join ';') } else { '' }; $ra = if ($af -and $af.RemoteAddress) { ($af.RemoteAddress -join ';') } else { '' }; $lp = if ($pf -and $pf.LocalPort) { ($pf.LocalPort -join ';') } else { '' }; $rp = if ($pf -and $pf.RemotePort) { ($pf.RemotePort -join ';') } else { '' }; $proto = if ($pf -and $pf.Protocol) { $pf.Protocol } else { '' }; [PSCustomObject]@{ Name=$r.Name; Description=$r.Description; Enabled=$r.Enabled; Direction=$r.Direction; Action=$r.Action; Profile=$r.Profile; Group=$r.Group; Service=$r.Service; Program=$r.Program; InterfaceType=$r.InterfaceType; EdgeTraversal=$r.EdgeTraversalPolicy; LocalAddress=$la; RemoteAddress=$ra; LocalPort=$lp; RemotePort=$rp; Protocol=$proto } }; $out | ConvertTo-Json -Compress""";

                var psi = new ProcessStartInfo("powershell.exe", psCommand)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                };
                using (var proc = Process.Start(psi))
                {
                    string json = proc.StandardOutput.ReadToEnd();
                    string err = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();

                    // 檢查 PowerShell 退出碼
                    if (proc.ExitCode != 0)
                    {
                        Debug.WriteLine($"PowerShell exited with code {proc.ExitCode}: {err}");
                    }

                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        // PowerShell 若只回傳單一物件，JSON 會是 { }，需特別處理
                        if (json.TrimStart().StartsWith("{"))
                        {
                            var one = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(json);
                            if (one != null)
                            {
                                list.Add(new FirewallRuleInfo
                                {
                                    Name = one.Name,
                                    Description = one.Description,
                                    Enabled = one.Enabled,
                                    Direction = one.Direction,
                                    Action = one.Action,
                                    Profile = one.Profile,
                                    Group = one.Group,
                                    Service = one.Service,
                                    Program = one.Program,
                                    LocalAddress = one.LocalAddress,
                                    RemoteAddress = one.RemoteAddress,
                                    LocalPort = one.LocalPort,
                                    RemotePort = one.RemotePort,
                                    Protocol = one.Protocol,
                                    InterfaceType = one.InterfaceType,
                                    EdgeTraversal = one.EdgeTraversal
                                });
                            }
                        }
                        else
                        {
                            var rules = Newtonsoft.Json.JsonConvert.DeserializeObject<List<dynamic>>(json);
                            if (rules != null)
                            {
                                foreach (var r in rules)
                                {
                                    list.Add(new FirewallRuleInfo
                                    {
                                        Name = r.Name,
                                        Description = r.Description,
                                        Enabled = r.Enabled,
                                        Direction = r.Direction,
                                        Action = r.Action,
                                        Profile = r.Profile,
                                        Group = r.Group,
                                        Service = r.Service,
                                        Program = r.Program,
                                        LocalAddress = r.LocalAddress,
                                        RemoteAddress = r.RemoteAddress,
                                        LocalPort = r.LocalPort,
                                        RemotePort = r.RemotePort,
                                        Protocol = r.Protocol,
                                        InterfaceType = r.InterfaceType,
                                        EdgeTraversal = r.EdgeTraversal
                                    });
                                }
                            }
                        }
                    }
                    else if (!string.IsNullOrWhiteSpace(err))
                    {
                        Debug.WriteLine("PowerShell error: " + err);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("GetCurrentFirewallRules failed: " + ex);
            }
            return list;
        }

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
                string header = sr.ReadLine(); // skip header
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

        private static string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            sb.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else sb.Append(c);
                }
                else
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
                    else sb.Append(c);
                }
            }
            result.Add(sb.ToString());
            return result.ToArray();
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
                doc.Load(fileName);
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

        public List<FirewallRuleInfo> CompareFirewallRules(List<FirewallRuleInfo> current, List<FirewallRuleInfo> backup)
        {
            var result = new List<FirewallRuleInfo>();
            foreach (var b in backup)
            {
                var match = current.FirstOrDefault(c => c.Name == b.Name);
                if (match == null)
                {
                    b.CompareResult = CompareResultNew;
                    b.Apply = true;
                    result.Add(b);
                }
                else if (!IsRuleEqual(b, match))
                {
                    b.CompareResult = CompareResultDifferent;
                    b.Apply = true;
                    result.Add(b);
                }
                else
                {
                    b.CompareResult = CompareResultSame;
                    b.Apply = false;
                    result.Add(b);
                }
            }
            foreach (var c in current)
            {
                if (!backup.Any(b => b.Name == c.Name))
                {
                    c.CompareResult = CompareResultExtra;
                    c.Apply = false;
                    result.Add(c);
                }
            }
            return result;
        }

        private bool IsRuleEqual(FirewallRuleInfo a, FirewallRuleInfo b)
        {
            return a.Name == b.Name && a.Direction == b.Direction && a.Action == b.Action && a.Profile == b.Profile && a.LocalPort == b.LocalPort && a.RemotePort == b.RemotePort && a.Protocol == b.Protocol;
        }
    }
}
