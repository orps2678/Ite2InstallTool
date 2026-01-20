# 變更記錄 (Changelog)

## [1.1.0] - 2026-01-20

### 專案結構重構

將原本平鋪式的檔案結構改為分層架構，將業務邏輯與 UI 分離到不同專案。

#### 重構前結構
```
Ite2InstallTool/
├── DataModels.cs         # 所有資料模型混在一起
├── ServiceManager.cs     # 服務管理
├── IISManager.cs         # IIS 管理
├── FirewallManager.cs    # 防火牆管理
├── MainForm.cs           # UI + 部分邏輯混合
└── ...
```

#### 重構後結構
```
Ite2InstallTool.sln
│
├── ITE2ToolLib/                    ← 共用程式庫 (Class Library)
│   ├── Models/                     ← 資料模型
│   │   ├── DllInfo.cs
│   │   ├── ServiceInfo.cs
│   │   ├── ServiceStartType.cs     (enum)
│   │   ├── IISInfo.cs
│   │   └── FirewallRuleInfo.cs
│   │
│   ├── Managers/                   ← 業務邏輯
│   │   ├── ServiceManager.cs
│   │   ├── IISManager.cs
│   │   └── FirewallManager.cs
│   │
│   └── packages.config
│
└── Ite2InstallTool/                ← UI 專案 (WinForms)
    ├── MainForm.cs                 ← 引用 ITE2ToolLib
    ├── MainForm.Designer.cs
    ├── DllListDialog.cs
    └── ...
```

#### 主要改善
| 項目 | 說明 |
|------|------|
| 分層架構 | UI (Ite2InstallTool) 與業務邏輯 (ITE2ToolLib) 分離 |
| Models 獨立 | 每個資料模型一個檔案，便於維護 |
| 可重用性 | ITE2ToolLib 可被其他專案引用 |
| namespace 清晰 | `ITE2ToolLib.Models`、`ITE2ToolLib.Managers` |

---

### 防火牆功能效能優化

#### 問題描述
原本的防火牆查詢功能在測試機上無法正常顯示資料，經診斷發現兩個問題：

1. **查詢效能問題**：每條防火牆規則都單獨查詢 PortFilter 和 AddressFilter，294 條規則需要執行 600+ 次 CIM 查詢，耗時約 2-3 分鐘。

2. **編碼問題**：PowerShell 輸出的中文字元編碼與程式讀取時的編碼不一致，導致 JSON 解析失敗。

#### 解決方案

**效能優化 - 批次查詢**
```powershell
# 優化前：每條規則單獨查詢（O(n) 次查詢）
foreach($r in $rules) {
    $pf = Get-NetFirewallPortFilter -AssociatedNetFirewallRule $r
    $af = Get-NetFirewallAddressFilter -AssociatedNetFirewallRule $r
}

# 優化後：批次查詢 + Hashtable lookup（3 次查詢）
$pfs = @{}
Get-NetFirewallPortFilter -All | ForEach-Object { $pfs[$_.InstanceID] = $_ }
$afs = @{}
Get-NetFirewallAddressFilter -All | ForEach-Object { $afs[$_.InstanceID] = $_ }

foreach($r in $rules) {
    $pf = $pfs[$r.Name]
    $af = $afs[$r.Name]
}
```

**編碼修正**
```powershell
# 在 PowerShell 命令開頭加入 UTF-8 編碼設定
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
```

#### 效能改善結果
| 項目 | 優化前 | 優化後 |
|------|--------|--------|
| 查詢次數 | 589 次 | 3 次 |
| 執行時間 | 2-3 分鐘 | 5-10 秒 |

---

### 檔案變更清單

#### 新增檔案
- `ITE2ToolLib/Models/DllInfo.cs`
- `ITE2ToolLib/Models/ServiceInfo.cs`
- `ITE2ToolLib/Models/ServiceStartType.cs`
- `ITE2ToolLib/Models/IISInfo.cs`
- `ITE2ToolLib/Models/FirewallRuleInfo.cs`
- `ITE2ToolLib/Managers/ServiceManager.cs`
- `ITE2ToolLib/Managers/IISManager.cs`
- `ITE2ToolLib/Managers/FirewallManager.cs`
- `ITE2ToolLib/packages.config`
- `CHANGELOG.md`

#### 刪除檔案
- `Ite2InstallTool/DataModels.cs`
- `Ite2InstallTool/ServiceManager.cs`
- `Ite2InstallTool/IISManager.cs`
- `Ite2InstallTool/FirewallManager.cs`

#### 修改檔案
- `ITE2ToolLib/ITE2ToolLib.csproj` - 加入新檔案和 NuGet 套件引用
- `Ite2InstallTool/Ite2InstallTool.csproj` - 加入對 ITE2ToolLib 的專案引用
- `Ite2InstallTool/MainForm.cs` - 更新 using 引用
- `Ite2InstallTool/MainForm.Designer.cs` - 更新 using 引用
- `Ite2InstallTool/DllListDialog.cs` - 更新 using 引用

---

### 部署注意事項

本專案使用 **Costura.Fody** 將所有 DLL 嵌入到 exe 中，部署時只需複製：
- `Ite2InstallTool.exe`
- `Ite2InstallTool.exe.config`

執行時需要**系統管理員權限**（操作服務、IIS、防火牆需要）。
