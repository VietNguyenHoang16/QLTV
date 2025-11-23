using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace QLTV
{
    public partial class FormDocGia : Form
    {
        private bool isEditMode = false;
        private string oldMadg = "";
        private string fixedDoiTuong = "";

        public FormDocGia(string doituong = null)
        {
            InitializeComponent();
            if (!string.IsNullOrEmpty(doituong))
            {
                fixedDoiTuong = doituong;
                cmbDoiTuong.Text = doituong;
                cmbDoiTuong.Enabled = false; // Khóa không cho sửa đối tượng
            }
            this.Text = "Thêm Độc Giả";
        }

        public FormDocGia(string madg, string tendg, string doituong, string fixedDoiTuong = null) : this(fixedDoiTuong)
        {
            isEditMode = true;
            oldMadg = madg;
            txtMadg.Text = madg;
            txtTenDG.Text = tendg;
            cmbDoiTuong.Text = doituong;
            if (!string.IsNullOrEmpty(fixedDoiTuong))
            {
                cmbDoiTuong.Enabled = false; // Khóa không cho sửa đối tượng
            }
            txtMadg.ReadOnly = true;
            this.Text = "Sửa Độc Giả";
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMadg.Text) || 
                string.IsNullOrWhiteSpace(txtTenDG.Text) || 
                string.IsNullOrWhiteSpace(cmbDoiTuong.Text))
            {
                MessageBox.Show("Vui lòng điền đầy đủ thông tin!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cmbDoiTuong.Text != "HS" && cmbDoiTuong.Text != "SV")
            {
                MessageBox.Show("Đối tượng phải là HS (Học sinh) hoặc SV (Sinh viên)!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (isEditMode)
                {
                    string query = "UPDATE docgia SET tendg = @tendg, doituong = @doituong WHERE madg = @madg";
                    string doituongValue = !string.IsNullOrEmpty(fixedDoiTuong) ? fixedDoiTuong : cmbDoiTuong.Text.Trim();
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@madg", txtMadg.Text.Trim()),
                        new SqlParameter("@tendg", txtTenDG.Text.Trim()),
                        new SqlParameter("@doituong", doituongValue));

                    if (result > 0)
                    {
                        MessageBox.Show("Sửa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                }
                else
                {
                    string madg = txtMadg.Text.Trim();
                    string doituongValue = !string.IsNullOrEmpty(fixedDoiTuong) ? fixedDoiTuong : cmbDoiTuong.Text.Trim();
                    
                    // Kiểm tra mã độc giả đã tồn tại ở local chưa
                    string checkQuery = "SELECT COUNT(*) FROM docgia WHERE madg = @madg";
                    int count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(checkQuery, DatabaseHelper.CurrentSite,
                        new SqlParameter("@madg", madg)));
                    
                    if (count > 0)
                    {
                        MessageBox.Show("Mã độc giả đã tồn tại trong site này!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        txtMadg.Focus();
                        return;
                    }
                    
                    // Kiểm tra mã độc giả đã tồn tại ở remote chưa (chỉ khi thêm mới, không phải chuyển dữ liệu)
                    // Chỉ kiểm tra khi đang ở Frag1 hoặc Frag2 (không kiểm tra khi ở QLTV)
                    if (DatabaseHelper.CurrentSite == "Frag1" || DatabaseHelper.CurrentSite == "Frag2")
                    {
                        string remoteSite = DatabaseHelper.CurrentSite == "Frag1" ? "Frag2" : "Frag1";
                        
                        try
                        {
                            string remoteCheckQuery = "SELECT COUNT(*) FROM docgia WHERE madg = @madg";
                            object remoteCountObj = DatabaseHelper.ExecuteScalar(remoteCheckQuery, remoteSite,
                                new SqlParameter("@madg", madg));
                            
                            int remoteCount = remoteCountObj != null && remoteCountObj != DBNull.Value 
                                ? Convert.ToInt32(remoteCountObj) 
                                : 0;
                            
                            if (remoteCount > 0)
                            {
                                MessageBox.Show($"Mã độc giả đã tồn tại ở {remoteSite}.\n\nĐể chuyển dữ liệu, vui lòng sử dụng chức năng 'Chuyển Dữ Liệu' trong menu.", 
                                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                txtMadg.Focus();
                                return;
                            }
                        }
                        catch (Exception remoteEx)
                        {
                            // Nếu không kiểm tra được remote, chặn thêm để an toàn
                            MessageBox.Show($"Không thể kiểm tra mã độc giả ở {remoteSite}: {remoteEx.Message}\n\nVui lòng kiểm tra kết nối và thử lại.", 
                                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            txtMadg.Focus();
                            return; // Chặn thêm để đảm bảo an toàn
                        }
                    }
                    
                    // Thực hiện INSERT
                    string query = "INSERT INTO docgia (madg, tendg, doituong) VALUES (@madg, @tendg, @doituong)";
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@madg", madg),
                        new SqlParameter("@tendg", txtTenDG.Text.Trim()),
                        new SqlParameter("@doituong", doituongValue));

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
                // Kiểm tra nếu lỗi do trigger (mã độc giả đã tồn tại ở local)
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

