using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace QLTV
{
    public partial class FormMuon : Form
    {
        private bool isEditMode = false;
        private string oldMadg = "";
        private string oldMasach = "";
        private DateTime oldNgaymuon;

        private string fixedDoiTuong = "";
        private string fixedThanhPho = "";

        public FormMuon(string doituong = null, string thanhpho = null)
        {
            InitializeComponent();
            fixedDoiTuong = doituong;
            fixedThanhPho = thanhpho;
            LoadComboBoxes();
            dtpNgayMuon.Value = DateTime.Now;
            dtpNgayTra.Checked = false;
            this.Text = "Thêm Mượn";
        }

        public FormMuon(string madg, string masach, DateTime ngaymuon, DateTime? ngaytra, string doituong = null, string thanhpho = null) : this(doituong, thanhpho)
        {
            isEditMode = true;
            oldMadg = madg;
            oldMasach = masach;
            oldNgaymuon = ngaymuon;
            cmbDocGia.SelectedValue = madg;
            cmbSach.SelectedValue = masach;
            dtpNgayMuon.Value = ngaymuon;
            dtpNgayMuon.Enabled = false;
            cmbDocGia.Enabled = false;
            cmbSach.Enabled = false;
            if (ngaytra.HasValue)
            {
                dtpNgayTra.Checked = true;
                dtpNgayTra.Value = ngaytra.Value;
            }
            this.Text = "Sửa Mượn";
        }

        private void LoadComboBoxes()
        {
            // Load Độc giả
            string queryDG;
            if (!string.IsNullOrEmpty(fixedDoiTuong))
            {
                queryDG = $"SELECT madg, tendg FROM docgia WHERE doituong = '{fixedDoiTuong}' ORDER BY tendg";
            }
            else
            {
                queryDG = "SELECT madg, tendg FROM docgia ORDER BY tendg";
            }
            DataTable dtDG = DatabaseHelper.ExecuteQuery(queryDG, DatabaseHelper.CurrentSite);
            cmbDocGia.DataSource = dtDG;
            cmbDocGia.DisplayMember = "tendg";
            cmbDocGia.ValueMember = "madg";

            // Load Sách
            string querySach;
            if (!string.IsNullOrEmpty(fixedThanhPho))
            {
                querySach = $@"SELECT s.masach, s.tensach FROM sach s 
                              INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                              WHERE nxb.thanhpho = '{fixedThanhPho}' 
                              ORDER BY s.tensach";
            }
            else
            {
                querySach = "SELECT masach, tensach FROM sach ORDER BY tensach";
            }
            DataTable dtSach = DatabaseHelper.ExecuteQuery(querySach, DatabaseHelper.CurrentSite);
            cmbSach.DataSource = dtSach;
            cmbSach.DisplayMember = "tensach";
            cmbSach.ValueMember = "masach";
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (cmbDocGia.SelectedValue == null || cmbSach.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn đầy đủ thông tin!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (isEditMode)
                {
                    // Chỉ cập nhật ngày trả
                    string query = "UPDATE muon SET ngaytra = @ngaytra WHERE madg = @madg AND masach = @masach AND ngaymuon = @ngaymuon";
                    object ngaytraValue = dtpNgayTra.Checked ? (object)dtpNgayTra.Value.Date : DBNull.Value;
                    
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@madg", oldMadg),
                        new SqlParameter("@masach", oldMasach),
                        new SqlParameter("@ngaymuon", oldNgaymuon),
                        new SqlParameter("@ngaytra", ngaytraValue));

                    if (result > 0)
                    {
                        MessageBox.Show("Sửa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                }
                else
                {
                    string query = "INSERT INTO muon (madg, masach, ngaymuon, ngaytra) VALUES (@madg, @masach, @ngaymuon, @ngaytra)";
                    object ngaytraValue = dtpNgayTra.Checked ? (object)dtpNgayTra.Value.Date : DBNull.Value;
                    
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@madg", cmbDocGia.SelectedValue.ToString()),
                        new SqlParameter("@masach", cmbSach.SelectedValue.ToString()),
                        new SqlParameter("@ngaymuon", dtpNgayMuon.Value.Date),
                        new SqlParameter("@ngaytra", ngaytraValue));

                    if (result > 0)
                    {
                        MessageBox.Show("Thêm thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void chkDaTra_CheckedChanged(object sender, EventArgs e)
        {
            dtpNgayTra.Checked = chkDaTra.Checked;
        }
    }
}

