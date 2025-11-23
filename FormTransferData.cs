using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;

namespace QLTV
{
    public partial class FormTransferData : Form
    {
        private DataTable dtSource;
        private string currentTable = "";
        private string sourceSite; // "Frag1" hoặc "Frag2"
        private string targetSite; // "Frag2" hoặc "Frag1"

        public FormTransferData(string sourceSite)
        {
            InitializeComponent();
            this.sourceSite = sourceSite;
            this.targetSite = sourceSite == "Frag1" ? "Frag2" : "Frag1";
            this.Text = $"Chuyển Dữ Liệu Từ {sourceSite} Sang {targetSite}";
            LoadTableList();
        }

        private void LoadTableList()
        {
            cmbTable.Items.Clear();
            cmbTable.Items.Add("Nhà Xuất Bản");
            cmbTable.Items.Add("Tác Giả");
            cmbTable.Items.Add("Độc Giả");
            cmbTable.Items.Add("Sách");
            cmbTable.Items.Add("Mượn");
            cmbTable.SelectedIndex = 0;
        }

        private void cmbTable_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadSourceData();
        }

        private void LoadSourceData()
        {
            try
            {
                string tableName = cmbTable.SelectedItem.ToString();
                currentTable = tableName;
                string query = "";

                // Xác định filter dựa trên sourceSite
                string thanhphoFilter = sourceSite == "Frag1" ? "T1" : "T2";
                string chuyenmonFilter = sourceSite == "Frag1" ? "DT" : "MT";
                string doituongFilter = sourceSite == "Frag1" ? "HS" : "SV";

                switch (tableName)
                {
                    case "Nhà Xuất Bản":
                        query = $"SELECT manxb, tennxb, thanhpho FROM nhaxb WHERE thanhpho = '{thanhphoFilter}' ORDER BY manxb";
                        break;
                    case "Tác Giả":
                        query = $"SELECT matg, tentg, chuyenmon FROM tacgia WHERE chuyenmon = '{chuyenmonFilter}' ORDER BY matg";
                        break;
                    case "Độc Giả":
                        query = $"SELECT madg, tendg, doituong FROM docgia WHERE doituong = '{doituongFilter}' ORDER BY madg";
                        break;
                    case "Sách":
                        query = $@"SELECT s.masach, s.tensach, s.namxb, s.manxb, nxb.tennxb, s.matg, tg.tentg 
                                FROM sach s 
                                INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                                INNER JOIN tacgia tg ON s.matg = tg.matg 
                                WHERE nxb.thanhpho = '{thanhphoFilter}'
                                ORDER BY s.masach";
                        break;
                    case "Mượn":
                        query = $@"SELECT m.madg, dg.tendg, m.masach, s.tensach, m.ngaymuon, m.ngaytra 
                                FROM muon m 
                                INNER JOIN docgia dg ON m.madg = dg.madg 
                                INNER JOIN sach s ON m.masach = s.masach 
                                INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                                WHERE nxb.thanhpho = '{thanhphoFilter}' AND dg.doituong = '{doituongFilter}'
                                ORDER BY m.ngaymuon DESC";
                        break;
                }

                dtSource = DatabaseHelper.ExecuteQuery(query, sourceSite);
                dgvSource.DataSource = dtSource;
                
                // Thêm cột CheckBox
                if (dgvSource.Columns["Select"] == null)
                {
                    DataGridViewCheckBoxColumn checkColumn = new DataGridViewCheckBoxColumn();
                    checkColumn.Name = "Select";
                    checkColumn.HeaderText = "Chọn";
                    checkColumn.Width = 50;
                    dgvSource.Columns.Insert(0, checkColumn);
                }

                // Ẩn cột phân mảnh (thanhpho, chuyenmon, doituong)
                if (dgvSource.Columns.Contains("thanhpho"))
                    dgvSource.Columns["thanhpho"].Visible = false;
                if (dgvSource.Columns.Contains("chuyenmon"))
                    dgvSource.Columns["chuyenmon"].Visible = false;
                if (dgvSource.Columns.Contains("doituong"))
                    dgvSource.Columns["doituong"].Visible = false;

                lblStatus.Text = $"Tìm thấy {dtSource.Rows.Count} bản ghi";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi tải dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSelectAll_Click(object sender, EventArgs e)
        {
            foreach (DataGridViewRow row in dgvSource.Rows)
            {
                if (row.Cells["Select"] != null)
                {
                    row.Cells["Select"].Value = true;
                }
            }
        }

        private void btnDeselectAll_Click(object sender, EventArgs e)
        {
            foreach (DataGridViewRow row in dgvSource.Rows)
            {
                if (row.Cells["Select"] != null)
                {
                    row.Cells["Select"].Value = false;
                }
            }
        }

        private void btnTransfer_Click(object sender, EventArgs e)
        {
            if (dtSource == null || dtSource.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để chuyển!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Lấy các dòng đã chọn
            List<DataRow> selectedRows = new List<DataRow>();
            foreach (DataGridViewRow dgvRow in dgvSource.Rows)
            {
                if (dgvRow.Cells["Select"].Value != null && Convert.ToBoolean(dgvRow.Cells["Select"].Value))
                {
                    DataRowView rowView = dgvRow.DataBoundItem as DataRowView;
                    if (rowView != null)
                    {
                        selectedRows.Add(rowView.Row);
                    }
                }
            }

            if (selectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ít nhất một dòng để chuyển!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Xác nhận
            if (MessageBox.Show($"Bạn có chắc chắn muốn chuyển {selectedRows.Count} bản ghi từ {sourceSite} sang {targetSite}?", 
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            // Disable controls
            btnTransfer.Enabled = false;
            progressBar1.Visible = true;
            progressBar1.Value = 0;
            progressBar1.Maximum = selectedRows.Count;
            lblStatus.Text = "Đang chuyển dữ liệu...";

            try
            {
                TransferResult result = null;

                switch (currentTable)
                {
                    case "Nhà Xuất Bản":
                        List<string> manxbList = selectedRows.Select(r => r["manxb"].ToString()).ToList();
                        result = DataTransferHelper.TransferNhaXB(manxbList, sourceSite, targetSite);
                        break;

                    case "Tác Giả":
                        List<string> matgList = selectedRows.Select(r => r["matg"].ToString()).ToList();
                        result = DataTransferHelper.TransferTacGia(matgList, sourceSite, targetSite);
                        break;

                    case "Độc Giả":
                        List<string> madgList = selectedRows.Select(r => r["madg"].ToString()).ToList();
                        result = DataTransferHelper.TransferDocGia(madgList, sourceSite, targetSite);
                        break;

                    case "Sách":
                        List<string> masachList = selectedRows.Select(r => r["masach"].ToString()).ToList();
                        result = DataTransferHelper.TransferSach(masachList, sourceSite, targetSite);
                        break;

                    case "Mượn":
                        List<MuonKey> muonKeys = selectedRows.Select(r => new MuonKey
                        {
                            Madg = r["madg"].ToString(),
                            Masach = r["masach"].ToString(),
                            Ngaymuon = Convert.ToDateTime(r["ngaymuon"])
                        }).ToList();
                        result = DataTransferHelper.TransferMuon(muonKeys, sourceSite, targetSite);
                        break;
                }

                progressBar1.Value = progressBar1.Maximum;

                if (result != null)
                {
                    string message = result.Message;
                    if (result.Errors.Count > 0)
                    {
                        message += "\n\nLỗi chi tiết:\n" + string.Join("\n", result.Errors.Take(5));
                        if (result.Errors.Count > 5)
                            message += $"\n... và {result.Errors.Count - 5} lỗi khác.";
                    }

                    MessageBox.Show(message, result.Success ? "Thành công" : "Có lỗi", 
                        MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

                    if (result.Success)
                    {
                        // Refresh dữ liệu
                        LoadSourceData();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi chuyển dữ liệu: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnTransfer.Enabled = true;
                progressBar1.Visible = false;
                lblStatus.Text = "Sẵn sàng";
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}



