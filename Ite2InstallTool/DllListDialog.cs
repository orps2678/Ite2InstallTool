using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ITE2ToolLib.Models;

namespace Ite2InstallTool
{
    public partial class DllListDialog : Form
    {
        private DataGridView gridView;
        private Button btnExport;
        private readonly List<DllInfo> dllList;

        public DllListDialog(List<DllInfo> dlls)
        {
            dllList = dlls;
            InitializeComponent();
            gridView.DataSource = dllList;
        }

        private void InitializeComponent()
        {
            this.gridView = new DataGridView();
            this.btnExport = new Button();
            this.SuspendLayout();
            // gridView
            this.gridView.Location = new System.Drawing.Point(20, 20);
            this.gridView.Size = new System.Drawing.Size(900, 400);
            this.gridView.AutoGenerateColumns = true;
            this.gridView.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            // btnExport
            this.btnExport.Location = new System.Drawing.Point(20, 440);
            this.btnExport.Size = new System.Drawing.Size(200, 40);
            this.btnExport.Text = "�ץXDLL/EXE�M��";
            this.btnExport.Click += new EventHandler(this.btnExport_Click);
            // DllListDialog
            this.ClientSize = new System.Drawing.Size(950, 500);
            this.Controls.Add(this.gridView);
            this.Controls.Add(this.btnExport);
            this.Text = "DLL/EXE �M��";
            this.ResumeLayout(false);
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            if (dllList != null && dllList.Count > 0)
            {
                using (var sfd = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv" })
                {
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        try
                        {
                            using (var sw = new StreamWriter(sfd.FileName))
                            {
                                sw.WriteLine("FileName,Version,ReleaseDate,FilePath");
                                foreach (var item in dllList)
                                {
                                    sw.WriteLine($"{item.FileName},{item.Version},{item.ReleaseDate:yyyy-MM-dd HH:mm:ss},{item.FilePath}");
                                }
                            }
                            MessageBox.Show("�ץX����");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("�ץX����: " + ex.Message);
                        }
                    }
                }
            }
            else
            {
                MessageBox.Show("�S���i�ץX�� DLL/EXE �M��");
            }
        }
    }
}
