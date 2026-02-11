using System;
using System.Windows.Forms;
using ITE2ToolLib.Models;

namespace Ite2InstallTool
{
    public partial class MainForm : Form
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.ListBox listFolders;
        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.Button btnExport;
        private System.Windows.Forms.Button btnZipConfigs;
        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabPageDll;
        private System.Windows.Forms.TabPage tabPageService;
        private System.Windows.Forms.DataGridView dataGridViewService;
        private System.Windows.Forms.Button btnRefreshService;
        private System.Windows.Forms.Button btnBackupServiceFolders;
        private System.Windows.Forms.Button btnStartService;
        private System.Windows.Forms.Button btnStopService;
        private System.Windows.Forms.ComboBox comboBoxStartType;
        private System.Windows.Forms.Button btnChangeStartType;
        private System.Windows.Forms.Button btnExportServiceList;
        private System.Windows.Forms.TabPage tabPageIIS;
        private System.Windows.Forms.DataGridView dataGridViewIIS;
        private System.Windows.Forms.Button btnIISRefresh;
        private System.Windows.Forms.Button btnIISStart;
        private System.Windows.Forms.Button btnIISStop;
        private System.Windows.Forms.Button btnIISBackup;
        private System.Windows.Forms.Button btnExportIISList;
        private System.Windows.Forms.Button btnShowCodeFiles;
        private System.Windows.Forms.TabPage tabPageFirewall;
        private System.Windows.Forms.DataGridView dataGridViewFirewall;
        private System.Windows.Forms.Button btnFirewallBackup;
        private System.Windows.Forms.Button btnFirewallLoadCompare;
        private System.Windows.Forms.Button btnFirewallApply;
        private System.Windows.Forms.Button btnFirewallRefresh;
        private System.Windows.Forms.TabPage tabPageAppPool;
        private System.Windows.Forms.DataGridView dataGridViewAppPool;
        private System.Windows.Forms.Button btnAppPoolRefresh;
        private System.Windows.Forms.Button btnAppPoolStart;
        private System.Windows.Forms.Button btnAppPoolStop;
        private System.Windows.Forms.Panel loadingPanel;
        private System.Windows.Forms.Label loadingLabel;
        private System.Windows.Forms.ProgressBar progressBarLoading;
        private System.Windows.Forms.Label lblFolderList;
        private System.Windows.Forms.TextBox txtFolderPath;
        private System.Windows.Forms.Button btnAddPath;
        private System.Windows.Forms.Button btnRemovePath;

        // Config 比對分頁控制項
        private System.Windows.Forms.TabPage tabPageConfigCompare;
        private System.Windows.Forms.Label lblLeftFile;
        private System.Windows.Forms.TextBox txtLeftFilePath;
        private System.Windows.Forms.Button btnSelectLeftFile;
        private System.Windows.Forms.Label lblRightFile;
        private System.Windows.Forms.TextBox txtRightFilePath;
        private System.Windows.Forms.Button btnSelectRightFile;
        private System.Windows.Forms.Label lblLeftLabel;
        private System.Windows.Forms.TextBox txtLeftLabel;
        private System.Windows.Forms.Label lblRightLabel;
        private System.Windows.Forms.TextBox txtRightLabel;
        private System.Windows.Forms.Button btnCompare;
        private System.Windows.Forms.Button btnSwapFiles;
        private System.Windows.Forms.CheckBox chkSaveReport;
        private System.Windows.Forms.Label lblCompareStatus;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.btnBrowse = new System.Windows.Forms.Button();
            this.listFolders = new System.Windows.Forms.ListBox();
            this.dataGridView1 = new System.Windows.Forms.DataGridView();
            this.btnExport = new System.Windows.Forms.Button();
            this.btnZipConfigs = new System.Windows.Forms.Button();
            this.tabControl1 = new System.Windows.Forms.TabControl();
            this.tabPageService = new System.Windows.Forms.TabPage();
            this.dataGridViewService = new System.Windows.Forms.DataGridView();
            this.btnRefreshService = new System.Windows.Forms.Button();
            this.btnBackupServiceFolders = new System.Windows.Forms.Button();
            this.btnStartService = new System.Windows.Forms.Button();
            this.btnStopService = new System.Windows.Forms.Button();
            this.comboBoxStartType = new System.Windows.Forms.ComboBox();
            this.btnChangeStartType = new System.Windows.Forms.Button();
            this.btnExportServiceList = new System.Windows.Forms.Button();
            this.tabPageIIS = new System.Windows.Forms.TabPage();
            this.dataGridViewIIS = new System.Windows.Forms.DataGridView();
            this.btnIISRefresh = new System.Windows.Forms.Button();
            this.btnIISStart = new System.Windows.Forms.Button();
            this.btnIISStop = new System.Windows.Forms.Button();
            this.btnIISBackup = new System.Windows.Forms.Button();
            this.btnExportIISList = new System.Windows.Forms.Button();
            this.btnShowCodeFiles = new System.Windows.Forms.Button();
            this.tabPageAppPool = new System.Windows.Forms.TabPage();
            this.dataGridViewAppPool = new System.Windows.Forms.DataGridView();
            this.btnAppPoolRefresh = new System.Windows.Forms.Button();
            this.btnAppPoolStart = new System.Windows.Forms.Button();
            this.btnAppPoolStop = new System.Windows.Forms.Button();
            this.tabPageFirewall = new System.Windows.Forms.TabPage();
            this.dataGridViewFirewall = new System.Windows.Forms.DataGridView();
            this.btnFirewallBackup = new System.Windows.Forms.Button();
            this.btnFirewallLoadCompare = new System.Windows.Forms.Button();
            this.btnFirewallApply = new System.Windows.Forms.Button();
            this.btnFirewallRefresh = new System.Windows.Forms.Button();
            this.tabPageDll = new System.Windows.Forms.TabPage();
            this.tabPageConfigCompare = new System.Windows.Forms.TabPage();
            this.lblFolderList = new System.Windows.Forms.Label();
            this.btnRemovePath = new System.Windows.Forms.Button();
            this.txtFolderPath = new System.Windows.Forms.TextBox();
            this.btnAddPath = new System.Windows.Forms.Button();
            this.loadingPanel = new System.Windows.Forms.Panel();
            this.loadingLabel = new System.Windows.Forms.Label();
            this.progressBarLoading = new System.Windows.Forms.ProgressBar();
            // Config 比對控制項
            this.lblLeftFile = new System.Windows.Forms.Label();
            this.txtLeftFilePath = new System.Windows.Forms.TextBox();
            this.btnSelectLeftFile = new System.Windows.Forms.Button();
            this.lblRightFile = new System.Windows.Forms.Label();
            this.txtRightFilePath = new System.Windows.Forms.TextBox();
            this.btnSelectRightFile = new System.Windows.Forms.Button();
            this.lblLeftLabel = new System.Windows.Forms.Label();
            this.txtLeftLabel = new System.Windows.Forms.TextBox();
            this.lblRightLabel = new System.Windows.Forms.Label();
            this.txtRightLabel = new System.Windows.Forms.TextBox();
            this.btnCompare = new System.Windows.Forms.Button();
            this.btnSwapFiles = new System.Windows.Forms.Button();
            this.chkSaveReport = new System.Windows.Forms.CheckBox();
            this.lblCompareStatus = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).BeginInit();
            this.tabControl1.SuspendLayout();
            this.tabPageService.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewService)).BeginInit();
            this.tabPageIIS.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewIIS)).BeginInit();
            this.tabPageAppPool.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewAppPool)).BeginInit();
            this.tabPageFirewall.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewFirewall)).BeginInit();
            this.tabPageDll.SuspendLayout();
            this.tabPageConfigCompare.SuspendLayout();
            this.loadingPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnBrowse
            // 
            this.btnBrowse.Location = new System.Drawing.Point(753, 23);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.Size = new System.Drawing.Size(80, 27);
            this.btnBrowse.TabIndex = 0;
            this.btnBrowse.Text = "瀏覽...";
            this.btnBrowse.UseVisualStyleBackColor = true;
            this.btnBrowse.Click += new System.EventHandler(this.btnBrowse_Click);
            // 
            // listFolders
            // 
            this.listFolders.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.listFolders.FormattingEnabled = true;
            this.listFolders.Location = new System.Drawing.Point(13, 23);
            this.listFolders.Name = "listFolders";
            this.listFolders.ScrollAlwaysVisible = true;
            this.listFolders.Size = new System.Drawing.Size(734, 54);
            this.listFolders.TabIndex = 5;
            // 
            // dataGridView1
            // 
            this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView1.Location = new System.Drawing.Point(13, 113);
            this.dataGridView1.Name = "dataGridView1";
            this.dataGridView1.RowHeadersWidth = 62;
            this.dataGridView1.RowTemplate.Height = 24;
            this.dataGridView1.Size = new System.Drawing.Size(1000, 387);
            this.dataGridView1.TabIndex = 2;
            // 
            // btnExport
            // 
            this.btnExport.Location = new System.Drawing.Point(867, 507);
            this.btnExport.Name = "btnExport";
            this.btnExport.Size = new System.Drawing.Size(133, 27);
            this.btnExport.TabIndex = 3;
            this.btnExport.Text = "匯出";
            this.btnExport.UseVisualStyleBackColor = true;
            this.btnExport.Click += new System.EventHandler(this.btnExport_Click);
            // 
            // btnZipConfigs
            // 
            this.btnZipConfigs.Location = new System.Drawing.Point(13, 507);
            this.btnZipConfigs.Name = "btnZipConfigs";
            this.btnZipConfigs.Size = new System.Drawing.Size(133, 27);
            this.btnZipConfigs.TabIndex = 4;
            this.btnZipConfigs.Text = "壓縮設定檔";
            this.btnZipConfigs.UseVisualStyleBackColor = true;
            this.btnZipConfigs.Click += new System.EventHandler(this.btnZipConfigs_Click);
            // 
            // tabControl1
            // 
            this.tabControl1.Controls.Add(this.tabPageService);
            this.tabControl1.Controls.Add(this.tabPageIIS);
            this.tabControl1.Controls.Add(this.tabPageAppPool);
            this.tabControl1.Controls.Add(this.tabPageFirewall);
            this.tabControl1.Controls.Add(this.tabPageConfigCompare);
            this.tabControl1.Controls.Add(this.tabPageDll);
            this.tabControl1.Location = new System.Drawing.Point(7, 17);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.SelectedIndex = 0;
            this.tabControl1.Size = new System.Drawing.Size(1053, 560);
            this.tabControl1.TabIndex = 100;
            // 
            // tabPageService
            // 
            this.tabPageService.AutoScroll = true;
            this.tabPageService.Controls.Add(this.dataGridViewService);
            this.tabPageService.Controls.Add(this.btnRefreshService);
            this.tabPageService.Controls.Add(this.btnBackupServiceFolders);
            this.tabPageService.Controls.Add(this.btnStartService);
            this.tabPageService.Controls.Add(this.btnStopService);
            this.tabPageService.Controls.Add(this.comboBoxStartType);
            this.tabPageService.Controls.Add(this.btnChangeStartType);
            this.tabPageService.Controls.Add(this.btnExportServiceList);
            this.tabPageService.Location = new System.Drawing.Point(4, 23);
            this.tabPageService.Name = "tabPageService";
            this.tabPageService.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageService.Size = new System.Drawing.Size(1045, 533);
            this.tabPageService.TabIndex = 1;
            this.tabPageService.Text = "服務狀態";
            this.tabPageService.UseVisualStyleBackColor = true;
            // 
            // dataGridViewService
            // 
            this.dataGridViewService.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewService.Location = new System.Drawing.Point(13, 47);
            this.dataGridViewService.Name = "dataGridViewService";
            this.dataGridViewService.RowHeadersWidth = 62;
            this.dataGridViewService.RowTemplate.Height = 24;
            this.dataGridViewService.Size = new System.Drawing.Size(1000, 467);
            this.dataGridViewService.TabIndex = 0;
            this.dataGridViewService.SelectionChanged += new System.EventHandler(this.dataGridViewService_SelectionChanged);
            // 
            // btnRefreshService
            // 
            this.btnRefreshService.Location = new System.Drawing.Point(13, 13);
            this.btnRefreshService.Name = "btnRefreshService";
            this.btnRefreshService.Size = new System.Drawing.Size(120, 27);
            this.btnRefreshService.TabIndex = 1;
            this.btnRefreshService.Text = "重新整理";
            this.btnRefreshService.UseVisualStyleBackColor = true;
            this.btnRefreshService.Click += new System.EventHandler(this.btnRefreshService_Click);
            // 
            // btnBackupServiceFolders
            // 
            this.btnBackupServiceFolders.Location = new System.Drawing.Point(147, 13);
            this.btnBackupServiceFolders.Name = "btnBackupServiceFolders";
            this.btnBackupServiceFolders.Size = new System.Drawing.Size(167, 27);
            this.btnBackupServiceFolders.TabIndex = 2;
            this.btnBackupServiceFolders.Text = "備份服務資料夾";
            this.btnBackupServiceFolders.UseVisualStyleBackColor = true;
            this.btnBackupServiceFolders.Click += new System.EventHandler(this.btnBackupServiceFolders_Click);
            // 
            // btnStartService
            // 
            this.btnStartService.Location = new System.Drawing.Point(327, 13);
            this.btnStartService.Name = "btnStartService";
            this.btnStartService.Size = new System.Drawing.Size(100, 27);
            this.btnStartService.TabIndex = 3;
            this.btnStartService.Text = "啟動服務";
            this.btnStartService.UseVisualStyleBackColor = true;
            this.btnStartService.Click += new System.EventHandler(this.btnStartService_Click);
            // 
            // btnStopService
            // 
            this.btnStopService.Location = new System.Drawing.Point(440, 13);
            this.btnStopService.Name = "btnStopService";
            this.btnStopService.Size = new System.Drawing.Size(100, 27);
            this.btnStopService.TabIndex = 4;
            this.btnStopService.Text = "停止服務";
            this.btnStopService.UseVisualStyleBackColor = true;
            this.btnStopService.Click += new System.EventHandler(this.btnStopService_Click);
            // 
            // comboBoxStartType
            // 
            this.comboBoxStartType.DataSource = new ServiceStartType[] {
        ServiceStartType.Auto,
        ServiceStartType.Manual,
        ServiceStartType.Disabled};
            this.comboBoxStartType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxStartType.Location = new System.Drawing.Point(553, 17);
            this.comboBoxStartType.Margin = new System.Windows.Forms.Padding(2);
            this.comboBoxStartType.Name = "comboBoxStartType";
            this.comboBoxStartType.Size = new System.Drawing.Size(101, 21);
            this.comboBoxStartType.TabIndex = 5;
            this.comboBoxStartType.SelectedIndexChanged += new System.EventHandler(this.comboBoxStartType_SelectedIndexChanged);
            // 
            // btnChangeStartType
            // 
            this.btnChangeStartType.Location = new System.Drawing.Point(667, 15);
            this.btnChangeStartType.Margin = new System.Windows.Forms.Padding(2);
            this.btnChangeStartType.Name = "btnChangeStartType";
            this.btnChangeStartType.Size = new System.Drawing.Size(100, 24);
            this.btnChangeStartType.TabIndex = 6;
            this.btnChangeStartType.Text = "變更啟動類型";
            this.btnChangeStartType.UseVisualStyleBackColor = true;
            this.btnChangeStartType.Click += new System.EventHandler(this.btnChangeStartType_Click);
            // 
            // btnExportServiceList
            // 
            this.btnExportServiceList.Location = new System.Drawing.Point(13, 533);
            this.btnExportServiceList.Margin = new System.Windows.Forms.Padding(2);
            this.btnExportServiceList.Name = "btnExportServiceList";
            this.btnExportServiceList.Size = new System.Drawing.Size(133, 27);
            this.btnExportServiceList.TabIndex = 7;
            this.btnExportServiceList.Text = "匯出服務清單";
            this.btnExportServiceList.UseVisualStyleBackColor = true;
            this.btnExportServiceList.Click += new System.EventHandler(this.btnExportServiceList_Click);
            // 
            // tabPageIIS
            // 
            this.tabPageIIS.Controls.Add(this.dataGridViewIIS);
            this.tabPageIIS.Controls.Add(this.btnIISRefresh);
            this.tabPageIIS.Controls.Add(this.btnIISStart);
            this.tabPageIIS.Controls.Add(this.btnIISStop);
            this.tabPageIIS.Controls.Add(this.btnIISBackup);
            this.tabPageIIS.Controls.Add(this.btnExportIISList);
            this.tabPageIIS.Controls.Add(this.btnShowCodeFiles);
            this.tabPageIIS.Location = new System.Drawing.Point(4, 23);
            this.tabPageIIS.Name = "tabPageIIS";
            this.tabPageIIS.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageIIS.Size = new System.Drawing.Size(1045, 533);
            this.tabPageIIS.TabIndex = 2;
            this.tabPageIIS.Text = "IIS管理";
            this.tabPageIIS.UseVisualStyleBackColor = true;
            // 
            // dataGridViewIIS
            // 
            this.dataGridViewIIS.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewIIS.Location = new System.Drawing.Point(13, 47);
            this.dataGridViewIIS.Name = "dataGridViewIIS";
            this.dataGridViewIIS.RowHeadersWidth = 62;
            this.dataGridViewIIS.RowTemplate.Height = 24;
            this.dataGridViewIIS.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewIIS.Size = new System.Drawing.Size(1000, 467);
            this.dataGridViewIIS.TabIndex = 0;
            this.dataGridViewIIS.RowPrePaint += new System.Windows.Forms.DataGridViewRowPrePaintEventHandler(this.dataGridViewIIS_RowPrePaint);
            // 
            // btnIISRefresh
            // 
            this.btnIISRefresh.Location = new System.Drawing.Point(13, 13);
            this.btnIISRefresh.Name = "btnIISRefresh";
            this.btnIISRefresh.Size = new System.Drawing.Size(100, 27);
            this.btnIISRefresh.TabIndex = 1;
            this.btnIISRefresh.Text = "重新整理";
            this.btnIISRefresh.UseVisualStyleBackColor = true;
            this.btnIISRefresh.Click += new System.EventHandler(this.btnIISRefresh_Click);
            // 
            // btnIISStart
            // 
            this.btnIISStart.Location = new System.Drawing.Point(127, 13);
            this.btnIISStart.Name = "btnIISStart";
            this.btnIISStart.Size = new System.Drawing.Size(100, 27);
            this.btnIISStart.TabIndex = 2;
            this.btnIISStart.Text = "啟動";
            this.btnIISStart.UseVisualStyleBackColor = true;
            this.btnIISStart.Click += new System.EventHandler(this.btnIISStart_Click);
            // 
            // btnIISStop
            // 
            this.btnIISStop.Location = new System.Drawing.Point(240, 13);
            this.btnIISStop.Name = "btnIISStop";
            this.btnIISStop.Size = new System.Drawing.Size(100, 27);
            this.btnIISStop.TabIndex = 3;
            this.btnIISStop.Text = "停止";
            this.btnIISStop.UseVisualStyleBackColor = true;
            this.btnIISStop.Click += new System.EventHandler(this.btnIISStop_Click);
            // 
            // btnIISBackup
            // 
            this.btnIISBackup.Location = new System.Drawing.Point(353, 13);
            this.btnIISBackup.Name = "btnIISBackup";
            this.btnIISBackup.Size = new System.Drawing.Size(100, 27);
            this.btnIISBackup.TabIndex = 4;
            this.btnIISBackup.Text = "備份";
            this.btnIISBackup.UseVisualStyleBackColor = true;
            this.btnIISBackup.Click += new System.EventHandler(this.btnIISBackup_Click);
            // 
            // btnExportIISList
            // 
            this.btnExportIISList.Location = new System.Drawing.Point(867, 533);
            this.btnExportIISList.Margin = new System.Windows.Forms.Padding(2);
            this.btnExportIISList.Name = "btnExportIISList";
            this.btnExportIISList.Size = new System.Drawing.Size(133, 27);
            this.btnExportIISList.TabIndex = 5;
            this.btnExportIISList.Text = "匯出IIS清單";
            this.btnExportIISList.UseVisualStyleBackColor = true;
            this.btnExportIISList.Click += new System.EventHandler(this.btnExportIISList_Click);
            // 
            // btnShowCodeFiles
            // 
            this.btnShowCodeFiles.Location = new System.Drawing.Point(733, 533);
            this.btnShowCodeFiles.Margin = new System.Windows.Forms.Padding(2);
            this.btnShowCodeFiles.Name = "btnShowCodeFiles";
            this.btnShowCodeFiles.Size = new System.Drawing.Size(120, 27);
            this.btnShowCodeFiles.TabIndex = 6;
            this.btnShowCodeFiles.Text = "列出DLL版本";
            this.btnShowCodeFiles.UseVisualStyleBackColor = true;
            this.btnShowCodeFiles.Click += new System.EventHandler(this.btnShowCodeFiles_Click);
            // 
            // tabPageAppPool
            // 
            this.tabPageAppPool.Controls.Add(this.dataGridViewAppPool);
            this.tabPageAppPool.Controls.Add(this.btnAppPoolRefresh);
            this.tabPageAppPool.Controls.Add(this.btnAppPoolStart);
            this.tabPageAppPool.Controls.Add(this.btnAppPoolStop);
            this.tabPageAppPool.Location = new System.Drawing.Point(4, 23);
            this.tabPageAppPool.Margin = new System.Windows.Forms.Padding(2);
            this.tabPageAppPool.Name = "tabPageAppPool";
            this.tabPageAppPool.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageAppPool.Size = new System.Drawing.Size(1045, 533);
            this.tabPageAppPool.TabIndex = 4;
            this.tabPageAppPool.Text = "IIS集區";
            this.tabPageAppPool.UseVisualStyleBackColor = true;
            // 
            // dataGridViewAppPool
            // 
            this.dataGridViewAppPool.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewAppPool.Location = new System.Drawing.Point(13, 47);
            this.dataGridViewAppPool.Margin = new System.Windows.Forms.Padding(2);
            this.dataGridViewAppPool.Name = "dataGridViewAppPool";
            this.dataGridViewAppPool.RowHeadersWidth = 62;
            this.dataGridViewAppPool.RowTemplate.Height = 24;
            this.dataGridViewAppPool.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewAppPool.Size = new System.Drawing.Size(1000, 467);
            this.dataGridViewAppPool.TabIndex = 0;
            // 
            // btnAppPoolRefresh
            // 
            this.btnAppPoolRefresh.Location = new System.Drawing.Point(13, 13);
            this.btnAppPoolRefresh.Margin = new System.Windows.Forms.Padding(2);
            this.btnAppPoolRefresh.Name = "btnAppPoolRefresh";
            this.btnAppPoolRefresh.Size = new System.Drawing.Size(100, 27);
            this.btnAppPoolRefresh.TabIndex = 1;
            this.btnAppPoolRefresh.Text = "重新整理";
            this.btnAppPoolRefresh.UseVisualStyleBackColor = true;
            this.btnAppPoolRefresh.Click += new System.EventHandler(this.btnAppPoolRefresh_Click);
            // 
            // btnAppPoolStart
            // 
            this.btnAppPoolStart.Location = new System.Drawing.Point(127, 13);
            this.btnAppPoolStart.Margin = new System.Windows.Forms.Padding(2);
            this.btnAppPoolStart.Name = "btnAppPoolStart";
            this.btnAppPoolStart.Size = new System.Drawing.Size(100, 27);
            this.btnAppPoolStart.TabIndex = 2;
            this.btnAppPoolStart.Text = "啟動";
            this.btnAppPoolStart.UseVisualStyleBackColor = true;
            this.btnAppPoolStart.Click += new System.EventHandler(this.btnAppPoolStart_Click);
            // 
            // btnAppPoolStop
            // 
            this.btnAppPoolStop.Location = new System.Drawing.Point(240, 13);
            this.btnAppPoolStop.Margin = new System.Windows.Forms.Padding(2);
            this.btnAppPoolStop.Name = "btnAppPoolStop";
            this.btnAppPoolStop.Size = new System.Drawing.Size(100, 27);
            this.btnAppPoolStop.TabIndex = 3;
            this.btnAppPoolStop.Text = "停止";
            this.btnAppPoolStop.UseVisualStyleBackColor = true;
            this.btnAppPoolStop.Click += new System.EventHandler(this.btnAppPoolStop_Click);
            // 
            // tabPageFirewall
            // 
            this.tabPageFirewall.Controls.Add(this.dataGridViewFirewall);
            this.tabPageFirewall.Controls.Add(this.btnFirewallBackup);
            this.tabPageFirewall.Controls.Add(this.btnFirewallLoadCompare);
            this.tabPageFirewall.Controls.Add(this.btnFirewallApply);
            this.tabPageFirewall.Controls.Add(this.btnFirewallRefresh);
            this.tabPageFirewall.Location = new System.Drawing.Point(4, 23);
            this.tabPageFirewall.Name = "tabPageFirewall";
            this.tabPageFirewall.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageFirewall.Size = new System.Drawing.Size(1045, 533);
            this.tabPageFirewall.TabIndex = 3;
            this.tabPageFirewall.Text = "防火牆";
            this.tabPageFirewall.UseVisualStyleBackColor = true;
            // 
            // dataGridViewFirewall
            // 
            this.dataGridViewFirewall.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewFirewall.Location = new System.Drawing.Point(13, 47);
            this.dataGridViewFirewall.Name = "dataGridViewFirewall";
            this.dataGridViewFirewall.RowHeadersWidth = 62;
            this.dataGridViewFirewall.RowTemplate.Height = 24;
            this.dataGridViewFirewall.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewFirewall.Size = new System.Drawing.Size(1000, 467);
            this.dataGridViewFirewall.TabIndex = 0;
            // 
            // btnFirewallBackup
            // 
            this.btnFirewallBackup.Location = new System.Drawing.Point(13, 13);
            this.btnFirewallBackup.Name = "btnFirewallBackup";
            this.btnFirewallBackup.Size = new System.Drawing.Size(120, 27);
            this.btnFirewallBackup.TabIndex = 1;
            this.btnFirewallBackup.Text = "備份防火牆設定";
            this.btnFirewallBackup.UseVisualStyleBackColor = true;
            this.btnFirewallBackup.Click += new System.EventHandler(this.btnFirewallBackup_Click);
            // 
            // btnFirewallLoadCompare
            // 
            this.btnFirewallLoadCompare.Location = new System.Drawing.Point(147, 13);
            this.btnFirewallLoadCompare.Name = "btnFirewallLoadCompare";
            this.btnFirewallLoadCompare.Size = new System.Drawing.Size(120, 27);
            this.btnFirewallLoadCompare.TabIndex = 2;
            this.btnFirewallLoadCompare.Text = "載入/比較備份";
            this.btnFirewallLoadCompare.UseVisualStyleBackColor = true;
            this.btnFirewallLoadCompare.Click += new System.EventHandler(this.btnFirewallLoadCompare_Click);
            // 
            // btnFirewallApply
            // 
            this.btnFirewallApply.Location = new System.Drawing.Point(280, 13);
            this.btnFirewallApply.Name = "btnFirewallApply";
            this.btnFirewallApply.Size = new System.Drawing.Size(120, 27);
            this.btnFirewallApply.TabIndex = 3;
            this.btnFirewallApply.Text = "套用選取規則";
            this.btnFirewallApply.UseVisualStyleBackColor = true;
            this.btnFirewallApply.Click += new System.EventHandler(this.btnFirewallApply_Click);
            // 
            // btnFirewallRefresh
            // 
            this.btnFirewallRefresh.Location = new System.Drawing.Point(413, 13);
            this.btnFirewallRefresh.Name = "btnFirewallRefresh";
            this.btnFirewallRefresh.Size = new System.Drawing.Size(100, 27);
            this.btnFirewallRefresh.TabIndex = 4;
            this.btnFirewallRefresh.Text = "重新整理";
            this.btnFirewallRefresh.UseVisualStyleBackColor = true;
            this.btnFirewallRefresh.Click += new System.EventHandler(this.btnFirewallRefresh_Click);
            // 
            // tabPageConfigCompare
            // 
            this.tabPageConfigCompare.Controls.Add(this.lblLeftFile);
            this.tabPageConfigCompare.Controls.Add(this.txtLeftFilePath);
            this.tabPageConfigCompare.Controls.Add(this.btnSelectLeftFile);
            this.tabPageConfigCompare.Controls.Add(this.lblRightFile);
            this.tabPageConfigCompare.Controls.Add(this.txtRightFilePath);
            this.tabPageConfigCompare.Controls.Add(this.btnSelectRightFile);
            this.tabPageConfigCompare.Controls.Add(this.lblLeftLabel);
            this.tabPageConfigCompare.Controls.Add(this.txtLeftLabel);
            this.tabPageConfigCompare.Controls.Add(this.lblRightLabel);
            this.tabPageConfigCompare.Controls.Add(this.txtRightLabel);
            this.tabPageConfigCompare.Controls.Add(this.btnSwapFiles);
            this.tabPageConfigCompare.Controls.Add(this.btnCompare);
            this.tabPageConfigCompare.Controls.Add(this.chkSaveReport);
            this.tabPageConfigCompare.Controls.Add(this.lblCompareStatus);
            this.tabPageConfigCompare.Location = new System.Drawing.Point(4, 23);
            this.tabPageConfigCompare.Name = "tabPageConfigCompare";
            this.tabPageConfigCompare.Padding = new System.Windows.Forms.Padding(10);
            this.tabPageConfigCompare.Size = new System.Drawing.Size(1045, 533);
            this.tabPageConfigCompare.TabIndex = 5;
            this.tabPageConfigCompare.Text = "Config比對";
            this.tabPageConfigCompare.UseVisualStyleBackColor = true;
            // 
            // lblLeftFile
            // 
            this.lblLeftFile.AutoSize = true;
            this.lblLeftFile.Location = new System.Drawing.Point(15, 20);
            this.lblLeftFile.Name = "lblLeftFile";
            this.lblLeftFile.Size = new System.Drawing.Size(77, 14);
            this.lblLeftFile.TabIndex = 0;
            this.lblLeftFile.Text = "A 機檔案：";
            // 
            // txtLeftFilePath
            // 
            this.txtLeftFilePath.Location = new System.Drawing.Point(95, 17);
            this.txtLeftFilePath.Name = "txtLeftFilePath";
            this.txtLeftFilePath.ReadOnly = true;
            this.txtLeftFilePath.Size = new System.Drawing.Size(570, 23);
            this.txtLeftFilePath.TabIndex = 1;
            // 
            // btnSelectLeftFile
            // 
            this.btnSelectLeftFile.Location = new System.Drawing.Point(675, 16);
            this.btnSelectLeftFile.Name = "btnSelectLeftFile";
            this.btnSelectLeftFile.Size = new System.Drawing.Size(75, 25);
            this.btnSelectLeftFile.TabIndex = 2;
            this.btnSelectLeftFile.Text = "瀏覽...";
            this.btnSelectLeftFile.UseVisualStyleBackColor = true;
            this.btnSelectLeftFile.Click += new System.EventHandler(this.btnSelectLeftFile_Click);
            // 
            // lblRightFile
            // 
            this.lblRightFile.AutoSize = true;
            this.lblRightFile.Location = new System.Drawing.Point(15, 55);
            this.lblRightFile.Name = "lblRightFile";
            this.lblRightFile.Size = new System.Drawing.Size(77, 14);
            this.lblRightFile.TabIndex = 3;
            this.lblRightFile.Text = "B 機檔案：";
            // 
            // txtRightFilePath
            // 
            this.txtRightFilePath.Location = new System.Drawing.Point(95, 52);
            this.txtRightFilePath.Name = "txtRightFilePath";
            this.txtRightFilePath.ReadOnly = true;
            this.txtRightFilePath.Size = new System.Drawing.Size(570, 23);
            this.txtRightFilePath.TabIndex = 4;
            // 
            // btnSelectRightFile
            // 
            this.btnSelectRightFile.Location = new System.Drawing.Point(675, 51);
            this.btnSelectRightFile.Name = "btnSelectRightFile";
            this.btnSelectRightFile.Size = new System.Drawing.Size(75, 25);
            this.btnSelectRightFile.TabIndex = 5;
            this.btnSelectRightFile.Text = "瀏覽...";
            this.btnSelectRightFile.UseVisualStyleBackColor = true;
            this.btnSelectRightFile.Click += new System.EventHandler(this.btnSelectRightFile_Click);
            // 
            // lblLeftLabel
            // 
            this.lblLeftLabel.AutoSize = true;
            this.lblLeftLabel.Location = new System.Drawing.Point(15, 95);
            this.lblLeftLabel.Name = "lblLeftLabel";
            this.lblLeftLabel.Size = new System.Drawing.Size(77, 14);
            this.lblLeftLabel.TabIndex = 6;
            this.lblLeftLabel.Text = "A 機標籤：";
            // 
            // txtLeftLabel
            // 
            this.txtLeftLabel.Location = new System.Drawing.Point(95, 92);
            this.txtLeftLabel.Name = "txtLeftLabel";
            this.txtLeftLabel.Size = new System.Drawing.Size(250, 23);
            this.txtLeftLabel.TabIndex = 7;
            // 
            // lblRightLabel
            // 
            this.lblRightLabel.AutoSize = true;
            this.lblRightLabel.Location = new System.Drawing.Point(365, 95);
            this.lblRightLabel.Name = "lblRightLabel";
            this.lblRightLabel.Size = new System.Drawing.Size(77, 14);
            this.lblRightLabel.TabIndex = 8;
            this.lblRightLabel.Text = "B 機標籤：";
            // 
            // txtRightLabel
            // 
            this.txtRightLabel.Location = new System.Drawing.Point(445, 92);
            this.txtRightLabel.Name = "txtRightLabel";
            this.txtRightLabel.Size = new System.Drawing.Size(250, 23);
            this.txtRightLabel.TabIndex = 9;
            // 
            // btnSwapFiles
            // 
            this.btnSwapFiles.Location = new System.Drawing.Point(760, 16);
            this.btnSwapFiles.Name = "btnSwapFiles";
            this.btnSwapFiles.Size = new System.Drawing.Size(100, 60);
            this.btnSwapFiles.TabIndex = 10;
            this.btnSwapFiles.Text = "⇄ 交換 A/B";
            this.btnSwapFiles.UseVisualStyleBackColor = true;
            this.btnSwapFiles.Click += new System.EventHandler(this.btnSwapFiles_Click);
            // 
            // btnCompare
            // 
            this.btnCompare.Font = new System.Drawing.Font("Consolas", 10F, System.Drawing.FontStyle.Bold);
            this.btnCompare.Location = new System.Drawing.Point(15, 135);
            this.btnCompare.Name = "btnCompare";
            this.btnCompare.Size = new System.Drawing.Size(170, 35);
            this.btnCompare.TabIndex = 11;
            this.btnCompare.Text = "比對並產出報表";
            this.btnCompare.UseVisualStyleBackColor = true;
            this.btnCompare.Click += new System.EventHandler(this.btnCompare_Click);
            // 
            // chkSaveReport
            // 
            this.chkSaveReport.AutoSize = true;
            this.chkSaveReport.Location = new System.Drawing.Point(200, 142);
            this.chkSaveReport.Name = "chkSaveReport";
            this.chkSaveReport.Size = new System.Drawing.Size(270, 18);
            this.chkSaveReport.TabIndex = 12;
            this.chkSaveReport.Text = "另存報表（不勾則存至暫存目錄）";
            this.chkSaveReport.UseVisualStyleBackColor = true;
            // 
            // lblCompareStatus
            // 
            this.lblCompareStatus.Location = new System.Drawing.Point(15, 185);
            this.lblCompareStatus.Name = "lblCompareStatus";
            this.lblCompareStatus.Size = new System.Drawing.Size(850, 25);
            this.lblCompareStatus.TabIndex = 13;
            this.lblCompareStatus.Text = "";
            // 
            // tabPageDll
            // 
            this.tabPageDll.Controls.Add(this.lblFolderList);
            this.tabPageDll.Controls.Add(this.listFolders);
            this.tabPageDll.Controls.Add(this.btnBrowse);
            this.tabPageDll.Controls.Add(this.btnRemovePath);
            this.tabPageDll.Controls.Add(this.txtFolderPath);
            this.tabPageDll.Controls.Add(this.btnAddPath);
            this.tabPageDll.Controls.Add(this.dataGridView1);
            this.tabPageDll.Controls.Add(this.btnZipConfigs);
            this.tabPageDll.Controls.Add(this.btnExport);
            this.tabPageDll.Controls.Add(this.loadingPanel);
            this.tabPageDll.Location = new System.Drawing.Point(4, 23);
            this.tabPageDll.Name = "tabPageDll";
            this.tabPageDll.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageDll.Size = new System.Drawing.Size(1045, 533);
            this.tabPageDll.TabIndex = 0;
            this.tabPageDll.Text = "DLL資訊";
            this.tabPageDll.UseVisualStyleBackColor = true;
            // 
            // lblFolderList
            // 
            this.lblFolderList.AutoSize = true;
            this.lblFolderList.Location = new System.Drawing.Point(13, 7);
            this.lblFolderList.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblFolderList.Name = "lblFolderList";
            this.lblFolderList.Size = new System.Drawing.Size(147, 14);
            this.lblFolderList.TabIndex = 200;
            this.lblFolderList.Text = "已選擇的資料夾清單：";
            // 
            // btnRemovePath
            // 
            this.btnRemovePath.Location = new System.Drawing.Point(753, 53);
            this.btnRemovePath.Name = "btnRemovePath";
            this.btnRemovePath.Size = new System.Drawing.Size(80, 27);
            this.btnRemovePath.TabIndex = 201;
            this.btnRemovePath.Text = "移除選取";
            this.btnRemovePath.UseVisualStyleBackColor = true;
            this.btnRemovePath.Click += new System.EventHandler(this.btnRemovePath_Click);
            // 
            // txtFolderPath
            // 
            this.txtFolderPath.Location = new System.Drawing.Point(13, 87);
            this.txtFolderPath.Name = "txtFolderPath";
            this.txtFolderPath.Size = new System.Drawing.Size(734, 23);
            this.txtFolderPath.TabIndex = 202;
            // 
            // btnAddPath
            // 
            this.btnAddPath.Location = new System.Drawing.Point(753, 86);
            this.btnAddPath.Name = "btnAddPath";
            this.btnAddPath.Size = new System.Drawing.Size(80, 24);
            this.btnAddPath.TabIndex = 203;
            this.btnAddPath.Text = "加入清單";
            this.btnAddPath.UseVisualStyleBackColor = true;
            this.btnAddPath.Click += new System.EventHandler(this.btnAddPath_Click);
            // 
            // loadingPanel
            // 
            this.loadingPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(128)))), ((int)(((byte)(128)))), ((int)(((byte)(128)))));
            this.loadingPanel.Controls.Add(this.loadingLabel);
            this.loadingPanel.Location = new System.Drawing.Point(400, 267);
            this.loadingPanel.Name = "loadingPanel";
            this.loadingPanel.Size = new System.Drawing.Size(267, 67);
            this.loadingPanel.TabIndex = 107;
            this.loadingPanel.Visible = false;
            // 
            // loadingLabel
            // 
            this.loadingLabel.AutoSize = true;
            this.loadingLabel.Font = new System.Drawing.Font("微軟正黑體", 18F);
            this.loadingLabel.ForeColor = System.Drawing.Color.White;
            this.loadingLabel.Location = new System.Drawing.Point(80, 23);
            this.loadingLabel.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.loadingLabel.Name = "loadingLabel";
            this.loadingLabel.Size = new System.Drawing.Size(175, 30);
            this.loadingLabel.TabIndex = 0;
            this.loadingLabel.Text = "載入中...請稍候";
            // 
            // progressBarLoading
            // 
            this.progressBarLoading.Location = new System.Drawing.Point(7, 579);
            this.progressBarLoading.Margin = new System.Windows.Forms.Padding(2);
            this.progressBarLoading.MarqueeAnimationSpeed = 40;
            this.progressBarLoading.Name = "progressBarLoading";
            this.progressBarLoading.Size = new System.Drawing.Size(1033, 8);
            this.progressBarLoading.Style = System.Windows.Forms.ProgressBarStyle.Marquee;
            this.progressBarLoading.TabIndex = 108;
            this.progressBarLoading.Visible = false;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1056, 604);
            this.Controls.Add(this.tabControl1);
            this.Controls.Add(this.progressBarLoading);
            this.Font = new System.Drawing.Font("Consolas", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MaximumSize = new System.Drawing.Size(1072, 643);
            this.MinimumSize = new System.Drawing.Size(1072, 643);
            this.Name = "MainForm";
            this.Text = "ITE2InstallTools";
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).EndInit();
            this.tabControl1.ResumeLayout(false);
            this.tabPageService.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewService)).EndInit();
            this.tabPageIIS.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewIIS)).EndInit();
            this.tabPageAppPool.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewAppPool)).EndInit();
            this.tabPageFirewall.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewFirewall)).EndInit();
            this.tabPageDll.ResumeLayout(false);
            this.tabPageDll.PerformLayout();
            this.tabPageConfigCompare.ResumeLayout(false);
            this.tabPageConfigCompare.PerformLayout();
            this.loadingPanel.ResumeLayout(false);
            this.loadingPanel.PerformLayout();
            this.ResumeLayout(false);

        }

        private void dataGridViewService_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridViewService.SelectedRows.Count > 0)
            {
                var info = dataGridViewService.SelectedRows[0].DataBoundItem as ServiceInfo;
                if (info != null)
                {
                    comboBoxStartType.SelectedItem = info.StartType;
                }
            }
        }
    }
}