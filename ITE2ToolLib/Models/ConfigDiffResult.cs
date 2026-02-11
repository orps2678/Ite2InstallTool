using System.Collections.Generic;
using System.Linq;

namespace ITE2ToolLib.Models
{
    #region XML Side-by-Side 比對 Model

    /// <summary>
    /// Side-by-side 每一行的差異狀態
    /// </summary>
    public enum LineDiffStatus
    {
        /// <summary>兩側相同</summary>
        Same,
        /// <summary>兩側都有但值不同</summary>
        Modified,
        /// <summary>僅存在於左側（A 機）</summary>
        OnlyInLeft,
        /// <summary>僅存在於右側（B 機）</summary>
        OnlyInRight,
        /// <summary>區段標題行（如 &lt;appSettings&gt;）</summary>
        SectionHeader
    }

    /// <summary>
    /// Side-by-side 的一行（左右對照）
    /// </summary>
    public class DiffLine
    {
        /// <summary>左側文字</summary>
        public string LeftText { get; set; }

        /// <summary>右側文字</summary>
        public string RightText { get; set; }

        /// <summary>差異狀態</summary>
        public LineDiffStatus Status { get; set; }

        /// <summary>所屬區段名稱</summary>
        public string SectionName { get; set; }

        /// <summary>屬性差異摘要（例如 "value: 1 → 999"）</summary>
        public string DiffSummary { get; set; }
    }

    /// <summary>
    /// XML Side-by-side 比對完整結果
    /// </summary>
    public class XmlDiffResult
    {
        /// <summary>左側檔案路徑</summary>
        public string LeftFilePath { get; set; }

        /// <summary>右側檔案路徑</summary>
        public string RightFilePath { get; set; }

        /// <summary>左側標籤</summary>
        public string LeftLabel { get; set; }

        /// <summary>右側標籤</summary>
        public string RightLabel { get; set; }

        /// <summary>逐行對照結果</summary>
        public List<DiffLine> Lines { get; set; } = new List<DiffLine>();

        /// <summary>差異數量</summary>
        public int DifferenceCount
        {
            get
            {
                return Lines.Count(l =>
                    l.Status == LineDiffStatus.Modified ||
                    l.Status == LineDiffStatus.OnlyInLeft ||
                    l.Status == LineDiffStatus.OnlyInRight);
            }
        }

        /// <summary>是否有差異</summary>
        public bool HasDifferences
        {
            get { return DifferenceCount > 0; }
        }
    }

    #endregion

    #region 文字逐行比對 Model（DiffPlex 用，給非 XML 檔案）

    /// <summary>
    /// DiffPlex 的單行結果
    /// </summary>
    public class TextDiffLine
    {
        /// <summary>行號（null 表示該側無對應行）</summary>
        public int? LineNumber { get; set; }

        /// <summary>該行文字內容</summary>
        public string Text { get; set; }

        /// <summary>變更類型：Unchanged, Inserted, Deleted, Modified, Imaginary</summary>
        public string ChangeType { get; set; }
    }

    /// <summary>
    /// DiffPlex Side-by-side 一組左右對照
    /// </summary>
    public class SideBySideLine
    {
        /// <summary>左側（A 機）</summary>
        public TextDiffLine Left { get; set; }

        /// <summary>右側（B 機）</summary>
        public TextDiffLine Right { get; set; }
    }

    /// <summary>
    /// 文字逐行比對完整結果
    /// </summary>
    public class ConfigDiffResult
    {
        public string LeftFilePath { get; set; }
        public string RightFilePath { get; set; }
        public string LeftLabel { get; set; }
        public string RightLabel { get; set; }
        public List<SideBySideLine> Lines { get; set; } = new List<SideBySideLine>();
        public bool HasDifferences { get; set; }
        public int DifferenceCount { get; set; }
    }

    #endregion
}