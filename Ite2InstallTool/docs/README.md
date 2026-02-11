# Ite2InstallTool 使用說明

Ite2InstallTool 是一個整合性的 Windows 伺服器管理工具，提供服務管理、IIS 管理、防火牆規則管理等功能。

> 專案架構與技術細節請參考 [專案架構總覽](project-overview.md)

## 功能總覽

| 分頁 | 功能說明 |
|------|----------|
| [服務狀態](service-management.md) | 管理 ITE2 相關的 Windows 服務 |
| [IIS 管理](iis-management.md) | 管理 IIS 網站與應用程式 |
| [IIS 集區](apppool-management.md) | 管理 IIS 應用程式集區 |
| [防火牆](firewall-management.md) | 備份、比較與套用防火牆規則 |
| [Config 比對](config-compare.md) | 比較兩台機器的設定檔差異 |
| [DLL 資訊](dll-info.md) | 查詢資料夾中的 DLL 版本資訊 |

## 通用操作

### 欄位排序

所有資料表格都支援欄位排序功能：
- **點擊欄位標題**：第一次點擊為升冪排序 (A→Z)
- **再次點擊**：切換為降冪排序 (Z→A)

### 右鍵選單

大部分的資料表格支援右鍵選單，提供快速操作選項。

### 多選操作

按住 `Ctrl` 鍵點擊可以選取多個項目，按住 `Shift` 鍵可以選取連續範圍。

## 系統需求

- Windows Server 2016 或更新版本
- .NET Framework 4.8
- 需要以**系統管理員身分**執行才能操作服務與防火牆
