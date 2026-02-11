using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Forms;

using ITE2ToolLib;
using ITE2ToolLib.Managers;
using ITE2ToolLib.Models;

namespace Ite2InstallTool
{
    public partial class MainForm : Form
    {
        private const string ServiceActionStart = "start";
        private const string ServiceActionRestart = "restart";
        private const string ServiceActionBackup = "backup";
        private const string ServiceActionExplorer = "explorer";
        private const string FolderBrowserDialogDescription = "請選擇備份目的資料夾";
        private const string DefaultDeployFolderName = "Deploy";

        private readonly ConfigCompareManager _configCompareManager = new ConfigCompareManager();
        private readonly ServiceManager _serviceManager = new ServiceManager();
        private readonly IisManager _iisManager = new IisManager();
        private readonly FirewallManager _firewallManager = new FirewallManager();

        private readonly ContextMenuStrip serviceContextMenu;
        private readonly Timer servicePendingTimer = new Timer();
        private int? lastServiceScrollIndex = null;
        private readonly List<string> pendingServiceNames = new List<string>();

        private readonly ContextMenuStrip iisContextMenu;
        private readonly Timer iisPendingTimer = new Timer();
        private int? lastIISScrollIndex = null;
        private readonly List<string> pendingIISSiteNames = new List<string>();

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

            // 服務右鍵選單
            serviceContextMenu = new ContextMenuStrip();
            serviceContextMenu.Items.Add("啟動", null, (s, e) => ServiceContextMenuAction(ServiceActionStart));
            serviceContextMenu.Items.Add("停止", null, (s, e) => ServiceContextMenuAction("stop"));
            serviceContextMenu.Items.Add("重啟", null, (s, e) => ServiceContextMenuAction(ServiceActionRestart));
            serviceContextMenu.Items.Add("備份", null, (s, e) => ServiceContextMenuAction(ServiceActionBackup));
            serviceContextMenu.Items.Add("開啟資料夾", null, (s, e) => ServiceContextMenuAction(ServiceActionExplorer));
            dataGridViewService.ContextMenuStrip = serviceContextMenu;
            dataGridViewService.MouseDown += DataGridViewService_MouseDown;

            // PENDING timer
            servicePendingTimer.Interval = 1000;
            servicePendingTimer.Tick += ServicePendingTimer_Tick;

            // IIS 右鍵選單
            iisContextMenu = new ContextMenuStrip();
            iisContextMenu.Items.Add("啟動", null, (s, e) => IISContextMenuAction(ServiceActionStart));
            iisContextMenu.Items.Add("停止", null, (s, e) => IISContextMenuAction("stop"));
            iisContextMenu.Items.Add("重啟", null, (s, e) => IISContextMenuAction(ServiceActionRestart));
            iisContextMenu.Items.Add("備份", null, (s, e) => IISContextMenuAction(ServiceActionBackup));
            iisContextMenu.Items.Add("開啟資料夾", null, (s, e) => IISContextMenuAction(ServiceActionExplorer));
            dataGridViewIIS.ContextMenuStrip = iisContextMenu;
            dataGridViewIIS.MouseDown += DataGridViewIIS_MouseDown;

            // IIS PENDING timer
            iisPendingTimer.Interval = 1000;
            iisPendingTimer.Tick += IISPendingTimer_Tick;

            // 路徑輸入框提示文字
            SetPlaceholder(txtFolderPath, "在此貼上或輸入資料夾路徑...");

            // Config 比對分頁初始化
            SetPlaceholder(txtLeftLabel, "A 機（例：正式區）");
            SetPlaceholder(txtRightLabel, "B 機（例：測試區）");
        }

        private static void SetPlaceholder(TextBox textBox, string placeholder)
        {
            textBox.Text = placeholder;
            textBox.ForeColor = System.Drawing.Color.Gray;
            textBox.Enter += (s, e) =>
            {
                if (textBox.Text == placeholder)
                {
                    textBox.Text = "";
                    textBox.ForeColor = System.Drawing.Color.Black;
                }
            };
            textBox.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    textBox.Text = placeholder;
                    textBox.ForeColor = System.Drawing.Color.Gray;
                }
            };
        }

        private void LoadServiceListToGrid()
        {
            var list = _serviceManager.LoadIte2Services();
            dataGridViewService.DataSource = new SortableBindingList<ServiceInfo>(list);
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

        private static void dataGridViewFirewall_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null) return;
            var dataItem = grid.Rows[e.RowIndex].DataBoundItem as FirewallRuleInfo;
            if (dataItem != null)
            {
                System.Drawing.Color bgColor;
                if (dataItem.CompareResult == FirewallManager.CompareResultNew)
                    bgColor = System.Drawing.Color.LightGreen; // 新增
                else if (dataItem.CompareResult == FirewallManager.CompareResultDifferent)
                    bgColor = System.Drawing.Color.Khaki; // 不同
                else if (dataItem.CompareResult == FirewallManager.CompareResultExtra)
                    bgColor = System.Drawing.Color.LightCoral; // 多餘
                else
                    bgColor = System.Drawing.Color.White;
                grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = bgColor;
            }
        }

        private async void btnBrowse_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                // 如果清單中有選取的路徑，就從那個路徑開始瀏覽
                if (listFolders.SelectedItem != null)
                {
                    string selectedPath = listFolders.SelectedItem.ToString();
                    if (Directory.Exists(selectedPath))
                        dialog.SelectedPath = selectedPath;
                }
                else if (listFolders.Items.Count > 0)
                {
                    // 否則使用清單中最後一個路徑
                    string lastPath = listFolders.Items[listFolders.Items.Count - 1].ToString();
                    if (Directory.Exists(lastPath))
                        dialog.SelectedPath = lastPath;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    if (!listFolders.Items.Contains(dialog.SelectedPath))
                        listFolders.Items.Add(dialog.SelectedPath);
                    await LoadDllInfoAsync(GetAllSelectedFolders());
                }
            }
        }

        private async void btnAddPath_Click(object sender, EventArgs e)
        {
            string path = txtFolderPath.Text.Trim();
            string placeholder = "在此貼上或輸入資料夾路徑...";
            if (string.IsNullOrWhiteSpace(path) || path == placeholder)
            {
                MessageBox.Show("請輸入資料夾路徑");
                return;
            }
            if (!Directory.Exists(path))
            {
                MessageBox.Show("資料夾路徑不存在：" + path);
                return;
            }
            if (!listFolders.Items.Contains(path))
            {
                listFolders.Items.Add(path);
                txtFolderPath.Clear();
                await LoadDllInfoAsync(GetAllSelectedFolders());
            }
            else
            {
                MessageBox.Show("此路徑已在清單中");
            }
        }

        private async void btnRemovePath_Click(object sender, EventArgs e)
        {
            if (listFolders.SelectedItem != null)
            {
                listFolders.Items.Remove(listFolders.SelectedItem);
                await LoadDllInfoAsync(GetAllSelectedFolders());
            }
            else
            {
                MessageBox.Show("請先選擇要移除的路徑");
            }
        }

        private List<string> GetAllSelectedFolders()
        {
            var list = new List<string>();
            foreach (var item in listFolders.Items)
                list.Add(item.ToString());
            return list;
        }

        private async System.Threading.Tasks.Task LoadDllInfoAsync(List<string> folderPaths)
        {
            ShowLoading();
            try
            {
                var list = await System.Threading.Tasks.Task.Run(() => DllManager.CollectDllInfoFromFolders(folderPaths));
                dataGridView1.DataSource = new SortableBindingList<DllInfo>(list);
            }
            finally
            {
                HideLoading();
            }
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            if (dataGridView1.DataSource is IList<DllInfo> list && list.Count > 0)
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
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var configFiles = DllManager.CollectConfigFiles(folders);
                    if (configFiles.Count == 0)
                    {
                        MessageBox.Show("找不到任何 config、xml 或 json 檔案");
                        return;
                    }
                    DllManager.CreateConfigZip(sfd.FileName, configFiles);
                    MessageBox.Show("壓縮完成");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("壓縮失敗: " + ex.Message);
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

        private static string GetDeployFolder()
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady) continue;
                string path = Path.Combine(drive.Name, DefaultDeployFolderName);
                if (Directory.Exists(path))
                    return path;
            }
            return Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        }

        private void ServiceContextMenuAction(string action)
        {
            var selected = GetSelectedServiceItems();
            if (selected.Count == 0) return;

            switch (action)
            {
                case ServiceActionBackup:
                    BackupSelectedServices(selected);
                    return;
                case ServiceActionExplorer:
                    OpenServiceFolders(selected);
                    return;
                default:
                    ExecuteServiceAction(selected, action);
                    break;
            }
        }

        private void BackupSelectedServices(List<ServiceInfo> selected)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = FolderBrowserDialogDescription;
                dialog.SelectedPath = GetDeployFolder();
                if (dialog.ShowDialog() != DialogResult.OK) return;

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

        private static void OpenServiceFolders(List<ServiceInfo> selected)
        {
            // 使用 LINQ 的 Where 先把「有效且存在」的項目過濾出來
            var validServices = selected.Where(svc => !string.IsNullOrWhiteSpace(svc.InstallPath)
                && File.Exists(svc.InstallPath));

            // 過濾後的結果執行動作
            foreach (var svc in validServices)
            {
                Process.Start("explorer.exe", $"/select,\"{svc.InstallPath}\"");
            }
        }

        private void ExecuteServiceAction(List<ServiceInfo> selected, string action)
        {
            // 1. 投影 (Select)：把所有選中的服務名稱拿出來
            var servicesNames = selected.Select(svc => svc.ServiceName).ToList();

            // 2. 批次處理集合 (AddRange)：一次性更新 Pending 列表
            pendingServiceNames.Clear();
            pendingServiceNames.AddRange(servicesNames);

            foreach (var name in servicesNames)
            {
                switch (action)
                {
                    case ServiceActionStart:
                        ServiceManager.StartService(name);
                        break;
                    case "stop":
                        ServiceManager.StopService(name);
                        break;
                    case ServiceActionRestart:
                        ServiceManager.RestartService(name);
                        break;
                }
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

            // 檢查是否有 PENDING 狀態的服務
            bool hasPending = HasPendingService();

            if (hasPending)
                servicePendingTimer.Start();
            else
                servicePendingTimer.Stop();
        }

        private bool HasPendingService()
        {
            foreach (DataGridViewRow row in dataGridViewService.Rows)
            {
                if (row.DataBoundItem is ServiceInfo info &&
                    pendingServiceNames.Contains(info.ServiceName) &&
                    info.Status != "Running" && info.Status != "Stopped")
                {
                    return true;
                }
            }
            return false;
        }

        private void ServicePendingTimer_Tick(object sender, EventArgs e)
        {
            RefreshServiceListAndCheckPending();
        }

        private void btnStartService_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedServiceItems();

            // 1. 執行動作並記錄結果 (這一步最關鍵)
            // 我們把「執行 StartService」的結果直接封裝成一個包含狀態的列表
            var results = selected.Select(svc => new {
                Name = svc.ServiceName,
                IsStarted = ServiceManager.StartService(svc.ServiceName)
            }).ToList();

            // 2. 利用 LINQ 的 Where 進行精準分類
            pendingServiceNames.Clear();
            pendingServiceNames.AddRange(results.Where(r => r.IsStarted).Select(r => r.Name));

            var failed = results.Where(r => !r.IsStarted).Select(r => r.Name).ToList();

            // 3. UI 更新與提示
            RefreshServiceListAndCheckPending();

            if (failed.Any())
                MessageBox.Show("以下服務啟動失敗 (其餘已嘗試繼續):\n" + string.Join("\n", failed));
        }
        private void btnStopService_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedServiceItems();
            pendingServiceNames.Clear();

            // 1. 先執行動作，並將結果存成一個暫存列表（包含名稱與是否成功）
            var results = selected.Select(svc => new {
                Name = svc.ServiceName,
                IsSuccess = ServiceManager.StopService(svc.ServiceName)
            }).ToList();

            pendingServiceNames.AddRange(results.Where(r => r.IsSuccess).Select(r => r.Name));
            var failed = results.Where(r => !r.IsSuccess).Select(r => r.Name).ToList();

            RefreshServiceListAndCheckPending();

            if (failed.Any())
                MessageBox.Show("以下服務停止失敗 (其餘已嘗試繼續):\n" + string.Join("\n", failed));
        }

        private void btnChangeStartType_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedServiceItems();
            if (!(comboBoxStartType.SelectedItem is ServiceStartType newType)) return;

            // 使用 LINQ Select 搭配本地函數處理每個服務
            var failed = selected
                .Select(svc => TrySetStartType(svc.ServiceName, newType))
                .Where(error => error != null)
                .ToList();

            LoadServiceListToGrid();

            if (failed.Any())
            {
                MessageBox.Show("以下服務修改啟動類型失敗:\n" + string.Join("\n", failed));
            }

            // 本地函數：嘗試設定啟動類型，失敗時回傳錯誤訊息
            string TrySetStartType(string serviceName, ServiceStartType startType)
            {
                try
                {
                    ServiceManager.SetServiceStartType(serviceName, startType);
                    return null;
                }
                catch (Exception ex)
                {
                    return $"{serviceName}: {ex.Message}";
                }
            }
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
                dataGridViewIIS.DataSource = new SortableBindingList<IisInfo>(list);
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
                dataGridViewAppPool.DataSource = new SortableBindingList<IisInfo>(pools);
            }
            catch (Exception ex)
            {
                MessageBox.Show("AppPool 載入失敗: " + ex.Message);
            }
        }

        private List<IisInfo> GetSelectedIISItems()
        {
            var result = new List<IisInfo>();
            foreach (DataGridViewRow row in dataGridViewIIS.SelectedRows)
            {
                if (row.DataBoundItem is IisInfo info)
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
                    IisManager.StartSite(item.Name);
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
                    IisManager.StopSite(item.Name);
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

            switch (action)
            {
                case ServiceActionBackup:
                    BackupSelectedIISItems(selected);
                    return;
                case ServiceActionExplorer:
                    OpenIISFolders(selected);
                    return;
                default:
                    ExecuteIISSiteAction(selected, action);
                    break;
            }
        }

        private void BackupSelectedIISItems(List<IisInfo> selected)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = FolderBrowserDialogDescription;
                dialog.SelectedPath = GetDeployFolder();
                if (dialog.ShowDialog() != DialogResult.OK) return;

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

        private static void OpenIISFolders(List<IisInfo> selected)
        {
            var validFolders = selected.Where(item => !string.IsNullOrWhiteSpace(item.PhysicalPath)
                                           && Directory.Exists(item.PhysicalPath));

            // 針對篩選後的結果執行開啟資料夾的動作
            foreach (var item in validFolders)
            {
                Process.Start("explorer.exe", item.PhysicalPath);
            }
        }

        private void ExecuteIISSiteAction(List<IisInfo> selected, string action)
        {
            // 1. 先找出所有類型為 "Site" 的項目
            var siteNames = selected
                .Where(x => x.Type == "Site")
                .Select(x => x.Name)
                .ToList();

            if (!siteNames.Any()) return;

            // 2. 使用 Select 提取 Name，並一次性加入 pending 列表 (簡化 Loop)
            pendingIISSiteNames.Clear();
            pendingIISSiteNames.AddRange(siteNames);

            // 3. 執行具體動作
            foreach (var name in siteNames)
            {
                switch (action)
                {
                    case ServiceActionStart:
                        IisManager.StartSite(name);
                        break;
                    case "stop":
                        IisManager.StopSite(name);
                        break;
                    case ServiceActionRestart:
                        IisManager.RestartSite(name);
                        break;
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
            dataGridViewIIS.DataSource = new SortableBindingList<IisInfo>(list);
            // 還原滾動條
            if (lastIISScrollIndex.HasValue && dataGridViewIIS.Rows.Count > lastIISScrollIndex.Value)
                dataGridViewIIS.FirstDisplayedScrollingRowIndex = lastIISScrollIndex.Value;
            dataGridViewIIS.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
            // 檢查是否有 PENDING 狀態的站點
            bool hasPending = HasPendingIISSite();
            if (hasPending)
                iisPendingTimer.Start();
            else
                iisPendingTimer.Stop();
        }

        private bool HasPendingIISSite()
        {
            foreach (DataGridViewRow row in dataGridViewIIS.Rows)
            {
                if (row.DataBoundItem is IisInfo info &&
                    pendingIISSiteNames.Contains(info.Name) &&
                    info.Type == "Site" &&
                    info.Status != "Started" && info.Status != "Stopped")
                {
                    return true;
                }
            }
            return false;
        }

        private void IISPendingTimer_Tick(object sender, EventArgs e)
        {
            RefreshIISListAndCheckPending();
        }

        private List<IisInfo> GetSelectedAppPoolItems()
        {
            var result = new List<IisInfo>();
            foreach (DataGridViewRow row in dataGridViewAppPool.SelectedRows)
            {
                if (row.DataBoundItem is IisInfo info)
                    result.Add(info);
            }
            return result;
        }

        private void btnAppPoolStart_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedAppPoolItems();
            foreach (var item in selected)
            {
                IisManager.StartAppPool(item.Name);
            }
            btnAppPoolRefresh_Click(sender, e);
        }

        private void btnAppPoolStop_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedAppPoolItems();
            foreach (var item in selected)
            {
                IisManager.StopAppPool(item.Name);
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
                dialog.Description = FolderBrowserDialogDescription;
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
            if (dataGridViewIIS.DataSource is IList<IisInfo> list && list.Count > 0)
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
            if (grid == null) return;
            var info = grid.Rows[e.RowIndex].DataBoundItem as IisInfo;
            if (info != null)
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
            var info = dataGridViewIIS.SelectedRows[0].DataBoundItem as IisInfo;
            if (info == null)
            {
                MessageBox.Show("選取的資料無法解析為 IisInfo");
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
                DllManager.CollectDllAndExeInfoFromFolder(info.PhysicalPath));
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
            var ofd = new OpenFileDialog { Filter = "防火牆備份 (*.fwbak)|*.fwbak" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    ShowLoading();
                    var current = await System.Threading.Tasks.Task.Run(() => _firewallManager.GetCurrentFirewallRules());
                    var backup = await System.Threading.Tasks.Task.Run(() => _firewallManager.LoadFirewallRulesFromCsv(ofd.FileName));
                    var compare = FirewallManager.CompareFirewallRules(current, backup);
                    dataGridViewFirewall.DataSource = new SortableBindingList<FirewallRuleInfo>(compare);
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

        private async void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 防火牆分頁
            if (tabControl1.SelectedTab == tabPageFirewall)
            {
                try
                {
                    ShowLoading();
                    var rules = await System.Threading.Tasks.Task.Run(() => _firewallManager.GetCurrentFirewallRules());
                    dataGridViewFirewall.DataSource = new SortableBindingList<FirewallRuleInfo>(rules);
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
            if (dataGridViewService.DataSource is IList<ServiceInfo> list && list.Count > 0)
            {
                var sfd = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv" };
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
                dataGridViewFirewall.DataSource = new SortableBindingList<FirewallRuleInfo>(rules);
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
            if (dataGridViewFirewall.DataSource is IList<FirewallRuleInfo> list)
            {
                var toApply = list.Where(x => x.Apply &&
                    (x.CompareResult == FirewallManager.CompareResultNew ||
                     x.CompareResult == FirewallManager.CompareResultDifferent)).ToList();

                if (toApply.Count == 0)
                {
                    MessageBox.Show("請勾選要套用的規則");
                    return;
                }
                try
                {
                    ShowLoading();
                    var failedRules = new List<string>();
                    foreach (var rule in toApply)
                    {
                        if (!ApplyFirewallRule(rule, out string errorMsg))
                        {
                            failedRules.Add($"{rule.Name}: {errorMsg}");
                        }
                    }
                    if (failedRules.Count > 0)
                    {
                        MessageBox.Show($"部分規則套用失敗:\n{string.Join("\n", failedRules)}");
                    }
                    else
                    {
                        MessageBox.Show("套用完成");
                    }
                }
                finally
                {
                    HideLoading();
                }
            }
        }

        /// <summary>
        /// 安全地套用防火牆規則，防止命令注入
        /// </summary>
        private static bool ApplyFirewallRule(FirewallRuleInfo rule, out string errorMsg)
        {
            errorMsg = null;
            try
            {
                // 驗證並清理輸入值，防止命令注入
                string name = SanitizeNetshParam(rule.Name);
                string direction = SanitizeNetshValue(rule.Direction?.ToLower(), new[] { "in", "out" }, "in");
                string action = SanitizeNetshValue(rule.Action?.ToLower(), new[] { "allow", "block" }, "allow");
                string profile = SanitizeNetshValue(rule.Profile?.ToLower(), new[] { "domain", "private", "public", "any" }, "any");
                string protocol = SanitizeNetshValue(rule.Protocol?.ToLower(), new[] { "tcp", "udp", "icmpv4", "icmpv6", "any" }, "any");

                var args = new List<string>
                {
                    "advfirewall", "firewall", "add", "rule",
                    $"name=\"{name}\"",
                    $"dir={direction}",
                    $"action={action}",
                    $"profile={profile}",
                    $"protocol={protocol}"
                };

                // 只允許數字和逗號的連接埠
                if (!string.IsNullOrEmpty(rule.LocalPort) && IsValidPort(rule.LocalPort))
                    args.Add($"localport={rule.LocalPort}");
                if (!string.IsNullOrEmpty(rule.RemotePort) && IsValidPort(rule.RemotePort))
                    args.Add($"remoteport={rule.RemotePort}");

                // 路徑需要額外處理
                if (!string.IsNullOrEmpty(rule.Program))
                    args.Add($"program=\"{SanitizeNetshParam(rule.Program)}\"");
                if (!string.IsNullOrEmpty(rule.Service))
                    args.Add($"service=\"{SanitizeNetshParam(rule.Service)}\"");

                // IP 地址驗證
                if (!string.IsNullOrEmpty(rule.LocalAddress) && IsValidIpSpec(rule.LocalAddress))
                    args.Add($"localip={rule.LocalAddress}");
                if (!string.IsNullOrEmpty(rule.RemoteAddress) && IsValidIpSpec(rule.RemoteAddress))
                    args.Add($"remoteip={rule.RemoteAddress}");

                var psi = new ProcessStartInfo("netsh", string.Join(" ", args))
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardError = true
                };

                using (var proc = Process.Start(psi))
                {
                    string err = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();
                    if (proc.ExitCode != 0)
                    {
                        errorMsg = string.IsNullOrEmpty(err) ? $"Exit code {proc.ExitCode}" : err.Trim();
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        private static string SanitizeNetshParam(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            // 移除可能導致命令注入的字符
            return value.Replace("\"", "").Replace("&", "").Replace("|", "").Replace(";", "").Replace("`", "");
        }

        private static string SanitizeNetshValue(string value, string[] allowedValues, string defaultValue)
        {
            if (string.IsNullOrEmpty(value)) return defaultValue;
            return allowedValues.Contains(value) ? value : defaultValue;
        }

        private static bool IsValidPort(string port)
        {
            // 只允許數字、逗號、連字號（範圍）
            return System.Text.RegularExpressions.Regex.IsMatch(port, @"^[\d,\-]+$");
        }

        private static bool IsValidIpSpec(string ip)
        {
            // 允許 IP 地址、CIDR、逗號分隔、any、localsubnet 等
            return System.Text.RegularExpressions.Regex.IsMatch(ip, @"^[\d\.\-,/:a-zA-Z]+$");
        }

        private void btnBackupServiceFolders_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedServiceItems();
            if (selected.Count == 0)
            {
                MessageBox.Show("請先查詢服務並選擇要備份的服務");
                return;
            }
            var dialog = new FolderBrowserDialog();
            dialog.Description = FolderBrowserDialogDescription;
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

        private void comboBoxStartType_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        // ============================================================
        // Config 比對分頁
        // ============================================================

        private void btnSelectLeftFile_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Config 檔案|*.config;*.xml;*.json|所有檔案|*.*";
                ofd.Title = "選擇左側（A 機）檔案";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtLeftFilePath.Text = ofd.FileName;
                }
            }
        }

        private void btnSelectRightFile_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Config 檔案|*.config;*.xml;*.json|所有檔案|*.*";
                ofd.Title = "選擇右側（B 機）檔案";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtRightFilePath.Text = ofd.FileName;
                }
            }
        }

        private void btnCompare_Click(object sender, EventArgs e)
        {
            // 驗證檔案路徑
            string leftPath = txtLeftFilePath.Text.Trim();
            string rightPath = txtRightFilePath.Text.Trim();

            if (string.IsNullOrWhiteSpace(leftPath) || !File.Exists(leftPath))
            {
                MessageBox.Show("請選擇有效的左側（A 機）檔案");
                return;
            }
            if (string.IsNullOrWhiteSpace(rightPath) || !File.Exists(rightPath))
            {
                MessageBox.Show("請選擇有效的右側（B 機）檔案");
                return;
            }

            // 取得標籤（使用 placeholder 判斷）
            string leftPlaceholder = "A 機（例：正式區）";
            string rightPlaceholder = "B 機（例：測試區）";
            string leftLabel = (txtLeftLabel.Text == leftPlaceholder || string.IsNullOrWhiteSpace(txtLeftLabel.Text))
                ? null : txtLeftLabel.Text.Trim();
            string rightLabel = (txtRightLabel.Text == rightPlaceholder || string.IsNullOrWhiteSpace(txtRightLabel.Text))
                ? null : txtRightLabel.Text.Trim();

            try
            {
                ShowLoading();

                // 決定輸出路徑
                string outputPath = null;
                if (chkSaveReport.Checked)
                {
                    using (var sfd = new SaveFileDialog())
                    {
                        sfd.Filter = "HTML 報表|*.html";
                        sfd.FileName = $"ConfigCompare_{DateTime.Now:yyyyMMdd_HHmmss}.html";
                        if (sfd.ShowDialog() == DialogResult.OK)
                        {
                            outputPath = sfd.FileName;
                        }
                        else
                        {
                            return; // 使用者取消
                        }
                    }
                }

                string reportPath = _configCompareManager.CompareAndGenerateReport(
                    leftPath, rightPath, outputPath, leftLabel, rightLabel);

                lblCompareStatus.Text = $"✓ 報表已產生：{reportPath}";
                lblCompareStatus.ForeColor = System.Drawing.Color.Green;

                // 自動用瀏覽器開啟
                Process.Start(new ProcessStartInfo
                {
                    FileName = reportPath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"比對失敗: {ex.Message}");
                lblCompareStatus.Text = "✗ 比對失敗";
                lblCompareStatus.ForeColor = System.Drawing.Color.Red;
            }
            finally
            {
                HideLoading();
            }
        }

        private void btnSwapFiles_Click(object sender, EventArgs e)
        {
            string tempPath = txtLeftFilePath.Text;
            txtLeftFilePath.Text = txtRightFilePath.Text;
            txtRightFilePath.Text = tempPath;

            string tempLabel = txtLeftLabel.Text;
            txtLeftLabel.Text = txtRightLabel.Text;
            txtRightLabel.Text = tempLabel;
        }
    }
}