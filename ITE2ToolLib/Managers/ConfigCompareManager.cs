using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using ITE2ToolLib.Models;

namespace ITE2ToolLib.Managers
{
    /// <summary>
    /// Config 檔案比對管理器
    /// - XML（.config / .xml）：Dictionary 配對法 → 真正的 side-by-side 全文對照
    /// - 非 XML（.json / .txt）：DiffPlex 逐行 diff
    /// </summary>
    public class ConfigCompareManager
    {
        private static readonly HashSet<string> XmlExtensions =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".config", ".xml", ".csproj", ".props", ".targets" };

        /// <summary>識別節點的屬性（優先順序由高到低）</summary>
        private static readonly string[] IdentityAttributes =
            { "key", "name", "id", "path", "verb", "type", "invariant" };

        private const string Indent = "    ";

        #region 公開方法

        /// <summary>
        /// 比對並產生 HTML 報表
        /// </summary>
        public string CompareAndGenerateReport(string leftFilePath, string rightFilePath,
            string outputPath = null, string leftLabel = null, string rightLabel = null)
        {
            if (string.IsNullOrEmpty(outputPath))
            {
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                outputPath = Path.Combine(Path.GetTempPath(), $"ConfigCompare_{timestamp}.html");
            }

            string ext = Path.GetExtension(leftFilePath);

            if (XmlExtensions.Contains(ext))
            {
                XmlDiffResult result = CompareXml(leftFilePath, rightFilePath, leftLabel, rightLabel);
                GenerateXmlHtmlReport(result, outputPath);
            }
            else
            {
                ConfigDiffResult result = CompareText(leftFilePath, rightFilePath, leftLabel, rightLabel);
                GenerateTextHtmlReport(result, outputPath);
            }

            return outputPath;
        }

        /// <summary>
        /// XML 結構化比對：Dictionary 配對 → side-by-side 行對照
        /// </summary>
        public XmlDiffResult CompareXml(string leftFilePath, string rightFilePath,
            string leftLabel = null, string rightLabel = null)
        {
            XDocument leftDoc = XDocument.Load(leftFilePath);
            XDocument rightDoc = XDocument.Load(rightFilePath);

            XmlDiffResult result = new XmlDiffResult
            {
                LeftFilePath = leftFilePath,
                RightFilePath = rightFilePath,
                LeftLabel = leftLabel ?? Path.GetFileName(leftFilePath),
                RightLabel = rightLabel ?? Path.GetFileName(rightFilePath)
            };

            XElement leftRoot = leftDoc.Root;
            XElement rightRoot = rightDoc.Root;
            if (leftRoot == null || rightRoot == null) return result;

            // 根元素開標籤
            string rootTag = "<" + leftRoot.Name.LocalName + ">";
            result.Lines.Add(new DiffLine
            {
                LeftText = rootTag,
                RightText = rootTag,
                Status = LineDiffStatus.Same
            });

            // 收集兩側所有 section 名稱
            List<string> leftSections = leftRoot.Elements().Select(e => e.Name.LocalName).ToList();
            List<string> rightSections = rightRoot.Elements().Select(e => e.Name.LocalName).ToList();

            // 保持順序：先左側的 section（按出現順序），再加右側多出來的
            List<string> orderedSections = new List<string>(leftSections);
            foreach (string s in rightSections)
            {
                if (!orderedSections.Contains(s))
                    orderedSections.Add(s);
            }

            foreach (string sectionName in orderedSections)
            {
                XElement leftSection = leftRoot.Element(sectionName);
                XElement rightSection = rightRoot.Element(sectionName);

                BuildSectionLines(sectionName, leftSection, rightSection, result.Lines, Indent);
            }

            // 根元素關標籤
            string rootClose = "</" + leftRoot.Name.LocalName + ">";
            result.Lines.Add(new DiffLine
            {
                LeftText = rootClose,
                RightText = rootClose,
                Status = LineDiffStatus.Same
            });

            return result;
        }

        /// <summary>
        /// 文字逐行比對（非 XML）
        /// </summary>
        public ConfigDiffResult CompareText(string leftFilePath, string rightFilePath,
            string leftLabel = null, string rightLabel = null)
        {
            string leftText = File.ReadAllText(leftFilePath, Encoding.UTF8);
            string rightText = File.ReadAllText(rightFilePath, Encoding.UTF8);

            Differ differ = new Differ();
            SideBySideDiffBuilder builder = new SideBySideDiffBuilder(differ);
            SideBySideDiffModel diffModel = builder.BuildDiffModel(leftText, rightText);

            ConfigDiffResult result = new ConfigDiffResult
            {
                LeftFilePath = leftFilePath,
                RightFilePath = rightFilePath,
                LeftLabel = leftLabel ?? Path.GetFileName(leftFilePath),
                RightLabel = rightLabel ?? Path.GetFileName(rightFilePath)
            };

            int diffCount = 0;
            int maxLines = Math.Max(diffModel.OldText.Lines.Count, diffModel.NewText.Lines.Count);

            for (int i = 0; i < maxLines; i++)
            {
                DiffPiece leftPiece = i < diffModel.OldText.Lines.Count ? diffModel.OldText.Lines[i] : null;
                DiffPiece rightPiece = i < diffModel.NewText.Lines.Count ? diffModel.NewText.Lines[i] : null;

                string lct = leftPiece != null ? leftPiece.Type.ToString() : "Imaginary";
                string rct = rightPiece != null ? rightPiece.Type.ToString() : "Imaginary";
                if (lct != "Unchanged" || rct != "Unchanged") diffCount++;

                result.Lines.Add(new SideBySideLine
                {
                    Left = new TextDiffLine { LineNumber = leftPiece?.Position, Text = leftPiece?.Text ?? "", ChangeType = lct },
                    Right = new TextDiffLine { LineNumber = rightPiece?.Position, Text = rightPiece?.Text ?? "", ChangeType = rct }
                });
            }

            result.HasDifferences = diffCount > 0;
            result.DifferenceCount = diffCount;
            return result;
        }

        #endregion

        #region XML Side-by-Side 建構

        /// <summary>
        /// 建構一個 Section 的 side-by-side 行
        /// </summary>
        private void BuildSectionLines(string sectionName,
            XElement leftSection, XElement rightSection,
            List<DiffLine> lines, string indent)
        {
            // 整個 section 僅一側有
            if (leftSection == null)
            {
                AddSectionOneSide(sectionName, rightSection, lines, indent, LineDiffStatus.OnlyInRight);
                return;
            }
            if (rightSection == null)
            {
                AddSectionOneSide(sectionName, leftSection, lines, indent, LineDiffStatus.OnlyInLeft);
                return;
            }

            // 兩側都有：開標籤
            string leftOpen = indent + FormatOpenTag(leftSection);
            string rightOpen = indent + FormatOpenTag(rightSection);
            bool openTagSame = string.Equals(leftOpen, rightOpen, StringComparison.Ordinal);

            lines.Add(new DiffLine
            {
                LeftText = leftOpen,
                RightText = rightOpen,
                Status = openTagSame ? LineDiffStatus.SectionHeader : LineDiffStatus.Modified,
                SectionName = sectionName,
                DiffSummary = openTagSame ? null : "區段屬性不同"
            });

            // 子元素 Dictionary 配對
            string childIndent = indent + Indent;
            BuildChildLines(leftSection, rightSection, lines, childIndent, sectionName);

            // 關標籤（自閉合的 section 沒有關標籤）
            if (leftSection.HasElements || rightSection.HasElements ||
                !string.IsNullOrWhiteSpace(leftSection.Value) || !string.IsNullOrWhiteSpace(rightSection.Value))
            {
                string closeTag = indent + "</" + sectionName + ">";
                lines.Add(new DiffLine
                {
                    LeftText = closeTag,
                    RightText = closeTag,
                    Status = LineDiffStatus.Same
                });
            }
        }

        /// <summary>
        /// 建構子元素的 side-by-side 行（Dictionary 配對核心）
        /// </summary>
        private void BuildChildLines(XElement leftParent, XElement rightParent,
            List<DiffLine> lines, string indent, string sectionName)
        {
            Dictionary<string, XElement> leftMap = BuildNodeMap(leftParent);
            Dictionary<string, XElement> rightMap = BuildNodeMap(rightParent);

            // 保持左側出現順序，再加右側多出來的
            List<string> orderedKeys = new List<string>();
            foreach (KeyValuePair<string, XElement> kv in leftMap)
            {
                if (!orderedKeys.Contains(kv.Key))
                    orderedKeys.Add(kv.Key);
            }
            foreach (KeyValuePair<string, XElement> kv in rightMap)
            {
                if (!orderedKeys.Contains(kv.Key))
                    orderedKeys.Add(kv.Key);
            }

            foreach (string nodeKey in orderedKeys)
            {
                leftMap.TryGetValue(nodeKey, out XElement leftNode);
                rightMap.TryGetValue(nodeKey, out XElement rightNode);

                if (leftNode != null && rightNode != null)
                {
                    // 兩側都有：比對
                    string leftXml = indent + FormatElementOneLine(leftNode);
                    string rightXml = indent + FormatElementOneLine(rightNode);

                    if (string.Equals(leftXml, rightXml, StringComparison.Ordinal))
                    {
                        lines.Add(new DiffLine
                        {
                            LeftText = leftXml,
                            RightText = rightXml,
                            Status = LineDiffStatus.Same,
                            SectionName = sectionName
                        });
                    }
                    else
                    {
                        // 找出哪些屬性不同
                        string diffSummary = BuildAttrDiffSummary(leftNode, rightNode);
                        lines.Add(new DiffLine
                        {
                            LeftText = leftXml,
                            RightText = rightXml,
                            Status = LineDiffStatus.Modified,
                            SectionName = sectionName,
                            DiffSummary = diffSummary
                        });
                    }

                    // 如果有巢狀子元素，遞迴處理
                    if (leftNode.HasElements || rightNode.HasElements)
                    {
                        // 不是自閉合，要展開子元素
                        string deepIndent = indent + Indent;
                        BuildChildLines(leftNode, rightNode, lines, deepIndent, sectionName);

                        // 關標籤
                        string closeTag = indent + "</" + leftNode.Name.LocalName + ">";
                        lines.Add(new DiffLine
                        {
                            LeftText = closeTag,
                            RightText = closeTag,
                            Status = LineDiffStatus.Same,
                            SectionName = sectionName
                        });
                    }
                }
                else if (leftNode != null)
                {
                    // 僅左側有
                    AddElementOneSide(leftNode, lines, indent, sectionName, LineDiffStatus.OnlyInLeft);
                }
                else
                {
                    // 僅右側有
                    AddElementOneSide(rightNode, lines, indent, sectionName, LineDiffStatus.OnlyInRight);
                }
            }
        }

        /// <summary>
        /// 整個 Section 僅存在於一側
        /// </summary>
        private void AddSectionOneSide(string sectionName, XElement section,
            List<DiffLine> lines, string indent, LineDiffStatus status)
        {
            // 輸出整個 section 的文字（多行）
            string[] sectionLines = section.ToString().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in sectionLines)
            {
                string trimmed = indent + line.TrimStart();
                lines.Add(new DiffLine
                {
                    LeftText = status == LineDiffStatus.OnlyInLeft ? trimmed : "",
                    RightText = status == LineDiffStatus.OnlyInRight ? trimmed : "",
                    Status = status,
                    SectionName = sectionName
                });
            }
        }

        /// <summary>
        /// 單一元素僅存在於一側（可能有巢狀子元素，需多行）
        /// </summary>
        private void AddElementOneSide(XElement element, List<DiffLine> lines,
            string indent, string sectionName, LineDiffStatus status)
        {
            if (element.HasElements)
            {
                // 有子元素：多行展開
                string[] elemLines = element.ToString().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in elemLines)
                {
                    string trimmed = indent + line.TrimStart();
                    lines.Add(new DiffLine
                    {
                        LeftText = status == LineDiffStatus.OnlyInLeft ? trimmed : "",
                        RightText = status == LineDiffStatus.OnlyInRight ? trimmed : "",
                        Status = status,
                        SectionName = sectionName
                    });
                }
            }
            else
            {
                // 無子元素：單行
                string xml = indent + FormatElementOneLine(element);
                lines.Add(new DiffLine
                {
                    LeftText = status == LineDiffStatus.OnlyInLeft ? xml : "",
                    RightText = status == LineDiffStatus.OnlyInRight ? xml : "",
                    Status = status,
                    SectionName = sectionName
                });
            }
        }

        #endregion

        #region XML 工具方法

        /// <summary>
        /// 建立子節點 Dictionary（key = 識別屬性值）
        /// </summary>
        private Dictionary<string, XElement> BuildNodeMap(XElement parent)
        {
            // 使用 LinkedList 語義的 OrderedDictionary — 這邊用 List 記順序
            Dictionary<string, XElement> map = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);

            foreach (XElement element in parent.Elements())
            {
                string key = GetNodeKey(element);

                if (map.ContainsKey(key))
                {
                    // 防禦性：key 衝突時加流水號
                    int counter = 2;
                    string uniqueKey = key + "#" + counter;
                    while (map.ContainsKey(uniqueKey)) { counter++; uniqueKey = key + "#" + counter; }
                    map[uniqueKey] = element;
                }
                else
                {
                    map[key] = element;
                }
            }

            return map;
        }

        /// <summary>取得節點的配對 key</summary>
        private static string GetNodeKey(XElement element)
        {
            string elementName = element.Name.LocalName;

            foreach (string identityAttr in IdentityAttributes)
            {
                XAttribute attr = element.Attribute(identityAttr);
                if (attr != null)
                    return elementName + "[@" + identityAttr + "='" + attr.Value + "']";
            }

            return elementName;
        }

        /// <summary>格式化元素為單行 XML</summary>
        private static string FormatElementOneLine(XElement element)
        {
            if (element.HasElements)
            {
                // 有子元素：只輸出開標籤
                return FormatOpenTag(element);
            }

            // 無子元素：自閉合
            StringBuilder sb = new StringBuilder();
            sb.Append("<").Append(element.Name.LocalName);
            foreach (XAttribute attr in element.Attributes().Where(a => !a.IsNamespaceDeclaration))
            {
                sb.Append(" ").Append(attr.Name.LocalName).Append("=\"").Append(attr.Value).Append("\"");
            }

            string text = element.Value?.Trim();
            if (!string.IsNullOrEmpty(text))
            {
                sb.Append(">").Append(text).Append("</").Append(element.Name.LocalName).Append(">");
            }
            else
            {
                sb.Append(" />");
            }
            return sb.ToString();
        }

        /// <summary>格式化元素的開標籤</summary>
        private static string FormatOpenTag(XElement element)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<").Append(element.Name.LocalName);
            foreach (XAttribute attr in element.Attributes().Where(a => !a.IsNamespaceDeclaration))
            {
                sb.Append(" ").Append(attr.Name.LocalName).Append("=\"").Append(attr.Value).Append("\"");
            }
            sb.Append(">");
            return sb.ToString();
        }

        /// <summary>產生屬性差異摘要文字</summary>
        private static string BuildAttrDiffSummary(XElement leftNode, XElement rightNode)
        {
            Dictionary<string, string> leftAttrs = leftNode.Attributes()
                .Where(a => !a.IsNamespaceDeclaration)
                .ToDictionary(a => a.Name.LocalName, a => a.Value);
            Dictionary<string, string> rightAttrs = rightNode.Attributes()
                .Where(a => !a.IsNamespaceDeclaration)
                .ToDictionary(a => a.Name.LocalName, a => a.Value);

            List<string> diffs = new List<string>();

            HashSet<string> allNames = new HashSet<string>(leftAttrs.Keys);
            foreach (string k in rightAttrs.Keys) allNames.Add(k);

            foreach (string attrName in allNames.OrderBy(n => n))
            {
                string lv = leftAttrs.ContainsKey(attrName) ? leftAttrs[attrName] : null;
                string rv = rightAttrs.ContainsKey(attrName) ? rightAttrs[attrName] : null;

                if (lv == null)
                    diffs.Add(attrName + ": (無) → " + rv);
                else if (rv == null)
                    diffs.Add(attrName + ": " + lv + " → (無)");
                else if (!string.Equals(lv, rv, StringComparison.Ordinal))
                    diffs.Add(attrName + ": " + lv + " → " + rv);
            }

            // 也比文字內容
            string lt = leftNode.Value?.Trim() ?? "";
            string rt = rightNode.Value?.Trim() ?? "";
            if (!string.Equals(lt, rt, StringComparison.Ordinal) && (lt.Length > 0 || rt.Length > 0))
                diffs.Add("(文字): " + lt + " → " + rt);

            return string.Join("　|　", diffs);
        }

        #endregion

        #region HTML 報表 — XML Side-by-Side

        /// <summary>
        /// 產生真正的 side-by-side 全文對照 HTML
        /// </summary>
        public void GenerateXmlHtmlReport(XmlDiffResult result, string outputPath)
        {
            StringBuilder html = new StringBuilder();
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html lang=\"zh-TW\"><head><meta charset=\"UTF-8\">");
            html.AppendLine($"<title>Config 比對 - {He(result.LeftLabel)} vs {He(result.RightLabel)}</title>");
            html.AppendLine(GetCss());
            html.AppendLine("</head><body>");

            // 標題
            int diffCount = result.DifferenceCount;
            string cls = diffCount > 0 ? "stat-bad" : "stat-ok";
            html.AppendLine("<div class=\"hdr\">");
            html.AppendLine("<div><h1>⚙ Config 比對報表</h1>");
            html.AppendLine($"<p class=\"sub\">產生時間：{DateTime.Now:yyyy-MM-dd HH:mm:ss}</p></div>");
            html.AppendLine($"<div class=\"stat {cls}\"><span class=\"sn\">{diffCount}</span><span class=\"sl\">個差異</span></div>");
            html.AppendLine("</div>");

            // 工具列
            html.AppendLine("<div class=\"tbar\">");
            html.AppendLine("<div class=\"leg\">");
            html.AppendLine("<span class=\"li\"><span class=\"ic ic-m\">⚡</span> 修改</span>");
            html.AppendLine("<span class=\"li\"><span class=\"ic ic-a\">◄</span> 僅A機</span>");
            html.AppendLine("<span class=\"li\"><span class=\"ic ic-b\">►</span> 僅B機</span>");
            html.AppendLine("</div>");
            html.AppendLine("<div class=\"nav\">");
            html.AppendLine("<label class=\"cb\"><input type=\"checkbox\" id=\"ckDiff\" onchange=\"doFilter()\"> 僅顯示差異</label>");
            html.AppendLine("<button onclick=\"go(-1)\" title=\"F7\">⬆ 上一個</button>");
            html.AppendLine("<button onclick=\"go(1)\" title=\"F8\">⬇ 下一個</button>");
            html.AppendLine("<span id=\"pos\"></span>");
            html.AppendLine("</div></div>");

            // Side-by-side 表格
            html.AppendLine("<div class=\"sbs-wrap\"><table class=\"sbs\">");
            html.AppendLine("<thead><tr>");
            html.AppendLine($"<th class=\"ln\">#</th><th class=\"code\">A 機 — {He(result.LeftLabel)}</th>");
            html.AppendLine("<th class=\"gutter\"></th>");
            html.AppendLine($"<th class=\"code\">B 機 — {He(result.RightLabel)}</th><th class=\"ln\">#</th>");
            html.AppendLine("</tr></thead>");
            html.AppendLine("<tbody>");

            int leftLineNo = 0;
            int rightLineNo = 0;

            foreach (DiffLine line in result.Lines)
            {
                bool hasLeft = !string.IsNullOrEmpty(line.LeftText);
                bool hasRight = !string.IsNullOrEmpty(line.RightText);
                if (hasLeft) leftLineNo++;
                if (hasRight) rightLineNo++;

                string rowCls = GetRowClass(line.Status);
                string sameAttr = line.Status == LineDiffStatus.Same || line.Status == LineDiffStatus.SectionHeader
                    ? " data-same=\"1\"" : "";
                string diffAttr = (line.Status == LineDiffStatus.Modified ||
                                   line.Status == LineDiffStatus.OnlyInLeft ||
                                   line.Status == LineDiffStatus.OnlyInRight)
                    ? " data-diff=\"1\"" : "";

                // 差異摘要 tooltip
                string tipAttr = !string.IsNullOrEmpty(line.DiffSummary)
                    ? $" title=\"{He(line.DiffSummary)}\"" : "";

                html.Append($"<tr class=\"{rowCls}\"{sameAttr}{diffAttr}{tipAttr}>");
                html.Append($"<td class=\"ln\">{(hasLeft ? leftLineNo.ToString() : "")}</td>");
                html.Append($"<td class=\"code cl\"><pre>{He(line.LeftText ?? "")}</pre></td>");
                html.Append("<td class=\"gutter\">");

                // 中間狀態指示器
                switch (line.Status)
                {
                    case LineDiffStatus.Modified:
                        html.Append("<span class=\"gi gi-m\">⚡</span>");
                        break;
                    case LineDiffStatus.OnlyInLeft:
                        html.Append("<span class=\"gi gi-a\">◄</span>");
                        break;
                    case LineDiffStatus.OnlyInRight:
                        html.Append("<span class=\"gi gi-b\">►</span>");
                        break;
                }
                html.Append("</td>");

                html.Append($"<td class=\"code cr\"><pre>{He(line.RightText ?? "")}</pre></td>");
                html.Append($"<td class=\"ln\">{(hasRight ? rightLineNo.ToString() : "")}</td>");
                html.AppendLine("</tr>");

                // 修改的行：插入差異摘要列
                if (line.Status == LineDiffStatus.Modified && !string.IsNullOrEmpty(line.DiffSummary))
                {
                    html.AppendLine($"<tr class=\"dsum\"><td></td><td colspan=\"3\"><div class=\"ds\">{He(line.DiffSummary)}</div></td><td></td></tr>");
                }
            }

            html.AppendLine("</tbody></table></div>");
            html.AppendLine(GetJs());
            html.AppendLine("</body></html>");
            File.WriteAllText(outputPath, html.ToString(), Encoding.UTF8);
        }

        private static string GetRowClass(LineDiffStatus status)
        {
            switch (status)
            {
                case LineDiffStatus.Modified: return "rm";
                case LineDiffStatus.OnlyInLeft: return "ra";
                case LineDiffStatus.OnlyInRight: return "rb";
                case LineDiffStatus.SectionHeader: return "rh";
                default: return "rs";
            }
        }

        private static string GetCss()
        {
            return @"<style>
*{margin:0;padding:0;box-sizing:border-box}
body{font-family:'Consolas','Cascadia Code','Microsoft JhengHei',monospace;background:#1a1a2e;color:#d4d4d4;padding:16px;font-size:13px}

/* 標題 */
.hdr{display:flex;justify-content:space-between;align-items:center;padding:14px 20px;
  background:#16213e;border-radius:8px;border-left:5px solid #0078d4;margin-bottom:12px}
.hdr h1{font-size:18px;color:#fff;margin-bottom:2px}
.sub{font-size:12px;color:#7f8fa6}
.stat{text-align:center;padding:8px 18px;border-radius:8px}
.stat-bad{background:#5c2000;border:2px solid #ff8c00}
.stat-ok{background:#003820;border:2px solid #00c853}
.stat .sn{display:block;font-size:26px;font-weight:bold;color:#fff}
.stat .sl{font-size:11px;color:#bbb}

/* 工具列 */
.tbar{display:flex;justify-content:space-between;align-items:center;padding:8px 16px;
  background:#16213e;border-radius:6px;margin-bottom:12px;flex-wrap:wrap;gap:6px}
.leg{display:flex;gap:14px}
.li{display:flex;align-items:center;gap:5px;font-size:12px}
.ic{display:inline-flex;align-items:center;justify-content:center;width:20px;height:20px;
  border-radius:3px;font-size:11px;font-weight:bold}
.ic-m{background:#ff8c00;color:#fff}
.ic-a{background:#ff5277;color:#fff}
.ic-b{background:#4da6ff;color:#111}
.nav{display:flex;gap:6px;align-items:center}
.nav button{background:#0078d4;color:#fff;border:none;padding:4px 12px;border-radius:4px;cursor:pointer;font-size:12px}
.nav button:hover{background:#1a8cff}
.cb{cursor:pointer;user-select:none;font-size:12px}.cb input{margin-right:3px}
#pos{font-size:12px;color:#7f8fa6}

/* Side-by-side 主體 */
.sbs-wrap{border:1px solid #2a2a4a;border-radius:6px;overflow:auto;max-height:calc(100vh - 160px)}
.sbs{width:100%;border-collapse:collapse;table-layout:fixed}
.sbs thead th{position:sticky;top:0;z-index:10;background:#1a2744;color:#8a9bba;padding:8px 10px;
  text-align:left;border-bottom:2px solid #2a3a5a;font-weight:600;font-size:13px}
.ln{width:40px;min-width:40px;max-width:40px;text-align:right;padding:1px 6px;
  color:#555;user-select:none;font-size:11px;vertical-align:top}
.code{width:calc(50% - 50px);padding:0;vertical-align:top}
.code pre{margin:0;padding:2px 10px;white-space:pre-wrap;word-break:break-all;
  font-family:inherit;font-size:12px;line-height:1.65;min-height:1.65em}
.gutter{width:28px;min-width:28px;max-width:28px;text-align:center;vertical-align:top;
  border-left:1px solid #2a2a4a;border-right:1px solid #2a2a4a;padding:0}
.gi{font-size:11px;line-height:1.65em;display:block}
.gi-m{color:#ff8c00}
.gi-a{color:#ff5277}
.gi-b{color:#4da6ff}

/* ========== 列樣式：色弱友善 ========== */

/* 修改：橘色系 */
.rm .cl pre{background:#3d2800;color:#ffc966;border-left:3px solid #ff8c00}
.rm .cr pre{background:#3d2800;color:#ffc966;border-left:3px solid #ff8c00}
.rm .gutter{background:#3d2800}
.rm .ln{color:#886600}
.rm:hover .cl pre,.rm:hover .cr pre{background:#4d3200}

/* 僅 A 機：紅品紅 */
.ra .cl pre{background:#3a0018;color:#ffaabb;border-left:3px solid #ff5277}
.ra .cr pre{background:#1a1a2e;color:#444}
.ra .gutter{background:#3a0018}
.ra .ln{color:#883344}
.ra:hover .cl pre{background:#4a0020}

/* 僅 B 機：亮藍 */
.rb .cl pre{background:#1a1a2e;color:#444}
.rb .cr pre{background:#001a3a;color:#8fd4ff;border-left:3px solid #4da6ff}
.rb .gutter{background:#001a3a}
.rb .ln{color:#336688}
.rb:hover .cr pre{background:#00254a}

/* 相同 */
.rs .cl pre,.rs .cr pre{background:transparent;color:#888}
.rs .ln{color:#444}
.rs:hover .cl pre,.rs:hover .cr pre{background:#1f2535}

/* 區段標題 */
.rh .cl pre,.rh .cr pre{background:#1a2040;color:#82b1ff;font-weight:bold}

/* 差異摘要列 */
.dsum td{padding:0}
.ds{padding:3px 16px 5px 54px;font-size:11px;color:#e8a640;background:#2a2000;
  border-bottom:1px solid #3d2800;font-style:italic}

/* 導覽高亮 */
tr.hl td{outline:2px solid #ffd700 !important;outline-offset:-1px}
tr.hl .cl pre,tr.hl .cr pre{outline:none}

/* 隱藏相同行 */
tr.hide-same{display:none}
</style>";
        }

        private static string GetJs()
        {
            return @"<script>
function doFilter(){
  var h=document.getElementById('ckDiff').checked;
  var rows=document.querySelectorAll('.sbs tbody tr[data-same]');
  for(var i=0;i<rows.length;i++) rows[i].classList.toggle('hide-same',h);
}
var di=[],ci=-1;
function col(){di=Array.from(document.querySelectorAll('tr[data-diff]')).filter(function(r){return r.offsetParent!==null})}
function go(d){
  col();if(!di.length)return;
  if(ci>=0&&ci<di.length)di[ci].classList.remove('hl');
  ci=(ci+d+di.length)%di.length;
  di[ci].classList.add('hl');
  di[ci].scrollIntoView({behavior:'smooth',block:'center'});
  document.getElementById('pos').textContent=(ci+1)+'/'+di.length+' 個差異';
}
document.addEventListener('keydown',function(e){
  if(e.key==='F7'){go(-1);e.preventDefault()}
  if(e.key==='F8'){go(1);e.preventDefault()}
});
col();document.getElementById('pos').textContent=di.length?di.length+' 個差異':'✓ 無差異';
</script>";
        }

        #endregion

        #region HTML 報表 — 文字比對

        public void GenerateTextHtmlReport(ConfigDiffResult result, string outputPath)
        {
            StringBuilder html = new StringBuilder();
            html.AppendLine("<!DOCTYPE html><html lang=\"zh-TW\"><head><meta charset=\"UTF-8\">");
            html.AppendLine($"<title>Config 比對 - {He(result.LeftLabel)} vs {He(result.RightLabel)}</title>");
            html.AppendLine(GetCss());
            html.AppendLine("</head><body>");

            html.AppendLine("<div class=\"hdr\"><div><h1>Config 文字比對報表</h1>");
            html.AppendLine($"<p class=\"sub\">產生時間：{DateTime.Now:yyyy-MM-dd HH:mm:ss}　差異行數：{result.DifferenceCount}</p></div></div>");

            html.AppendLine("<div class=\"tbar\"><div class=\"leg\">");
            html.AppendLine("<span class=\"li\"><span class=\"ic ic-a\">◄</span> 刪除</span>");
            html.AppendLine("<span class=\"li\"><span class=\"ic ic-b\">►</span> 新增</span>");
            html.AppendLine("<span class=\"li\"><span class=\"ic ic-m\">⚡</span> 修改</span>");
            html.AppendLine("</div><div class=\"nav\">");
            html.AppendLine("<button onclick=\"go(-1)\">⬆ 上一個</button><button onclick=\"go(1)\">⬇ 下一個</button>");
            html.AppendLine("<span id=\"pos\"></span></div></div>");

            html.AppendLine("<div class=\"sbs-wrap\"><table class=\"sbs\">");
            html.AppendLine($"<thead><tr><th class=\"ln\">#</th><th class=\"code\">{He(result.LeftLabel)}</th>");
            html.AppendLine($"<th class=\"gutter\"></th><th class=\"code\">{He(result.RightLabel)}</th><th class=\"ln\">#</th></tr></thead><tbody>");

            foreach (SideBySideLine line in result.Lines)
            {
                string lType = line.Left.ChangeType;
                string rType = line.Right.ChangeType;
                bool isDiff = lType != "Unchanged" || rType != "Unchanged";
                string rc = "rs";
                string indicator = "";

                if (lType == "Deleted" || rType == "Deleted") { rc = "ra"; indicator = "<span class=\"gi gi-a\">◄</span>"; }
                else if (lType == "Inserted" || rType == "Inserted") { rc = "rb"; indicator = "<span class=\"gi gi-b\">►</span>"; }
                else if (lType == "Modified" || rType == "Modified") { rc = "rm"; indicator = "<span class=\"gi gi-m\">⚡</span>"; }

                string diffAttr = isDiff ? " data-diff=\"1\"" : " data-same=\"1\"";
                string ll = line.Left.LineNumber.HasValue ? line.Left.LineNumber.Value.ToString() : "";
                string rl = line.Right.LineNumber.HasValue ? line.Right.LineNumber.Value.ToString() : "";

                html.Append($"<tr class=\"{rc}\"{diffAttr}>");
                html.Append($"<td class=\"ln\">{ll}</td><td class=\"code cl\"><pre>{He(line.Left.Text)}</pre></td>");
                html.Append($"<td class=\"gutter\">{indicator}</td>");
                html.Append($"<td class=\"code cr\"><pre>{He(line.Right.Text)}</pre></td><td class=\"ln\">{rl}</td>");
                html.AppendLine("</tr>");
            }

            html.AppendLine("</tbody></table></div>");
            html.AppendLine(GetJs());
            html.AppendLine("</body></html>");
            File.WriteAllText(outputPath, html.ToString(), Encoding.UTF8);
        }

        #endregion

        #region 共用

        private static string He(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            return t.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        #endregion
    }
}