using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Management; // 需參考 System.Management.dll
using System.ServiceProcess; // 需參考 System.ServiceProcess.dll
using System.Windows.Forms;
using System.Xml;

using Microsoft.Web.Administration; // 需參考 Microsoft.Web.Administration.dll

namespace Ite2InstallTool
{
    public partial class MainForm : Form
    {
        private ServiceManager _serviceManager = new ServiceManager();
        private IISManager _iisManager = new IISManager();
        private FirewallManager _firewallManager = new FirewallManager();

        private ContextMenuStrip serviceContextMenu;
        private Timer servicePendingTimer;
        private int? lastServiceScrollIndex = null;
        private List<string> pendingServiceNames = new List<string>();

        private ContextMenuStrip iisContextMenu;
        private Timer iisPendingTimer;
        private int? lastIISScrollIndex = null;
        private List<string> pendingIISSiteNames = new List<string>();

        public MainForm()
        {
            InitializeComponent();
            tabControl1.SelectedIndex = 0;
            tabControl1.SelectedIndexChanged += tabControl1_SelectedIndexChanged;
            dataGridViewService.AutoGenerateColumns = true;
            comboBoxStartType.DataSource = Enum.GetValues(typeof(ServiceStartType));
            LoadServiceListToGrid();
            InitFirewallGrid();
            dataGridViewIIS.RowPrePaint += dataGridViewIIS_RowPrePaint;

            // 右鍵選單
            serviceContextMenu = new ContextMenuStrip();
            serviceContextMenu.Items.Add("啟動", null, (s, e) => ServiceContextMenuAction("start"));
            serviceContextMenu.Items.Add("停止", null, (s, e) => ServiceContextMenuAction("stop"));
            serviceContextMenu.Items.Add("重啟", null, (s, e) => ServiceContextMenuAction("restart"));
            serviceContextMenu.Items.Add("備份", null, (s, e) => ServiceContextMenuAction("backup"));
            serviceContextMenu.Items.Add("開啟資料夾", null, (s, e) => ServiceContextMenuAction("explorer"));
            dataGridViewService.ContextMenuStrip = serviceContextMenu;
            dataGridViewService.MouseDown += DataGridViewService_MouseDown;

            // PENDING timer
            servicePendingTimer = new Timer();
            servicePendingTimer.Interval = 1000;
            servicePendingTimer.Tick += ServicePendingTimer_Tick;

            // IIS 右鍵選單
            iisContextMenu = new ContextMenuStrip();
            iisContextMenu.Items.Add("啟動", null, (s, e) => IISContextMenuAction("start"));
            iisContextMenu.Items.Add("停止", null, (s, e) => IISContextMenuAction("stop"));
            iisContextMenu.Items.Add("重啟", null, (s, e) => IISContextMenuAction("restart"));
            iisContextMenu.Items.Add("備份", null, (s, e) => IISContextMenuAction("backup"));
            iisContextMenu.Items.Add("開啟資料夾", null, (s, e) => IISContextMenuAction("explorer"));
            dataGridViewIIS.ContextMenuStrip = iisContextMenu;
            dataGridViewIIS.MouseDown += DataGridViewIIS_MouseDown;

            // IIS PENDING timer
            iisPendingTimer = new Timer();
            iisPendingTimer.Interval = 1000;
            iisPendingTimer.Tick += IISPendingTimer_Tick;
        }

        private void LoadServiceListToGrid()
        {
            var list = _serviceManager.LoadIte2Services();
            dataGridViewService.DataSource = list;
            if (list.Count > 0)
            {
                dataGridViewService.ClearSelection();
                dataGridViewService.Rows[0].Selected = true;
                comboBoxStartType.SelectedItem = list[0].StartType;
            }
            dataGridViewService.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
        }

        private void InitFirewallGrid()
        {
            dataGridViewFirewall.AutoGenerateColumns = false;
            dataGridViewFirewall.Columns.Clear();
            dataGridViewFirewall.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Apply", HeaderText = "套用", Width = 60 });
            dataGridViewFirewall.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "規則名稱", DataPropertyName = "Name", Width = 200 });
            dataGridViewFirewall.Columns.Add(new DataGridViewTextBoxColumn { Name = "Direction", HeaderText = "方向", DataPropertyName = "Direction", Width = 80 });
            dataGridViewFirewall.Columns.Add(new DataGridViewTextBoxColumn { Name = "Action", HeaderText = "動作", DataPropertyName = "Action", Width = 80 });
            dataGridViewFirewall.Columns.Add(new DataGridViewTextBoxColumn { Name = "Profile", HeaderText = "設定檔", DataPropertyName = "Profile", Width = 80 });
            dataGridViewFirewall.Columns.Add(new DataGridViewTextBoxColumn { Name = "LocalPort", HeaderText = "本地連接埠", DataPropertyName = "LocalPort", Width = 100 });
            dataGridViewFirewall.Columns.Add(new DataGridViewTextBoxColumn { Name = "RemotePort", HeaderText = "遠端連接埠", DataPropertyName = "RemotePort", Width = 100 });
            dataGridViewFirewall.Columns.Add(new DataGridViewTextBoxColumn { Name = "Protocol", HeaderText = "協定", DataPropertyName = "Protocol", Width = 80 });
            dataGridViewFirewall.Columns.Add(new DataGridViewTextBoxColumn { Name = "CompareResult", HeaderText = "比較結果", DataPropertyName = "CompareResult", Width = 120 });
            dataGridViewFirewall.RowPrePaint += dataGridViewFirewall_RowPrePaint;
        }

        private void dataGridViewFirewall_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid?.Rows[e.RowIndex].DataBoundItem is FirewallRuleInfo info)
            {
                switch (info.CompareResult)
                {
                    case "新增":
                        grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = System.Drawing.Color.LightGreen;
                        break;
                    case "不同":
                        grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = System.Drawing.Color.Khaki;
                        break;
                    case "移除":
                        grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = System.Drawing.Color.LightCoral;
                        break;
                    default:
                        grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = System.Drawing.Color.White;
                        break;
                }
            }
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    if (!listFolders.Items.Contains(dialog.SelectedPath))
                        listFolders.Items.Add(dialog.SelectedPath);
                    LoadDllInfo(GetAllSelectedFolders());
                }
            }
        }

        private List<string> GetAllSelectedFolders()
        {
            var list = new List<string>();
            foreach (var item in listFolders.Items)
                list.Add(item.ToString());
            return list;
        }

        private void LoadDllInfo(List<string> folderPaths)
        {
            var list = new List<DllInfo>();
            foreach (var folderPath in folderPaths)
            {
                if (!Directory.Exists(folderPath)) continue;
                var files = Directory.GetFiles(folderPath, "*.dll", SearchOption.AllDirectories);
                foreach (var file in files)
                {
                    var versionInfo = FileVersionInfo.GetVersionInfo(file);
                    var info = new DllInfo
                    {
                        FileName = Path.GetFileName(file),
                        Version = versionInfo.FileVersion,
                        ReleaseDate = File.GetLastWriteTime(file),
                        FilePath = file
                    };
                    list.Add(info);
                }
            }
            dataGridView1.DataSource = list;
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            if (dataGridView1.DataSource is List<DllInfo> list && list.Count > 0)
            {
                using (var sfd = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv" })
                {
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        using (var sw = new StreamWriter(sfd.FileName))
                        {
                            sw.WriteLine("FileName,Version,ReleaseDate,FilePath");
                            foreach (var item in list)
                            {
                                sw.WriteLine($"{item.FileName},{item.Version},{item.ReleaseDate:yyyy-MM-dd HH:mm:ss},{item.FilePath}");
                            }
                        }
                        MessageBox.Show("匯出完成");
                    }
                }
            }
        }

        private string GetRelativePath(string basePath, string fullPath)
        {
            if (!basePath.EndsWith("\\")) basePath += "\\";
            var uriBase = new Uri(basePath);
            var uriFile = new Uri(fullPath);
            return Uri.UnescapeDataString(uriBase.MakeRelativeUri(uriFile).ToString().Replace('/', Path.DirectorySeparatorChar));
        }

        private void btnZipConfigs_Click(object sender, EventArgs e)
        {
            var folders = GetAllSelectedFolders();
            if (folders.Count == 0)
            {
                MessageBox.Show("請先選擇有效的資料夾路徑");
                return;
            }
            using (var sfd = new SaveFileDialog { Filter = "Zip files (*.zip)|*.zip", FileName = "configs.zip" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var configFiles = new List<(string file, string baseFolder)>();
                        foreach (var baseFolder in folders)
                        {
                            if (!Directory.Exists(baseFolder)) continue;
                            var files = Directory.GetFiles(baseFolder, "*.*", SearchOption.AllDirectories);
                            foreach (var file in files)
                            {
                                string ext = Path.GetExtension(file).ToLower();
                                if (ext == ".config" || ext == ".xml" || ext == ".json")
                                    configFiles.Add((file, baseFolder));
                            }
                        }
                        if (configFiles.Count == 0)
                        {
                            MessageBox.Show("找不到任何 config、xml 或 json 檔案");
                            return;
                        }
                        using (var zip = System.IO.Compression.ZipFile.Open(sfd.FileName, System.IO.Compression.ZipArchiveMode.Create))
                        {
                            foreach (var (file, baseFolder) in configFiles)
                            {
                                string relPath = GetRelativePath(baseFolder, file);
                                zip.CreateEntryFromFile(file, relPath);
                            }
                        }
                        MessageBox.Show("壓縮完成");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("壓縮失敗: " + ex.Message);
                    }
                }
            }
        }

        private void DataGridViewService_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                var hit = dataGridViewService.HitTest(e.X, e.Y);
                if (hit.RowIndex >= 0)
                {
                    dataGridViewService.ClearSelection();
                    dataGridViewService.Rows[hit.RowIndex].Selected = true;
                }
            }
        }

        private string GetDeployFolder()
        {
            string defaultPath = @"C:\Deploy";
            if (Directory.Exists(defaultPath))
                return defaultPath;

            foreach (var drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady) continue;
                string path = Path.Combine(drive.Name, "Deploy");
                if (Directory.Exists(path))
                    return path;
            }
            return Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        }

        private void ServiceContextMenuAction(string action)
        {
            var selected = GetSelectedServiceItems();
            if (selected.Count == 0) return;
            pendingServiceNames.Clear();
            if (action == "backup")
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    dialog.Description = "請選擇備份目的資料夾";
                    dialog.SelectedPath = GetDeployFolder();
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        try
                        {
                            _serviceManager.BackupServiceFolders(selected, dialog.SelectedPath);
                            MessageBox.Show("備份完成");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"備份失敗: {ex.Message}");
                        }
                    }
                }
                return;
            }
            if (action == "explorer")
            {
                foreach (var svc in selected)
                {
                    if (!string.IsNullOrWhiteSpace(svc.InstallPath) && File.Exists(svc.InstallPath))
                        Process.Start("explorer.exe", $"/select,\"{svc.InstallPath}\"");
                }
                return;
            }
            foreach (var svc in selected)
            {
                if (action == "start")
                    _serviceManager.StartService(svc.ServiceName);
                else if (action == "stop")
                    _serviceManager.StopService(svc.ServiceName);
                else if (action == "restart")
                    _serviceManager.RestartService(svc.ServiceName);
                pendingServiceNames.Add(svc.ServiceName);
            }
            RefreshServiceListAndCheckPending();
        }

        private void RefreshServiceListAndCheckPending()
        {
            // 記錄滾動條位置
            if (dataGridViewService.FirstDisplayedScrollingRowIndex >= 0)
                lastServiceScrollIndex = dataGridViewService.FirstDisplayedScrollingRowIndex;
            else
                lastServiceScrollIndex = null;
            LoadServiceListToGrid();
            // 還原滾動條
            if (lastServiceScrollIndex.HasValue && dataGridViewService.Rows.Count > lastServiceScrollIndex.Value)
                dataGridViewService.FirstDisplayedScrollingRowIndex = lastServiceScrollIndex.Value;
            // 檢查是否有 PENDING
            bool hasPending = false;
            foreach (DataGridViewRow row in dataGridViewService.Rows)
            {
                if (row.DataBoundItem is ServiceInfo info && pendingServiceNames.Contains(info.ServiceName))
                {
                    if (info.Status != "Running" && info.Status != "Stopped")
                        hasPending = true;
                }
            }
            if (hasPending)
                servicePendingTimer.Start();
            else
                servicePendingTimer.Stop();
        }

        private void ServicePendingTimer_Tick(object sender, EventArgs e)
        {
            RefreshServiceListAndCheckPending();
        }

        private void btnStartService_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedServiceItems();
            pendingServiceNames.Clear();
            var failed = new List<string>();
            foreach (var svc in selected)
            {
                if (_serviceManager.StartService(svc.ServiceName))
                    pendingServiceNames.Add(svc.ServiceName);
                else
                    failed.Add(svc.ServiceName);
            }
            RefreshServiceListAndCheckPending();
            if (failed.Count > 0)
                MessageBox.Show("以下服務啟動失敗 (其餘已嘗試繼續):\n" + string.Join("\n", failed));
        }

        private void btnStopService_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedServiceItems();
            pendingServiceNames.Clear();
            var failed = new List<string>();
            foreach (var svc in selected)
            {
                if (_serviceManager.StopService(svc.ServiceName))
                    pendingServiceNames.Add(svc.ServiceName);
                else
                    failed.Add(svc.ServiceName);
            }
            RefreshServiceListAndCheckPending();
            if (failed.Count > 0)
                MessageBox.Show("以下服務停止失敗 (其餘已嘗試繼續):\n" + string.Join("\n", failed));
        }

        private void btnChangeStartType_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedServiceItems();
            if (!(comboBoxStartType.SelectedItem is ServiceStartType newType)) return;
            var failed = new List<string>();
            foreach (var svc in selected)
            {
                try
                {
                    _serviceManager.SetServiceStartType(svc.ServiceName, newType);
                }
                catch (Exception ex)
                {
                    failed.Add(svc.ServiceName + ":" + ex.Message);
                }
            }
            LoadServiceListToGrid();
            if (failed.Count > 0)
                MessageBox.Show("以下服務修改啟動類型失敗:\n" + string.Join("\n", failed));
        }

        private List<ServiceInfo> GetSelectedServiceItems()
        {
            var result = new List<ServiceInfo>();
            foreach (DataGridViewRow row in dataGridViewService.SelectedRows)
            {
                if (row.DataBoundItem is ServiceInfo info)
                    result.Add(info);
            }
            return result;
        }

        private void btnRefreshService_Click(object sender, EventArgs e)
        {
            RefreshServiceListAndCheckPending();
        }

        private void btnIISRefresh_Click(object sender, EventArgs e)
        {
            try
            {
                var list = _iisManager.LoadSitesInfo();
                dataGridViewIIS.DataSource = list;
            }
            catch (Exception ex)
            {
                MessageBox.Show("IIS 載入失敗: " + ex.Message);
            }
        }

        private void btnAppPoolRefresh_Click(object sender, EventArgs e)
        {
            try
            {
                var pools = _iisManager.LoadAppPoolsInfo();
                dataGridViewAppPool.DataSource = pools;
            }
            catch (Exception ex)
            {
                MessageBox.Show("AppPool 載入失敗: " + ex.Message);
            }
        }

        private List<IISInfo> GetSelectedIISItems()
        {
            var result = new List<IISInfo>();
            foreach (DataGridViewRow row in dataGridViewIIS.SelectedRows)
            {
                if (row.DataBoundItem is IISInfo info)
                    result.Add(info);
            }
            return result;
        }

        private void btnIISStart_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedIISItems();
            pendingIISSiteNames.Clear();
            foreach (var item in selected)
            {
                if (item.Type == "Site")
                {
                    _iisManager.StartSite(item.Name);
                    pendingIISSiteNames.Add(item.Name);
                }
            }
            RefreshIISListAndCheckPending();
        }

        private void btnIISStop_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedIISItems();
            pendingIISSiteNames.Clear();
            foreach (var item in selected)
            {
                if (item.Type == "Site")
                {
                    _iisManager.StopSite(item.Name);
                    pendingIISSiteNames.Add(item.Name);
                }
            }
            RefreshIISListAndCheckPending();
        }

        private void DataGridViewIIS_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                var hit = dataGridViewIIS.HitTest(e.X, e.Y);
                if (hit.RowIndex >= 0)
                {
                    dataGridViewIIS.ClearSelection();
                    dataGridViewIIS.Rows[hit.RowIndex].Selected = true;
                }
            }
        }

        private void IISContextMenuAction(string action)
        {
            var selected = GetSelectedIISItems();
            if (selected.Count == 0) return;
            pendingIISSiteNames.Clear();
            if (action == "backup")
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    dialog.Description = "請選擇備份目的資料夾";
                    dialog.SelectedPath = GetDeployFolder();
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        try
                        {
                            _iisManager.BackupIISFolders(selected, dialog.SelectedPath);
                            MessageBox.Show("備份完成");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"備份失敗: {ex.Message}");
                        }
                    }
                }
                return;
            }
            if (action == "explorer")
            {
                foreach (var item in selected)
                {
                    if (!string.IsNullOrWhiteSpace(item.PhysicalPath) && Directory.Exists(item.PhysicalPath))
                        Process.Start("explorer.exe", item.PhysicalPath);
                }
                return;
            }
            foreach (var item in selected)
            {
                if (item.Type == "Site")
                {
                    if (action == "start")
                        _iisManager.StartSite(item.Name);
                    else if (action == "stop")
                        _iisManager.StopSite(item.Name);
                    else if (action == "restart")
                        _iisManager.RestartSite(item.Name);
                    pendingIISSiteNames.Add(item.Name);
                }
            }
            RefreshIISListAndCheckPending();
        }

        private void RefreshIISListAndCheckPending()
        {
            // 記錄滾動條位置
            if (dataGridViewIIS.FirstDisplayedScrollingRowIndex >= 0)
                lastIISScrollIndex = dataGridViewIIS.FirstDisplayedScrollingRowIndex;
            else
                lastIISScrollIndex = null;
            var list = _iisManager.LoadSitesInfo();
            dataGridViewIIS.DataSource = list;
            // 還原滾動條
            if (lastIISScrollIndex.HasValue && dataGridViewIIS.Rows.Count > lastIISScrollIndex.Value)
                dataGridViewIIS.FirstDisplayedScrollingRowIndex = lastIISScrollIndex.Value;
            dataGridViewIIS.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
            // 檢查是否有 PENDING
            bool hasPending = false;
            foreach (DataGridViewRow row in dataGridViewIIS.Rows)
            {
                if (row.DataBoundItem is IISInfo info && pendingIISSiteNames.Contains(info.Name) && info.Type == "Site")
                {
                    if (info.Status != "Started" && info.Status != "Stopped")
                        hasPending = true;
                }
            }
            if (hasPending)
                iisPendingTimer.Start();
            else
                iisPendingTimer.Stop();
        }

        private void IISPendingTimer_Tick(object sender, EventArgs e)
        {
            RefreshIISListAndCheckPending();
        }

        private List<IISInfo> GetSelectedAppPoolItems()
        {
            var result = new List<IISInfo>();
            foreach (DataGridViewRow row in dataGridViewAppPool.SelectedRows)
            {
                if (row.DataBoundItem is IISInfo info)
                    result.Add(info);
            }
            return result;
        }

        private void btnAppPoolStart_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedAppPoolItems();
            foreach (var item in selected)
            {
                _iisManager.StartAppPool(item.Name);
            }
            btnAppPoolRefresh_Click(sender, e);
        }

        private void btnAppPoolStop_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedAppPoolItems();
            foreach (var item in selected)
            {
                _iisManager.StopAppPool(item.Name);
            }
            btnAppPoolRefresh_Click(sender, e);
        }

        private void btnIISBackup_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedIISItems();
            if (selected.Count == 0)
            {
                MessageBox.Show("請選擇要備份的 IIS 項目");
                return;
            }
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "請選擇備份目的資料夾";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    string backupRoot = dialog.SelectedPath;
                    try
                    {
                        _iisManager.BackupIISFolders(selected, backupRoot);
                        MessageBox.Show("備份完成");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"備份失敗: {ex.Message}");
                    }
                }
            }
        }

        private void btnExportIISList_Click(object sender, EventArgs e)
        {
            if (dataGridViewIIS.DataSource is List<IISInfo> list && list.Count > 0)
            {
                using (var sfd = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv" })
                {
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        using (var sw = new System.IO.StreamWriter(sfd.FileName))
                        {
                            sw.WriteLine("Type,Name,Status,Binding,AppPool,PhysicalPath,Version");
                            foreach (var item in list)
                            {
                                sw.WriteLine($"{item.Type},{item.Name},{item.Status},{item.Binding},{item.AppPool},{item.PhysicalPath},{item.Version}");
                            }
                        }
                        MessageBox.Show("IIS清單匯出完成");
                    }
                }
            }
            else
            {
                MessageBox.Show("沒有可匯出的 IIS 清單");
            }
        }

        private void dataGridViewIIS_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid?.Rows[e.RowIndex].DataBoundItem is IISInfo info)
            {
                if (string.Equals(info.Type, "AppPool", StringComparison.OrdinalIgnoreCase))
                {
                    grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = System.Drawing.Color.LightGray;
                }
                else
                {
                    grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = System.Drawing.Color.White;
                }
            }
        }

        private void ShowLoading()
        {
            System.Windows.Forms.Application.DoEvents();
            progressBarLoading.Visible = true;
            progressBarLoading.BringToFront();
        }
        private void HideLoading()
        {
            progressBarLoading.Visible = false;
        }

        private async void btnShowCodeFiles_Click(object sender, EventArgs e)
        {
            if (dataGridViewIIS.SelectedRows.Count == 0)
            {
                MessageBox.Show("請選擇一個 Site 或 App 項目");
                return;
            }
            var info = dataGridViewIIS.SelectedRows[0].DataBoundItem as IISInfo;
            if (info == null)
            {
                MessageBox.Show("選取的資料無法解析為 IISInfo");
                return;
            }
            if (string.IsNullOrWhiteSpace(info.PhysicalPath))
            {
                MessageBox.Show("PhysicalPath 為空");
                return;
            }
            if (!(info.Type == "Site" || info.Type == "App"))
            {
                MessageBox.Show("只能針對 Site 或 App 顯示檔案");
                return;
            }
            if (!System.IO.Directory.Exists(info.PhysicalPath))
            {
                MessageBox.Show($"找不到資料夾: {info.PhysicalPath}");
                return;
            }
            ShowLoading();
            var files = await System.Threading.Tasks.Task.Run(() =>
                Directory.GetFiles(info.PhysicalPath, "*.dll", SearchOption.AllDirectories)
                    .Concat(Directory.GetFiles(info.PhysicalPath, "*.exe", SearchOption.AllDirectories))
                    .Select(f => new DllInfo
                    {
                        FileName = Path.GetFileName(f),
                        Version = FileVersionInfo.GetVersionInfo(f).FileVersion,
                        ReleaseDate = File.GetLastWriteTime(f),
                        FilePath = f
                    }).ToList()
            );
            HideLoading();
            if (files.Count == 0)
            {
                MessageBox.Show("該資料夾下沒有任何 DLL 或 EXE 檔案");
                return;
            }
            using (var dlg = new DllListDialog(files))
            {
                dlg.ShowDialog();
            }
        }

        private async void btnFirewallBackup_Click(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog { Filter = "防火牆備份 (*.fwbak)|*.fwbak", FileName = "firewall_backup.fwbak" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        ShowLoading();
                        await System.Threading.Tasks.Task.Run(() => _firewallManager.BackupFirewallRulesToCsv(sfd.FileName));
                        MessageBox.Show("防火牆設定已備份");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("備份失敗: " + ex.Message);
                    }
                    finally
                    {
                        HideLoading();
                    }
                }
            }
        }

        private async void btnFirewallLoadCompare_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog { Filter = "防火牆備份 (*.fwbak)|*.fwbak" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        ShowLoading();
                        var current = await System.Threading.Tasks.Task.Run(() => _firewallManager.GetCurrentFirewallRules());
                        var backup = await System.Threading.Tasks.Task.Run(() => _firewallManager.LoadFirewallRulesFromCsv(ofd.FileName));
                        var compare = _firewallManager.CompareFirewallRules(current, backup);
                        dataGridViewFirewall.DataSource = compare;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("載入/比較失敗: " + ex.Message);
                    }
                    finally
                    {
                        HideLoading();
                    }
                }
            }
        }

        private async void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 防火牆分頁
            if (tabControl1.SelectedTab == tabPageFirewall)
            {
                try
                {
                    ShowLoading();
                    var rules = await System.Threading.Tasks.Task.Run(() => _firewallManager.GetCurrentFirewallRules());
                    dataGridViewFirewall.DataSource = rules;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("載入防火牆規則失敗: " + ex.Message);
                }
                finally
                {
                    HideLoading();
                }
            }
            // IIS集區分頁
            if (tabControl1.SelectedTab == tabPageAppPool)
            {
                btnAppPoolRefresh_Click(sender, e);
            }
        }

        private void btnExportServiceList_Click(object sender, EventArgs e)
        {
            if (dataGridViewService.DataSource is List<ServiceInfo> list && list.Count > 0)
            {
                using (var sfd = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv" })
                {
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        using (var sw = new System.IO.StreamWriter(sfd.FileName))
                        {
                            sw.WriteLine("ServiceName,Status,StartType,Version,InstallPath,LastWriteTime");
                            foreach (var item in list)
                            {
                                sw.WriteLine($"{item.ServiceName},{item.Status},{item.StartType},{item.Version},{item.InstallPath},{(item.LastWriteTime.HasValue ? item.LastWriteTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : "")}");
                            }
                        }
                        MessageBox.Show("服務清單匯出完成");
                    }
                }
            }
            else
            {
                MessageBox.Show("沒有可匯出的服務清單");
            }
        }

        private async void btnFirewallRefresh_Click(object sender, EventArgs e)
        {
            try
            {
                ShowLoading();
                var rules = await System.Threading.Tasks.Task.Run(() => _firewallManager.GetCurrentFirewallRules());
                dataGridViewFirewall.DataSource = rules;
            }
            catch (Exception ex)
            {
                MessageBox.Show("重新整理失敗: " + ex.Message);
            }
            finally
            {
                HideLoading();
            }
        }

        private void btnFirewallApply_Click(object sender, EventArgs e)
        {
            if (dataGridViewFirewall.DataSource is List<FirewallRuleInfo> list)
            {
                var toApply = list.FindAll(x => x.Apply && (x.CompareResult == "新增" || x.CompareResult == "不同"));
                if (toApply.Count == 0)
                {
                    MessageBox.Show("請勾選要套用的規則");
                    return;
                }
                try
                {
                    ShowLoading();
                    foreach (var rule in toApply)
                    {
                        try
                        {
                            string cmd = $"advfirewall firewall add rule name=\"{rule.Name}\" dir={rule.Direction?.ToLower()} action={rule.Action?.ToLower()} profile={rule.Profile?.ToLower()} protocol={(string.IsNullOrEmpty(rule.Protocol)?"any":rule.Protocol.ToLower())} ";
                            if (!string.IsNullOrEmpty(rule.LocalPort)) cmd += $"localport={rule.LocalPort} ";
                            if (!string.IsNullOrEmpty(rule.RemotePort)) cmd += $"remoteport={rule.RemotePort} ";
                            if (!string.IsNullOrEmpty(rule.Program)) cmd += $"program=\"{rule.Program}\" ";
                            if (!string.IsNullOrEmpty(rule.Service)) cmd += $"service=\"{rule.Service}\" ";
                            if (!string.IsNullOrEmpty(rule.LocalAddress)) cmd += $"localip={rule.LocalAddress} ";
                            if (!string.IsNullOrEmpty(rule.RemoteAddress)) cmd += $"remoteip={rule.RemoteAddress} ";
                            var psi = new System.Diagnostics.ProcessStartInfo("netsh", cmd)
                            {
                                CreateNoWindow = true,
                                UseShellExecute = false
                            };
                            var proc = System.Diagnostics.Process.Start(psi);
                            proc.WaitForExit();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"套用規則 {rule.Name} 失敗: {ex.Message}");
                        }
                    }
                    MessageBox.Show("套用完成");
                }
                finally
                {
                    HideLoading();
                }
            }
        }

        private void btnBackupServiceFolders_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedServiceItems();
            if (selected.Count == 0)
            {
                MessageBox.Show("請先查詢服務並選擇要備份的服務");
                return;
            }
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "請選擇備份目的資料夾";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    string backupRoot = dialog.SelectedPath;
                    try
                    {
                        ShowLoading();
                        _serviceManager.BackupServiceFolders(selected, backupRoot);
                        MessageBox.Show("備份完成");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"備份失敗: {ex.Message}");
                    }
                    finally
                    {
                        HideLoading();
                    }
                }
            }
        }
    }
}
