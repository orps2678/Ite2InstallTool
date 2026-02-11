# Ite2InstallTool

Windows Forms 工具，用來協助系統維運 / 部署相關日常工作。

## 功能總覽
- 服務管理
  - 載入符合條件 (ServiceName 或 DisplayName 以 ite2 / mailSender 開頭) 的服務
  - 顯示狀態、啟動類型、版本、安裝路徑、最後修改時間
  - 啟動 / 停止 / 重啟 / 批次修改啟動類型
  - 資料夾備份 (遞迴複製執行檔所在目錄)
- IIS 管理
  - 載入站台 / App / App Pool 狀態與基本資訊
  - 啟動 / 停止 / 重啟站台及 App Pool
  - 匯出 IIS 清單 CSV
  - 備份站台/應用實體目錄
  - 顯示指定 Site / App 底下 DLL / EXE 版本 (彈出對話視窗，可再匯出 CSV)
- 防火牆管理 (進階改版)
  - 進入頁籤或點「重新整理」即透過 PowerShell 取得目前所有 Windows 進階防火牆規則
  - 取得欄位：Name, Description, Enabled, Direction, Action, Profile, Group, Service, Program, InterfaceType, EdgeTraversal, LocalAddress, RemoteAddress, LocalPort, RemotePort, Protocol
  - 自訂備份格式：.fwbak (UTF-8 CSV) 取代原 .wfw
  - 從 .fwbak 載入並與目前規則比較 (結果：新增 / 不同 / 相同 / 多餘) 並可選擇套用
  - 套用時使用 netsh 新增規則 (支援 port / ip / program / service)
  - 長時間操作 (載入 / 備份 / 比較 / 套用) 具 Loading 遮罩
- Config 比對
  - 比較兩台機器 (A 機 / B 機) 的設定檔，產生 Side-by-Side HTML 比對報表
  - XML 檔案 (.config / .xml)：Dictionary 配對法，依 key/name/id 等屬性識別節點
  - 非 XML 檔案 (.json / .txt)：DiffPlex 逐行 diff
  - 報表支援色彩標示 (修改/僅A機/僅B機)、差異導覽 (F7/F8)、僅顯示差異模式
- DLL 資訊工具
  - 選取多個資料夾遞迴掃描 *.dll，顯示版本 / 最後修改時間，並匯出 CSV
  - 快速壓縮 (config / xml / json) 設定檔成 zip

## 建置需求
- .NET Framework 4.8 開發環境 (Visual Studio 2022 或同等)
- 需具系統/管理員權限以：
  - 讀取服務資訊 / 停止 / 啟動服務
  - 讀取/控制 IIS (需安裝 IIS 與 Microsoft.Web.Administration)
  - 讀取 / 匯出防火牆規則 (PowerShell Get-NetFirewallRule)

## 使用說明
1. 開啟方案並建置。首次執行請用「以系統管理員身分」啟動。
2. 服務管理：載入後可勾選項目進行操作或右鍵快捷選單。
3. IIS：按「IIS刷新」載入，選取 Site/App 點「列出DLL版本」顯示所有 DLL/EXE。
4. 防火牆：
   - 進入頁籤即自動載入。
   - 按「重新整理」重新抓取。
   - 「備份」輸出 .fwbak。
   - 「載入/比較」選擇 .fwbak 進行差異分析。
   - 勾選 Apply 後按「套用」新增 / 更新必要規則。
5. DLL 工具：
   - 選取資料夾 -> 自動列出 DLL。
   - 可匯出清單或壓縮設定檔。

## .fwbak (CSV) 欄位說明
Name,Description,Enabled,Direction,Action,Profile,Group,Service,Program,LocalAddress,RemoteAddress,LocalPort,RemotePort,Protocol,InterfaceType,EdgeTraversal

## 注意事項
- PowerShell 需支援 Get-NetFirewallRule (Windows 8 / Server 2012 以上)。
- 若某些規則無連接埠 / 位址，欄位會為空字串。
- 新增防火牆規則時目前僅處理 inbound/outbound 基本條件，複雜條件可手動補強。
- 若顯示欄位亂碼，請確認系統語言與主控台輸出編碼；程式已強制以 UTF-8 讀取。

## 後續可擴充建議
- 套用規則時支援更新 (先刪除舊規則後新增)
- 匯入時可選擇忽略已存在且相同的規則
- 支援匯出 / 還原 AppPool 設定
- 增加搜尋與過濾功能 (服務 / IIS / 防火牆)

---
若有新需求或異常請於 issue / 工作單中描述。
