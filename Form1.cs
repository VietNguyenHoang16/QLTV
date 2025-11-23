using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace QLTV
{
    public partial class Form1 : Form
    {
        // Lưu toàn bộ dữ liệu để filter real-time
        private DataTable dtNhaXB_All;
        private DataTable dtTacGia_All;
        private DataTable dtDocGia_All;
        private DataTable dtSach_All;
        private DataTable dtMuon_All;

        // Thông tin đăng nhập
        private string userSite; // "QLTV", "Frag1", "Frag2"
        private string username;
        private string currentViewSite; // Site đang được xem: "QLTV", "Frag1", "Frag2"

        public Form1(string userSite, string username)
        {
            try
            {
                this.userSite = userSite;
                this.username = username;
                this.currentViewSite = userSite; // Mặc định xem site của user
                
                InitializeComponent();
                SetupSiteTabs();
                SetupSearchEvents();
                SetupBaoCaoTab();
                ApplyModernUI();
                UpdateReadOnlyMode();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi khởi tạo form: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetupSiteTabs()
        {
            // Thêm tab chọn site
            System.Windows.Forms.TabPage tabQLTV = new System.Windows.Forms.TabPage("QLTV (Chính)");
            System.Windows.Forms.TabPage tabFrag1 = new System.Windows.Forms.TabPage("Frag1 (Server_T1)");
            System.Windows.Forms.TabPage tabFrag2 = new System.Windows.Forms.TabPage("Frag2 (Server_T2)");
            
            tabControlSites.TabPages.Add(tabQLTV);
            tabControlSites.TabPages.Add(tabFrag1);
            tabControlSites.TabPages.Add(tabFrag2);
            
            // Chọn tab tương ứng với site của user
            switch (userSite)
            {
                case "Frag1":
                    tabControlSites.SelectedIndex = 1;
                    break;
                case "Frag2":
                    tabControlSites.SelectedIndex = 2;
                    break;
                default:
                    tabControlSites.SelectedIndex = 0;
                    break;
            }
            
            tabControlSites.SelectedIndexChanged += TabControlSites_SelectedIndexChanged;
        }

        private void TabControlSites_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Cập nhật site đang xem
            switch (tabControlSites.SelectedIndex)
            {
                case 0:
                    currentViewSite = "QLTV";
                    break;
                case 1:
                    currentViewSite = "Frag1";
                    break;
                case 2:
                    currentViewSite = "Frag2";
                    break;
            }
            
            // Cập nhật chế độ read-only
            UpdateReadOnlyMode();
            
            // Load lại dữ liệu cho site mới
            try
            {
                LoadAllData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi tải dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateReadOnlyMode()
        {
            bool isReadOnly = (currentViewSite != userSite);
            
            // Vô hiệu hóa các nút thao tác nếu ở chế độ read-only
            btnThemNhaXB.Enabled = !isReadOnly;
            btnSuaNhaXB.Enabled = !isReadOnly;
            btnXoaNhaXB.Enabled = !isReadOnly;
            
            btnThemTacGia.Enabled = !isReadOnly;
            btnSuaTacGia.Enabled = !isReadOnly;
            btnXoaTacGia.Enabled = !isReadOnly;
            
            btnThemDocGia.Enabled = !isReadOnly;
            btnSuaDocGia.Enabled = !isReadOnly;
            btnXoaDocGia.Enabled = !isReadOnly;
            
            btnThemSach.Enabled = !isReadOnly;
            btnSuaSach.Enabled = !isReadOnly;
            btnXoaSach.Enabled = !isReadOnly;
            
            btnThemMuon.Enabled = !isReadOnly;
            btnSuaMuon.Enabled = !isReadOnly;
            btnXoaMuon.Enabled = !isReadOnly;
            
            // Hiển thị nút "Chuyển dữ liệu" chỉ khi đang xem Frag1 hoặc Frag2
            btnChuyenDuLieu.Visible = (currentViewSite == "Frag1" || currentViewSite == "Frag2");
            btnChuyenDuLieu.Enabled = !isReadOnly; // Chỉ cho phép chuyển dữ liệu nếu có quyền chỉnh sửa
            
            // Cập nhật tiêu đề form
            string siteName = currentViewSite == "QLTV" ? "QLTV (Chính)" : 
                             currentViewSite == "Frag1" ? "Frag1 (Server_T1)" : "Frag2 (Server_T2)";
            string readOnlyText = isReadOnly ? " [CHỈ XEM]" : "";
            this.Text = $"Quản Lý Thư Viện - {siteName} - User: {username}{readOnlyText}";
        }

        private void ApplyModernUI()
        {
            // Form styling
            this.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);
            this.ForeColor = System.Drawing.Color.FromArgb(51, 51, 51);
            
            // TabControl styling
            tabControl1.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Regular);
            tabControl1.BackColor = System.Drawing.Color.FromArgb(250, 250, 250);
            
            // Style all DataGridViews
            StyleDataGridView(dgvNhaXB);
            StyleDataGridView(dgvTacGia);
            StyleDataGridView(dgvDocGia);
            StyleDataGridView(dgvSach);
            StyleDataGridView(dgvMuon);
            
            // Style all Panels
            StylePanel(panelNhaXB);
            StylePanel(panelTacGia);
            StylePanel(panelDocGia);
            StylePanel(panelSach);
            StylePanel(panelMuon);
            
            // Style all Buttons
            StyleButtons();
            
            // Style all Labels
            StyleLabels();
            
            // Style all TextBoxes
            StyleTextBoxes();
        }

        private void StyleDataGridView(DataGridView dgv)
        {
            dgv.BackgroundColor = System.Drawing.Color.White;
            dgv.BorderStyle = BorderStyle.None;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.EnableHeadersVisualStyles = false;
            dgv.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular);
            dgv.DefaultCellStyle.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular);
            dgv.DefaultCellStyle.BackColor = System.Drawing.Color.White;
            dgv.DefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(51, 51, 51);
            dgv.DefaultCellStyle.SelectionBackColor = System.Drawing.Color.FromArgb(70, 130, 180);
            dgv.DefaultCellStyle.SelectionForeColor = System.Drawing.Color.White;
            dgv.DefaultCellStyle.Padding = new Padding(8, 6, 8, 6);
            dgv.RowTemplate.Height = 35;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(248, 248, 248);
            dgv.AlternatingRowsDefaultCellStyle.Padding = new Padding(8, 6, 8, 6);
            dgv.ColumnHeadersDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(70, 130, 180);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = System.Drawing.Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 8, 8, 8);
            dgv.ColumnHeadersHeight = 40;
            dgv.RowHeadersDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(70, 130, 180);
            dgv.RowHeadersDefaultCellStyle.ForeColor = System.Drawing.Color.White;
            dgv.GridColor = System.Drawing.Color.FromArgb(230, 230, 230);
        }

        private void StylePanel(Panel panel)
        {
            panel.BackColor = System.Drawing.Color.FromArgb(70, 130, 180);
            panel.Padding = new Padding(10, 10, 10, 10);
            panel.Height = 65;
        }

        private void StyleButtons()
        {
            // Thêm button - màu xanh lá
            StyleButton(btnThemNhaXB, System.Drawing.Color.FromArgb(46, 125, 50));
            StyleButton(btnThemTacGia, System.Drawing.Color.FromArgb(46, 125, 50));
            StyleButton(btnThemDocGia, System.Drawing.Color.FromArgb(46, 125, 50));
            StyleButton(btnThemSach, System.Drawing.Color.FromArgb(46, 125, 50));
            StyleButton(btnThemMuon, System.Drawing.Color.FromArgb(46, 125, 50));
            
            // Sửa button - màu vàng cam
            StyleButton(btnSuaNhaXB, System.Drawing.Color.FromArgb(255, 152, 0));
            StyleButton(btnSuaTacGia, System.Drawing.Color.FromArgb(255, 152, 0));
            StyleButton(btnSuaDocGia, System.Drawing.Color.FromArgb(255, 152, 0));
            StyleButton(btnSuaSach, System.Drawing.Color.FromArgb(255, 152, 0));
            StyleButton(btnSuaMuon, System.Drawing.Color.FromArgb(255, 152, 0));
            
            // Xóa button - màu đỏ
            StyleButton(btnXoaNhaXB, System.Drawing.Color.FromArgb(211, 47, 47));
            StyleButton(btnXoaTacGia, System.Drawing.Color.FromArgb(211, 47, 47));
            StyleButton(btnXoaDocGia, System.Drawing.Color.FromArgb(211, 47, 47));
            StyleButton(btnXoaSach, System.Drawing.Color.FromArgb(211, 47, 47));
            StyleButton(btnXoaMuon, System.Drawing.Color.FromArgb(211, 47, 47));
            
            // Tìm button - màu xanh dương
            StyleButton(btnTimNhaXB, System.Drawing.Color.FromArgb(25, 118, 210));
            StyleButton(btnTimTacGia, System.Drawing.Color.FromArgb(25, 118, 210));
            StyleButton(btnTimDocGia, System.Drawing.Color.FromArgb(25, 118, 210));
            StyleButton(btnTimSach, System.Drawing.Color.FromArgb(25, 118, 210));
            StyleButton(btnTimMuon, System.Drawing.Color.FromArgb(25, 118, 210));
            
            // Làm mới button - màu xanh lá cây đậm
            StyleButton(btnLamMoiNhaXB, System.Drawing.Color.FromArgb(27, 94, 32));
            StyleButton(btnLamMoiTacGia, System.Drawing.Color.FromArgb(27, 94, 32));
            StyleButton(btnLamMoiDocGia, System.Drawing.Color.FromArgb(27, 94, 32));
            StyleButton(btnLamMoiSach, System.Drawing.Color.FromArgb(27, 94, 32));
            StyleButton(btnLamMoiMuon, System.Drawing.Color.FromArgb(27, 94, 32));
        }

        private void StyleButton(Button btn, System.Drawing.Color backColor)
        {
            btn.BackColor = backColor;
            btn.ForeColor = System.Drawing.Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(
                Math.Min(255, backColor.R + 20),
                Math.Min(255, backColor.G + 20),
                Math.Min(255, backColor.B + 20)
            );
            btn.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(
                Math.Max(0, backColor.R - 20),
                Math.Max(0, backColor.G - 20),
                Math.Max(0, backColor.B - 20)
            );
            btn.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            if (btn.Size.Height < 30)
            {
                btn.Size = new System.Drawing.Size(80, 32);
            }
        }

        private void StyleLabels()
        {
            StyleLabel(label1);
            StyleLabel(label2);
            StyleLabel(label3);
            StyleLabel(label4);
            StyleLabel(label5);
        }

        private void StyleLabel(Label label)
        {
            label.ForeColor = System.Drawing.Color.White;
            label.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        }

        private void StyleTextBoxes()
        {
            StyleTextBox(txtTimNhaXB);
            StyleTextBox(txtTimTacGia);
            StyleTextBox(txtTimDocGia);
            StyleTextBox(txtTimSach);
            StyleTextBox(txtTimMuon);
        }

        private void StyleTextBox(TextBox txt)
        {
            txt.BackColor = System.Drawing.Color.White;
            txt.ForeColor = System.Drawing.Color.FromArgb(51, 51, 51);
            txt.BorderStyle = BorderStyle.FixedSingle;
            txt.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular);
            txt.Padding = new Padding(5);
        }

        private void SetupSearchEvents()
        {
            // Thêm TextChanged event cho tất cả các TextBox tìm kiếm
            txtTimNhaXB.TextChanged += txtTimNhaXB_TextChanged;
            txtTimTacGia.TextChanged += txtTimTacGia_TextChanged;
            txtTimDocGia.TextChanged += txtTimDocGia_TextChanged;
            txtTimSach.TextChanged += txtTimSach_TextChanged;
            txtTimMuon.TextChanged += txtTimMuon_TextChanged;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                LoadAllData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi tải dữ liệu: " + ex.Message + "\n\nChi tiết: " + ex.ToString(), 
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadAllData()
        {
            try
            {
                DatabaseHelper.CurrentSite = currentViewSite;
                LoadNhaXB();
                LoadTacGia();
                LoadDocGia();
                LoadSach();
                LoadMuon();
            }
            catch (Exception ex)
            {
                string dbName = currentViewSite == "QLTV" ? "QLTV_MAIN" : 
                               currentViewSite == "Frag1" ? "QLTV_FRAG1" : "QLTV_FRAG2";
                MessageBox.Show("Lỗi khi tải dữ liệu: " + ex.Message + $"\n\nVui lòng kiểm tra:\n1. SQL Server đang chạy\n2. Connection string đúng\n3. Database {dbName} đã được tạo", 
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw;
            }
        }

        #region Nhà Xuất Bản

        private void LoadNhaXB()
        {
            string query;
            // Áp dụng filter theo site
            if (currentViewSite == "Frag1")
            {
                query = "SELECT manxb, tennxb, thanhpho FROM nhaxb WHERE thanhpho = 'T1' ORDER BY manxb";
            }
            else if (currentViewSite == "Frag2")
            {
                query = "SELECT manxb, tennxb, thanhpho FROM nhaxb WHERE thanhpho = 'T2' ORDER BY manxb";
            }
            else // QLTV - load tất cả
            {
                query = "SELECT manxb, tennxb, thanhpho FROM nhaxb ORDER BY manxb";
            }
            
            dtNhaXB_All = DatabaseHelper.ExecuteQuery(query, currentViewSite);
            dgvNhaXB.DataSource = dtNhaXB_All;
            
            // Đặt tên cột có dấu và đầy đủ
            if (dgvNhaXB.Columns["manxb"] != null)
                dgvNhaXB.Columns["manxb"].HeaderText = "Mã Nhà Xuất Bản";
            if (dgvNhaXB.Columns["tennxb"] != null)
                dgvNhaXB.Columns["tennxb"].HeaderText = "Tên Nhà Xuất Bản";
            if (dgvNhaXB.Columns["thanhpho"] != null)
                dgvNhaXB.Columns["thanhpho"].HeaderText = "Thành Phố";
        }

        private void btnThemNhaXB_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            string thanhpho = currentViewSite == "Frag1" ? "T1" : currentViewSite == "Frag2" ? "T2" : null;
            using (FormNhaXB frm = new FormNhaXB(thanhpho))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadNhaXB();
                }
            }
        }

        private void btnSuaNhaXB_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvNhaXB.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để sửa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvNhaXB.SelectedRows[0];
            string manxb = row.Cells["manxb"].Value.ToString();
            string tennxb = row.Cells["tennxb"].Value.ToString();
            string thanhpho = row.Cells["thanhpho"].Value.ToString();

            string fixedThanhpho = currentViewSite == "Frag1" ? "T1" : currentViewSite == "Frag2" ? "T2" : thanhpho;
            using (FormNhaXB frm = new FormNhaXB(manxb, tennxb, thanhpho, fixedThanhpho))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadNhaXB();
                }
            }
        }

        private void btnXoaNhaXB_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvNhaXB.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvNhaXB.SelectedRows[0];
            string manxb = row.Cells["manxb"].Value.ToString();

            if (MessageBox.Show($"Bạn có chắc chắn muốn xóa nhà xuất bản {manxb}?", "Xác nhận", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM nhaxb WHERE manxb = @manxb";
                    int result = DatabaseHelper.ExecuteNonQuery(query, currentViewSite,
                        new SqlParameter("@manxb", manxb));

                    if (result > 0)
                    {
                        MessageBox.Show("Xóa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadNhaXB();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnTimNhaXB_Click(object sender, EventArgs e)
        {
            FilterNhaXB();
        }

        private void txtTimNhaXB_TextChanged(object sender, EventArgs e)
        {
            FilterNhaXB();
        }

        private void FilterNhaXB()
        {
            string keyword = txtTimNhaXB.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(keyword))
            {
                dgvNhaXB.DataSource = dtNhaXB_All;
                return;
            }

            DataTable dtFiltered = dtNhaXB_All.Clone();
            foreach (DataRow row in dtNhaXB_All.Rows)
            {
                string tennxb = row["tennxb"].ToString().ToLower();
                string manxb = row["manxb"].ToString().ToLower();
                if (tennxb.Contains(keyword) || manxb.Contains(keyword))
                {
                    dtFiltered.ImportRow(row);
                }
            }
            dgvNhaXB.DataSource = dtFiltered;
        }

        private void btnLamMoiNhaXB_Click(object sender, EventArgs e)
        {
            try
            {
                LoadNhaXB();
                txtTimNhaXB.Clear();
                MessageBox.Show("Đã làm mới dữ liệu nhà xuất bản!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi làm mới dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Tác Giả

        private void LoadTacGia()
        {
            string query;
            // Áp dụng filter theo site
            if (currentViewSite == "Frag1")
            {
                query = "SELECT matg, tentg, chuyenmon FROM tacgia WHERE chuyenmon = 'DT' ORDER BY matg";
            }
            else if (currentViewSite == "Frag2")
            {
                query = "SELECT matg, tentg, chuyenmon FROM tacgia WHERE chuyenmon = 'MT' ORDER BY matg";
            }
            else // QLTV - load tất cả
            {
                query = "SELECT matg, tentg, chuyenmon FROM tacgia ORDER BY matg";
            }
            
            dtTacGia_All = DatabaseHelper.ExecuteQuery(query, currentViewSite);
            dgvTacGia.DataSource = dtTacGia_All;
            
            // Đặt tên cột có dấu và đầy đủ
            if (dgvTacGia.Columns["matg"] != null)
                dgvTacGia.Columns["matg"].HeaderText = "Mã Tác Giả";
            if (dgvTacGia.Columns["tentg"] != null)
                dgvTacGia.Columns["tentg"].HeaderText = "Tên Tác Giả";
            if (dgvTacGia.Columns["chuyenmon"] != null)
                dgvTacGia.Columns["chuyenmon"].HeaderText = "Chuyên Môn";
        }

        private void btnThemTacGia_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            string chuyenmon = currentViewSite == "Frag1" ? "DT" : currentViewSite == "Frag2" ? "MT" : null;
            using (FormTacGia frm = new FormTacGia(chuyenmon))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadTacGia();
                }
            }
        }

        private void btnSuaTacGia_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvTacGia.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để sửa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvTacGia.SelectedRows[0];
            string matg = row.Cells["matg"].Value.ToString();
            string tentg = row.Cells["tentg"].Value.ToString();
            string chuyenmon = row.Cells["chuyenmon"].Value.ToString();

            string fixedChuyenmon = currentViewSite == "Frag1" ? "DT" : currentViewSite == "Frag2" ? "MT" : chuyenmon;
            using (FormTacGia frm = new FormTacGia(matg, tentg, chuyenmon, fixedChuyenmon))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadTacGia();
                }
            }
        }

        private void btnXoaTacGia_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvTacGia.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvTacGia.SelectedRows[0];
            string matg = row.Cells["matg"].Value.ToString();

            if (MessageBox.Show($"Bạn có chắc chắn muốn xóa tác giả {matg}?", "Xác nhận", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM tacgia WHERE matg = @matg";
                    int result = DatabaseHelper.ExecuteNonQuery(query, currentViewSite,
                        new SqlParameter("@matg", matg));

                    if (result > 0)
                    {
                        MessageBox.Show("Xóa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadTacGia();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnTimTacGia_Click(object sender, EventArgs e)
        {
            FilterTacGia();
        }

        private void txtTimTacGia_TextChanged(object sender, EventArgs e)
        {
            FilterTacGia();
        }

        private void FilterTacGia()
        {
            string keyword = txtTimTacGia.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(keyword))
            {
                dgvTacGia.DataSource = dtTacGia_All;
                return;
            }

            DataTable dtFiltered = dtTacGia_All.Clone();
            foreach (DataRow row in dtTacGia_All.Rows)
            {
                string tentg = row["tentg"].ToString().ToLower();
                string matg = row["matg"].ToString().ToLower();
                if (tentg.Contains(keyword) || matg.Contains(keyword))
                {
                    dtFiltered.ImportRow(row);
                }
            }
            dgvTacGia.DataSource = dtFiltered;
        }

        private void btnLamMoiTacGia_Click(object sender, EventArgs e)
        {
            try
            {
                LoadTacGia();
                txtTimTacGia.Clear();
                MessageBox.Show("Đã làm mới dữ liệu tác giả!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi làm mới dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Độc Giả

        private void LoadDocGia()
        {
            string query;
            // Áp dụng filter theo site
            if (currentViewSite == "Frag1")
            {
                query = "SELECT madg, tendg, doituong FROM docgia WHERE doituong = 'HS' ORDER BY madg";
            }
            else if (currentViewSite == "Frag2")
            {
                query = "SELECT madg, tendg, doituong FROM docgia WHERE doituong = 'SV' ORDER BY madg";
            }
            else // QLTV - load tất cả
            {
                query = "SELECT madg, tendg, doituong FROM docgia ORDER BY madg";
            }
            
            dtDocGia_All = DatabaseHelper.ExecuteQuery(query, currentViewSite);
            dgvDocGia.DataSource = dtDocGia_All;
            
            // Đặt tên cột có dấu và đầy đủ
            if (dgvDocGia.Columns["madg"] != null)
                dgvDocGia.Columns["madg"].HeaderText = "Mã Độc Giả";
            if (dgvDocGia.Columns["tendg"] != null)
                dgvDocGia.Columns["tendg"].HeaderText = "Tên Độc Giả";
            if (dgvDocGia.Columns["doituong"] != null)
                dgvDocGia.Columns["doituong"].HeaderText = "Đối Tượng";
        }

        private void btnThemDocGia_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            string doituong = currentViewSite == "Frag1" ? "HS" : currentViewSite == "Frag2" ? "SV" : null;
            using (FormDocGia frm = new FormDocGia(doituong))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadDocGia();
                }
            }
        }

        private void btnSuaDocGia_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvDocGia.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để sửa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvDocGia.SelectedRows[0];
            string madg = row.Cells["madg"].Value.ToString();
            string tendg = row.Cells["tendg"].Value.ToString();
            string doituong = row.Cells["doituong"].Value.ToString();

            string fixedDoituong = currentViewSite == "Frag1" ? "HS" : currentViewSite == "Frag2" ? "SV" : doituong;
            using (FormDocGia frm = new FormDocGia(madg, tendg, doituong, fixedDoituong))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadDocGia();
                }
            }
        }

        private void btnXoaDocGia_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvDocGia.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvDocGia.SelectedRows[0];
            string madg = row.Cells["madg"].Value.ToString();

            if (MessageBox.Show($"Bạn có chắc chắn muốn xóa độc giả {madg}?", "Xác nhận", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM docgia WHERE madg = @madg";
                    int result = DatabaseHelper.ExecuteNonQuery(query, currentViewSite,
                        new SqlParameter("@madg", madg));

                    if (result > 0)
                    {
                        MessageBox.Show("Xóa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadDocGia();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnTimDocGia_Click(object sender, EventArgs e)
        {
            FilterDocGia();
        }

        private void txtTimDocGia_TextChanged(object sender, EventArgs e)
        {
            FilterDocGia();
        }

        private void FilterDocGia()
        {
            string keyword = txtTimDocGia.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(keyword))
            {
                dgvDocGia.DataSource = dtDocGia_All;
                return;
            }

            DataTable dtFiltered = dtDocGia_All.Clone();
            foreach (DataRow row in dtDocGia_All.Rows)
            {
                string tendg = row["tendg"].ToString().ToLower();
                string madg = row["madg"].ToString().ToLower();
                if (tendg.Contains(keyword) || madg.Contains(keyword))
                {
                    dtFiltered.ImportRow(row);
                }
            }
            dgvDocGia.DataSource = dtFiltered;
        }

        private void btnLamMoiDocGia_Click(object sender, EventArgs e)
        {
            try
            {
                LoadDocGia();
                txtTimDocGia.Clear();
                MessageBox.Show("Đã làm mới dữ liệu độc giả!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi làm mới dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Sách

        private void LoadSach()
        {
            string query;
            // Áp dụng filter theo site
            if (currentViewSite == "Frag1")
            {
                query = @"SELECT s.masach, s.tensach, s.namxb, s.manxb, nxb.tennxb, s.matg, tg.tentg 
                           FROM sach s 
                           INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                           INNER JOIN tacgia tg ON s.matg = tg.matg 
                           WHERE nxb.thanhpho = 'T1'
                           ORDER BY s.masach";
            }
            else if (currentViewSite == "Frag2")
            {
                query = @"SELECT s.masach, s.tensach, s.namxb, s.manxb, nxb.tennxb, s.matg, tg.tentg 
                           FROM sach s 
                           INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                           INNER JOIN tacgia tg ON s.matg = tg.matg 
                           WHERE nxb.thanhpho = 'T2'
                           ORDER BY s.masach";
            }
            else // QLTV - load tất cả
            {
                query = @"SELECT s.masach, s.tensach, s.namxb, s.manxb, nxb.tennxb, s.matg, tg.tentg 
                           FROM sach s 
                           INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                           INNER JOIN tacgia tg ON s.matg = tg.matg 
                           ORDER BY s.masach";
            }
            
            dtSach_All = DatabaseHelper.ExecuteQuery(query, currentViewSite);
            dgvSach.DataSource = dtSach_All;
            
            // Đặt tên cột có dấu và đầy đủ
            if (dgvSach.Columns["masach"] != null)
                dgvSach.Columns["masach"].HeaderText = "Mã Sách";
            if (dgvSach.Columns["tensach"] != null)
                dgvSach.Columns["tensach"].HeaderText = "Tên Sách";
            if (dgvSach.Columns["namxb"] != null)
                dgvSach.Columns["namxb"].HeaderText = "Năm Xuất Bản";
            if (dgvSach.Columns["manxb"] != null)
                dgvSach.Columns["manxb"].HeaderText = "Mã Nhà Xuất Bản";
            if (dgvSach.Columns["tennxb"] != null)
                dgvSach.Columns["tennxb"].HeaderText = "Tên Nhà Xuất Bản";
            if (dgvSach.Columns["matg"] != null)
                dgvSach.Columns["matg"].HeaderText = "Mã Tác Giả";
            if (dgvSach.Columns["tentg"] != null)
                dgvSach.Columns["tentg"].HeaderText = "Tên Tác Giả";
        }

        private void btnThemSach_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            string thanhpho = currentViewSite == "Frag1" ? "T1" : currentViewSite == "Frag2" ? "T2" : null;
            using (FormSach frm = new FormSach(thanhpho))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadSach();
                }
            }
        }

        private void btnSuaSach_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvSach.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để sửa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvSach.SelectedRows[0];
            string masach = row.Cells["masach"].Value.ToString();
            string tensach = row.Cells["tensach"].Value.ToString();
            int namxb = Convert.ToInt32(row.Cells["namxb"].Value);
            string manxb = row.Cells["manxb"].Value.ToString();
            string matg = row.Cells["matg"].Value.ToString();

            string thanhpho = currentViewSite == "Frag1" ? "T1" : currentViewSite == "Frag2" ? "T2" : null;
            using (FormSach frm = new FormSach(masach, tensach, namxb, manxb, matg, thanhpho))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadSach();
                }
            }
        }

        private void btnXoaSach_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvSach.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvSach.SelectedRows[0];
            string masach = row.Cells["masach"].Value.ToString();

            if (MessageBox.Show($"Bạn có chắc chắn muốn xóa sách {masach}?", "Xác nhận", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM sach WHERE masach = @masach";
                    int result = DatabaseHelper.ExecuteNonQuery(query, currentViewSite,
                        new SqlParameter("@masach", masach));

                    if (result > 0)
                    {
                        MessageBox.Show("Xóa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadSach();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnTimSach_Click(object sender, EventArgs e)
        {
            FilterSach();
        }

        private void txtTimSach_TextChanged(object sender, EventArgs e)
        {
            FilterSach();
        }

        private void FilterSach()
        {
            string keyword = txtTimSach.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(keyword))
            {
                dgvSach.DataSource = dtSach_All;
                return;
            }

            DataTable dtFiltered = dtSach_All.Clone();
            foreach (DataRow row in dtSach_All.Rows)
            {
                string tensach = row["tensach"].ToString().ToLower();
                string masach = row["masach"].ToString().ToLower();
                string tennxb = row["tennxb"].ToString().ToLower();
                string tentg = row["tentg"].ToString().ToLower();
                if (tensach.Contains(keyword) || masach.Contains(keyword) || 
                    tennxb.Contains(keyword) || tentg.Contains(keyword))
                {
                    dtFiltered.ImportRow(row);
                }
            }
            dgvSach.DataSource = dtFiltered;
        }

        private void btnLamMoiSach_Click(object sender, EventArgs e)
        {
            try
            {
                LoadSach();
                txtTimSach.Clear();
                MessageBox.Show("Đã làm mới dữ liệu sách!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi làm mới dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Mượn

        private void LoadMuon()
        {
            string query;
            // Áp dụng filter theo site
            if (currentViewSite == "Frag1")
            {
                query = @"SELECT m.madg, dg.tendg, m.masach, s.tensach, m.ngaymuon, m.ngaytra 
                           FROM muon m 
                           INNER JOIN docgia dg ON m.madg = dg.madg 
                           INNER JOIN sach s ON m.masach = s.masach 
                           INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                           WHERE nxb.thanhpho = 'T1'
                           ORDER BY m.ngaymuon DESC";
            }
            else if (currentViewSite == "Frag2")
            {
                query = @"SELECT m.madg, dg.tendg, m.masach, s.tensach, m.ngaymuon, m.ngaytra 
                           FROM muon m 
                           INNER JOIN docgia dg ON m.madg = dg.madg 
                           INNER JOIN sach s ON m.masach = s.masach 
                           INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                           WHERE nxb.thanhpho = 'T2'
                           ORDER BY m.ngaymuon DESC";
            }
            else // QLTV - load tất cả
            {
                query = @"SELECT m.madg, dg.tendg, m.masach, s.tensach, m.ngaymuon, m.ngaytra 
                           FROM muon m 
                           INNER JOIN docgia dg ON m.madg = dg.madg 
                           INNER JOIN sach s ON m.masach = s.masach 
                           ORDER BY m.ngaymuon DESC";
            }
            
            dtMuon_All = DatabaseHelper.ExecuteQuery(query, currentViewSite);
            dgvMuon.DataSource = dtMuon_All;
            
            // Đặt tên cột có dấu và đầy đủ
            if (dgvMuon.Columns["madg"] != null)
                dgvMuon.Columns["madg"].HeaderText = "Mã Độc Giả";
            if (dgvMuon.Columns["tendg"] != null)
                dgvMuon.Columns["tendg"].HeaderText = "Tên Độc Giả";
            if (dgvMuon.Columns["masach"] != null)
                dgvMuon.Columns["masach"].HeaderText = "Mã Sách";
            if (dgvMuon.Columns["tensach"] != null)
                dgvMuon.Columns["tensach"].HeaderText = "Tên Sách";
            if (dgvMuon.Columns["ngaymuon"] != null)
                dgvMuon.Columns["ngaymuon"].HeaderText = "Ngày Mượn";
            if (dgvMuon.Columns["ngaytra"] != null)
                dgvMuon.Columns["ngaytra"].HeaderText = "Ngày Trả";
        }

        private void btnThemMuon_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            string doituong = currentViewSite == "Frag1" ? "HS" : currentViewSite == "Frag2" ? "SV" : null;
            string thanhpho = currentViewSite == "Frag1" ? "T1" : currentViewSite == "Frag2" ? "T2" : null;
            using (FormMuon frm = new FormMuon(doituong, thanhpho))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadMuon();
                }
            }
        }

        private void btnSuaMuon_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvMuon.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để sửa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvMuon.SelectedRows[0];
            string madg = row.Cells["madg"].Value.ToString();
            string masach = row.Cells["masach"].Value.ToString();
            DateTime ngaymuon = Convert.ToDateTime(row.Cells["ngaymuon"].Value);
            DateTime? ngaytra = row.Cells["ngaytra"].Value == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(row.Cells["ngaytra"].Value);

            string doituong = currentViewSite == "Frag1" ? "HS" : currentViewSite == "Frag2" ? "SV" : null;
            string thanhpho = currentViewSite == "Frag1" ? "T1" : currentViewSite == "Frag2" ? "T2" : null;
            using (FormMuon frm = new FormMuon(madg, masach, ngaymuon, ngaytra, doituong, thanhpho))
            {
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    LoadMuon();
                }
            }
        }

        private void btnXoaMuon_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (dgvMuon.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một dòng để xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvMuon.SelectedRows[0];
            string madg = row.Cells["madg"].Value.ToString();
            string masach = row.Cells["masach"].Value.ToString();
            DateTime ngaymuon = Convert.ToDateTime(row.Cells["ngaymuon"].Value);

            if (MessageBox.Show($"Bạn có chắc chắn muốn xóa lượt mượn này?", "Xác nhận", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM muon WHERE madg = @madg AND masach = @masach AND ngaymuon = @ngaymuon";
                    int result = DatabaseHelper.ExecuteNonQuery(query, currentViewSite,
                        new SqlParameter("@madg", madg),
                        new SqlParameter("@masach", masach),
                        new SqlParameter("@ngaymuon", ngaymuon));

                    if (result > 0)
                    {
                        MessageBox.Show("Xóa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadMuon();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnTimMuon_Click(object sender, EventArgs e)
        {
            FilterMuon();
        }

        private void txtTimMuon_TextChanged(object sender, EventArgs e)
        {
            FilterMuon();
        }

        private void FilterMuon()
        {
            string keyword = txtTimMuon.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(keyword))
            {
                dgvMuon.DataSource = dtMuon_All;
                return;
            }

            DataTable dtFiltered = dtMuon_All.Clone();
            foreach (DataRow row in dtMuon_All.Rows)
            {
                string madg = row["madg"].ToString().ToLower();
                string masach = row["masach"].ToString().ToLower();
                string tendg = row["tendg"].ToString().ToLower();
                string tensach = row["tensach"].ToString().ToLower();
                if (madg.Contains(keyword) || masach.Contains(keyword) || 
                    tendg.Contains(keyword) || tensach.Contains(keyword))
                {
                    dtFiltered.ImportRow(row);
                }
            }
            dgvMuon.DataSource = dtFiltered;
        }

        private void btnLamMoiMuon_Click(object sender, EventArgs e)
        {
            try
            {
                LoadMuon();
                txtTimMuon.Clear();
                MessageBox.Show("Đã làm mới dữ liệu mượn trả!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi làm mới dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region UI Customization

        private void tabControl1_DrawItem(object sender, DrawItemEventArgs e)
        {
            TabControl tc = sender as TabControl;
            TabPage tp = tc.TabPages[e.Index];
            Brush textBrush = new System.Drawing.SolidBrush(System.Drawing.Color.White);
            Brush backBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(70, 130, 180));
            
            if (e.Index == tc.SelectedIndex)
            {
                backBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(50, 100, 150));
            }
            
            Rectangle r = e.Bounds;
            e.Graphics.FillRectangle(backBrush, r);
            
            StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;
            
            e.Graphics.DrawString(tp.Text, new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold), 
                textBrush, r, sf);
            
            textBrush.Dispose();
            backBrush.Dispose();
        }

        #endregion

        #region Báo Cáo

        private FormBaoCao formBaoCao = null;

        private void SetupBaoCaoTab()
        {
            // Thêm event handler cho tabControl1 để hiển thị báo cáo khi chọn tab
            tabControl1.SelectedIndexChanged += TabControl1_SelectedIndexChanged;
            // Hiển thị báo cáo nếu tab Báo Cáo được chọn ban đầu
            if (tabControl1.SelectedIndex == 5) // Tab Báo Cáo là index 5
            {
                ShowBaoCaoInTab();
            }
        }

        private void TabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Khi chọn tab Báo Cáo (index 5), hiển thị form báo cáo trong tab
            if (tabControl1.SelectedIndex == 5)
            {
                ShowBaoCaoInTab();
            }
            else
            {
                // Khi chọn tab khác, dispose form báo cáo nếu có
                if (formBaoCao != null)
                {
                    formBaoCao.Dispose();
                    formBaoCao = null;
                }
            }
        }

        private void ShowBaoCaoInTab()
        {
            // Nếu form báo cáo chưa được tạo hoặc đã bị dispose
            if (formBaoCao == null || formBaoCao.IsDisposed)
            {
                formBaoCao = new FormBaoCao();
                formBaoCao.TopLevel = false;
                formBaoCao.FormBorderStyle = FormBorderStyle.None;
                formBaoCao.Dock = DockStyle.Fill;
                formBaoCao.Visible = true;
                panelBaoCao.Controls.Clear();
                panelBaoCao.Controls.Add(formBaoCao);
            }
        }

        #endregion

        #region Đăng Xuất

        public bool ShouldLogout { get; private set; } = false;

        private void btnDangXuat_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Bạn có chắc chắn muốn đăng xuất?", "Xác nhận đăng xuất", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                // Đánh dấu cần đăng xuất và đóng form
                ShouldLogout = true;
                this.Close();
            }
        }

        #endregion

        #region Chuyển Dữ Liệu

        private void btnChuyenDuLieu_Click(object sender, EventArgs e)
        {
            // Kiểm tra read-only
            if (currentViewSite != userSite)
            {
                MessageBox.Show("Bạn chỉ có quyền xem dữ liệu của site này!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (FormTransferData frm = new FormTransferData(currentViewSite))
                {
                    frm.ShowDialog();
                    // Sau khi chuyển dữ liệu, có thể refresh dữ liệu nếu cần
                    // LoadAllData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi mở form chuyển dữ liệu: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion
    }
}
