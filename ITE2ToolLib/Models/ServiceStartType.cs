namespace ITE2ToolLib.Models
{
    /// <summary>
    /// 定義 Windows 服務的啟動類型選項
    /// </summary>
    public enum ServiceStartType
    {
        // 自動啟動：系統開機後自動執行
        Auto,

        // 手動啟動：需由使用者或程式觸發才執行
        Manual,

        // 已停用：服務無法被啟動
        Disabled
    }
}
