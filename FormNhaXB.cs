using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace QLTV
{
    public partial class FormNhaXB : Form
    {
        private bool isEditMode = false;
        private string oldManxb = "";
        private string fixedThanhPho = "";

        public FormNhaXB(string thanhpho = null)
        {
            InitializeComponent();
            if (!string.IsNullOrEmpty(thanhpho))
            {
                fixedThanhPho = thanhpho;
                cmbThanhPho.Text = thanhpho;
                cmbThanhPho.Enabled = false; // Khóa không cho sửa thành phố
            }
            this.Text = "Thêm Nhà Xuất Bản";
        }

        public FormNhaXB(string manxb, string tennxb, string thanhpho, string fixedThanhPho = null) : this(fixedThanhPho)
        {
            isEditMode = true;
            oldManxb = manxb;
            txtManxb.Text = manxb;
            txtTenNXB.Text = tennxb;
            cmbThanhPho.Text = thanhpho;
            if (!string.IsNullOrEmpty(fixedThanhPho))
            {
                cmbThanhPho.Enabled = false; // Khóa không cho sửa thành phố
            }
            txtManxb.ReadOnly = true;
            this.Text = "Sửa Nhà Xuất Bản";
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtManxb.Text) || 
                string.IsNullOrWhiteSpace(txtTenNXB.Text) || 
                string.IsNullOrWhiteSpace(cmbThanhPho.Text))
            {
                MessageBox.Show("Vui lòng điền đầy đủ thông tin!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cmbThanhPho.Text != "T1" && cmbThanhPho.Text != "T2")
            {
                MessageBox.Show("Thành phố phải là T1 hoặc T2!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (isEditMode)
                {
                    string query = "UPDATE nhaxb SET tennxb = @tennxb, thanhpho = @thanhpho WHERE manxb = @manxb";
                    string thanhphoValue = !string.IsNullOrEmpty(fixedThanhPho) ? fixedThanhPho : cmbThanhPho.Text.Trim();
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@manxb", txtManxb.Text.Trim()),
                        new SqlParameter("@tennxb", txtTenNXB.Text.Trim()),
                        new SqlParameter("@thanhpho", thanhphoValue));

                    if (result > 0)
                    {
                        MessageBox.Show("Sửa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                }
                else
                {
                    string manxb = txtManxb.Text.Trim();
                    string thanhphoValue = !string.IsNullOrEmpty(fixedThanhPho) ? fixedThanhPho : cmbThanhPho.Text.Trim();
                    
                    // Kiểm tra mã NXB đã tồn tại ở local chưa
                    string checkQuery = "SELECT COUNT(*) FROM nhaxb WHERE manxb = @manxb";
                    int count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(checkQuery, DatabaseHelper.CurrentSite,
                        new SqlParameter("@manxb", manxb)));
                    
                    if (count > 0)
                    {
                        MessageBox.Show("Mã nhà xuất bản đã tồn tại trong site này!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        txtManxb.Focus();
                        return;
                    }
                    
                    // Kiểm tra mã NXB đã tồn tại ở remote chưa (chỉ khi thêm mới, không phải chuyển dữ liệu)
                    // Chỉ kiểm tra khi đang ở Frag1 hoặc Frag2 (không kiểm tra khi ở QLTV)
                    if (DatabaseHelper.CurrentSite == "Frag1" || DatabaseHelper.CurrentSite == "Frag2")
                    {
                        string remoteSite = DatabaseHelper.CurrentSite == "Frag1" ? "Frag2" : "Frag1";
                        
                        try
                        {
                            string remoteCheckQuery = "SELECT COUNT(*) FROM nhaxb WHERE manxb = @manxb";
                            object remoteCountObj = DatabaseHelper.ExecuteScalar(remoteCheckQuery, remoteSite,
                                new SqlParameter("@manxb", manxb));
                            
                            int remoteCount = remoteCountObj != null && remoteCountObj != DBNull.Value 
                                ? Convert.ToInt32(remoteCountObj) 
                                : 0;
                            
                            if (remoteCount > 0)
                            {
                                MessageBox.Show($"Mã nhà xuất bản đã tồn tại ở {remoteSite}.\n\nĐể chuyển dữ liệu, vui lòng sử dụng chức năng 'Chuyển Dữ Liệu' trong menu.", 
                                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                txtManxb.Focus();
                                return;
                            }
                        }
                        catch (Exception remoteEx)
                        {
                            // Nếu không kiểm tra được remote, chặn thêm để an toàn
                            MessageBox.Show($"Không thể kiểm tra mã nhà xuất bản ở {remoteSite}: {remoteEx.Message}\n\nVui lòng kiểm tra kết nối và thử lại.", 
                                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            txtManxb.Focus();
                            return; // Chặn thêm để đảm bảo an toàn
                        }
                    }
                    
                    // Thực hiện INSERT
                    string query = "INSERT INTO nhaxb (manxb, tennxb, thanhpho) VALUES (@manxb, @tennxb, @thanhpho)";
                    int result = DatabaseHelper.ExecuteNonQuery(query, DatabaseHelper.CurrentSite,
                        new SqlParameter("@manxb", manxb),
                        new SqlParameter("@tennxb", txtTenNXB.Text.Trim()),
                        new SqlParameter("@thanhpho", thanhphoValue));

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
                // Kiểm tra nếu lỗi do trigger (mã NXB đã tồn tại ở local)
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

