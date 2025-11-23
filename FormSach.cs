using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace QLTV
{
    public partial class FormSach : Form
    {
        private bool isEditMode = false;
        private string oldMasach = "";

        private string fixedThanhPho = "";

        public FormSach(string thanhpho = null)
        {
            InitializeComponent();
            fixedThanhPho = thanhpho;
            LoadComboBoxes();
            this.Text = "Thêm Sách";
        }

        public FormSach(string masach, string tensach, int namxb, string manxb, string matg, string thanhpho = null) : this(thanhpho)
        {
            isEditMode = true;
            oldMasach = masach;
            txtMasach.Text = masach;
            txtTenSach.Text = tensach;
            txtNamXB.Text = namxb.ToString();
            cmbNhaXB.SelectedValue = manxb;
            cmbTacGia.SelectedValue = matg;
            txtMasach.ReadOnly = true;
            this.Text = "Sửa Sách";
        }

        private void LoadComboBoxes()
        {
            // Load NXB
            string queryNXB;
            if (!string.IsNullOrEmpty(fixedThanhPho))
            {
                queryNXB = $"SELECT manxb, tennxb FROM nhaxb WHERE thanhpho = '{fixedThanhPho}' ORDER BY tennxb";
            }
            else
            {
                queryNXB = "SELECT manxb, tennxb FROM nhaxb ORDER BY tennxb";
            }
            DataTable dtNXB = DatabaseHelper.ExecuteQuery(queryNXB, DatabaseHelper.CurrentSite);
            cmbNhaXB.DataSource = dtNXB;
            cmbNhaXB.DisplayMember = "tennxb";
            cmbNhaXB.ValueMember = "manxb";

            // Load Tác giả
            string queryTG;
            if (!string.IsNullOrEmpty(fixedThanhPho))
            {
                string chuyenmon = fixedThanhPho == "T1" ? "DT" : "MT";
                queryTG = $"SELECT matg, tentg FROM tacgia WHERE chuyenmon = '{chuyenmon}' ORDER BY tentg";
            }
            else
            {
                queryTG = "SELECT matg, tentg FROM tacgia ORDER BY tentg";
            }
            DataTable dtTG = DatabaseHelper.ExecuteQuery(queryTG, DatabaseHelper.CurrentSite);
            cmbTacGia.DataSource = dtTG;
            cmbTacGia.DisplayMember = "tentg";
            cmbTacGia.ValueMember = "matg";
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMasach.Text) || 
                string.IsNullOrWhiteSpace(txtTenSach.Text) || 
                string.IsNullOrWhiteSpace(txtNamXB.Text) ||
                cmbNhaXB.SelectedValue == null ||
                cmbTacGia.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng điền đầy đủ thông tin!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(txtNamXB.Text, out int namxb))
            {
                MessageBox.Show("Năm xuất bản phải là số!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (isEditMode)
                {
                    string query = "UPDATE sach SET tensach = @tensach, namxb = @namxb, manxb = @manxb, matg = @matg WHERE masach = @masach";
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@masach", txtMasach.Text.Trim()),
                        new SqlParameter("@tensach", txtTenSach.Text.Trim()),
                        new SqlParameter("@namxb", namxb),
                        new SqlParameter("@manxb", cmbNhaXB.SelectedValue.ToString()),
                        new SqlParameter("@matg", cmbTacGia.SelectedValue.ToString()));

                    if (result > 0)
                    {
                        MessageBox.Show("Sửa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                }
                else
                {
                    string query = "INSERT INTO sach (masach, tensach, namxb, manxb, matg) VALUES (@masach, @tensach, @namxb, @manxb, @matg)";
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@masach", txtMasach.Text.Trim()),
                        new SqlParameter("@tensach", txtTenSach.Text.Trim()),
                        new SqlParameter("@namxb", namxb),
                        new SqlParameter("@manxb", cmbNhaXB.SelectedValue.ToString()),
                        new SqlParameter("@matg", cmbTacGia.SelectedValue.ToString()));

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
    }
}

