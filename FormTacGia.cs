using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace QLTV
{
    public partial class FormTacGia : Form
    {
        private bool isEditMode = false;
        private string oldMatg = "";
        private string fixedChuyenMon = "";

        public FormTacGia(string chuyenmon = null)
        {
            InitializeComponent();
            if (!string.IsNullOrEmpty(chuyenmon))
            {
                fixedChuyenMon = chuyenmon;
                cmbChuyenMon.Text = chuyenmon;
                cmbChuyenMon.Enabled = false; // Khóa không cho sửa chuyên môn
            }
            this.Text = "Thêm Tác Giả";
        }

        public FormTacGia(string matg, string tentg, string chuyenmon, string fixedChuyenMon = null) : this(fixedChuyenMon)
        {
            isEditMode = true;
            oldMatg = matg;
            txtMatg.Text = matg;
            txtTenTG.Text = tentg;
            cmbChuyenMon.Text = chuyenmon;
            if (!string.IsNullOrEmpty(fixedChuyenMon))
            {
                cmbChuyenMon.Enabled = false; // Khóa không cho sửa chuyên môn
            }
            txtMatg.ReadOnly = true;
            this.Text = "Sửa Tác Giả";
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMatg.Text) || 
                string.IsNullOrWhiteSpace(txtTenTG.Text) || 
                string.IsNullOrWhiteSpace(cmbChuyenMon.Text))
            {
                MessageBox.Show("Vui lòng điền đầy đủ thông tin!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cmbChuyenMon.Text != "DT" && cmbChuyenMon.Text != "MT")
            {
                MessageBox.Show("Chuyên môn phải là DT (Điện tử) hoặc MT (Máy tính)!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (isEditMode)
                {
                    string query = "UPDATE tacgia SET tentg = @tentg, chuyenmon = @chuyenmon WHERE matg = @matg";
                    string chuyenmonValue = !string.IsNullOrEmpty(fixedChuyenMon) ? fixedChuyenMon : cmbChuyenMon.Text.Trim();
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@matg", txtMatg.Text.Trim()),
                        new SqlParameter("@tentg", txtTenTG.Text.Trim()),
                        new SqlParameter("@chuyenmon", chuyenmonValue));

                    if (result > 0)
                    {
                        MessageBox.Show("Sửa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                }
                else
                {
                    string matg = txtMatg.Text.Trim();
                    string chuyenmonValue = !string.IsNullOrEmpty(fixedChuyenMon) ? fixedChuyenMon : cmbChuyenMon.Text.Trim();
                    
                    // Kiểm tra mã tác giả đã tồn tại ở local chưa
                    string checkQuery = "SELECT COUNT(*) FROM tacgia WHERE matg = @matg";
                    int count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(checkQuery, DatabaseHelper.CurrentSite,
                        new SqlParameter("@matg", matg)));
                    
                    if (count > 0)
                    {
                        MessageBox.Show("Mã tác giả đã tồn tại trong site này!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        txtMatg.Focus();
                        return;
                    }
                    
                    // Kiểm tra mã tác giả đã tồn tại ở remote chưa (chỉ khi thêm mới, không phải chuyển dữ liệu)
                    // Chỉ kiểm tra khi đang ở Frag1 hoặc Frag2 (không kiểm tra khi ở QLTV)
                    if (DatabaseHelper.CurrentSite == "Frag1" || DatabaseHelper.CurrentSite == "Frag2")
                    {
                        string remoteSite = DatabaseHelper.CurrentSite == "Frag1" ? "Frag2" : "Frag1";
                        
                        try
                        {
                            string remoteCheckQuery = "SELECT COUNT(*) FROM tacgia WHERE matg = @matg";
                            object remoteCountObj = DatabaseHelper.ExecuteScalar(remoteCheckQuery, remoteSite,
                                new SqlParameter("@matg", matg));
                            
                            int remoteCount = remoteCountObj != null && remoteCountObj != DBNull.Value 
                                ? Convert.ToInt32(remoteCountObj) 
                                : 0;
                            
                            if (remoteCount > 0)
                            {
                                MessageBox.Show($"Mã tác giả đã tồn tại ở {remoteSite}.\n\nĐể chuyển dữ liệu, vui lòng sử dụng chức năng 'Chuyển Dữ Liệu' trong menu.", 
                                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                txtMatg.Focus();
                                return;
                            }
                        }
                        catch (Exception remoteEx)
                        {
                            // Nếu không kiểm tra được remote, chặn thêm để an toàn
                            MessageBox.Show($"Không thể kiểm tra mã tác giả ở {remoteSite}: {remoteEx.Message}\n\nVui lòng kiểm tra kết nối và thử lại.", 
                                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            txtMatg.Focus();
                            return; // Chặn thêm để đảm bảo an toàn
                        }
                    }
                    
                    // Thực hiện INSERT
                    string query = "INSERT INTO tacgia (matg, tentg, chuyenmon) VALUES (@matg, @tentg, @chuyenmon)";
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@matg", matg),
                        new SqlParameter("@tentg", txtTenTG.Text.Trim()),
                        new SqlParameter("@chuyenmon", chuyenmonValue));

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
                // Kiểm tra nếu lỗi do trigger (mã tác giả đã tồn tại ở local)
                if (ex.Message.Contains("đã tồn tại ở T1") || ex.Message.Contains("đã tồn tại ở T2"))
                {
                    MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show("Lỗi: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnHuy_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}

