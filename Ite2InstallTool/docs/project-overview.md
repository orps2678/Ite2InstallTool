# 專案架構總覽

## 專案簡介

Ite2InstallTool 是一個 Windows Forms 應用程式，用於協助系統維運與部署相關工作，提供服務管理、IIS 管理、防火牆規則管理等功能。

## 專案結構

```
Ite2InstallTool.sln
│
├── ITE2ToolLib/                    ← 共用程式庫 (Class Library)
│   │
│   ├── Models/                     ← 資料模型
│   │   ├── DllInfo.cs              # DLL 檔案資訊
│   │   ├── ServiceInfo.cs          # Windows 服務資訊
│   │   ├── ServiceStartType.cs     # 服務啟動類型 (enum)
│   │   ├── IisInfo.cs              # IIS 網站/應用程式資訊
│   │   ├── FirewallRuleInfo.cs     # 防火牆規則資訊
│   │   └── ConfigDiffResult.cs    # Config 比對結果模型
│   │
│   ├── Managers/                   ← 業務邏輯層
│   │   ├── ServiceManager.cs       # 服務管理邏輯
│   │   ├── IisManager.cs           # IIS 管理邏輯
│   │   ├── FirewallManager.cs      # 防火牆管理邏輯
│   │   ├── DllManager.cs           # DLL 查詢與設定檔打包邏輯
│   │   └── ConfigCompareManager.cs # Config 檔案比對與 HTML 報表產生
│   │
│   └── SortableBindingList.cs      ← 支援排序的資料綁定清單
│
├── Ite2InstallTool/                ← UI 專案 (WinForms)
│   ├── MainForm.cs                 # 主視窗
│   ├── MainForm.Designer.cs        # 主視窗設計器
│   ├── DllListDialog.cs            # DLL 清單對話框
│   └── README.md                   # 原始開發者說明文件
│
└── docs/                           ← 使用說明文件
    ├── README.md                   # 文件索引
    ├── project-overview.md         # 專案架構總覽（本文件）
    ├── service-management.md       # 服務狀態管理
    ├── iis-management.md           # IIS 管理
    ├── apppool-management.md       # IIS 集區管理
    ├── firewall-management.md      # 防火牆規則管理
    └── dll-info.md                 # DLL 資訊查詢
```

## 架構設計

### 分層架構

| 層級 | 專案 | 職責 |
|------|------|------|
| **UI 層** | Ite2InstallTool | 使用者介面、事件處理 |
| **業務邏輯層** | ITE2ToolLib/Managers | 核心功能實作 |
| **資料模型層** | ITE2ToolLib/Models | 資料結構定義 |

### 設計優點

- **關注點分離**：UI 與業務邏輯分開，便於維護
- **可重用性**：ITE2ToolLib 可被其他專案引用
- **可測試性**：業務邏輯獨立，易於單元測試

## 功能模組

| 模組 | Manager | Model | 說明 |
|------|---------|-------|------|
| 服務管理 | ServiceManager | ServiceInfo | 管理 ITE2 相關 Windows 服務 |
| IIS 管理 | IisManager | IisInfo | 管理 IIS 網站與應用程式集區 |
| 防火牆管理 | FirewallManager | FirewallRuleInfo | 備份、比較、套用防火牆規則 |
| DLL 查詢 | DllManager | DllInfo | 查詢資料夾內 DLL 版本資訊、打包設定檔 |
| Config 比對 | ConfigCompareManager | ConfigDiffResult / XmlDiffResult | 比對設定檔並產生 HTML Side-by-Side 報表 |

## 技術細節

### 執行環境需求

- .NET Framework 4.8
- Windows Server 2016 或更新版本
- 需以**系統管理員身分**執行

### 相依套件

| 套件 | 用途 |
|------|------|
| Microsoft.Web.Administration | IIS 管理 API |
| Newtonsoft.Json | JSON 序列化（防火牆規則處理） |
| Costura.Fody | 將 DLL 嵌入 EXE，簡化部署 |
| DiffPlex | 文字逐行 diff（Config 比對用） |

### 部署方式

專案使用 Costura.Fody 將所有相依 DLL 嵌入 EXE，部署時只需：

```
Ite2InstallTool.exe
Ite2InstallTool.exe.config
```

## 功能說明文件

詳細的功能操作說明請參考：

- [服務狀態管理](service-management.md)
- [IIS 管理](iis-management.md)
- [IIS 集區管理](apppool-management.md)
- [防火牆規則管理](firewall-management.md)
- [Config 比對](config-compare.md)
- [DLL 資訊查詢](dll-info.md)
