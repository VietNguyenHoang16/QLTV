using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using System.Xml;
using System.IO;

namespace QLTV
{
    public partial class FormLogin : Form
    {
        public string UserSite { get; private set; } // "QLTV", "Frag1", "Frag2"
        public string Username { get; private set; }

        public FormLogin()
        {
            InitializeComponent();
        }

        private void btnDangNhap_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("Vui lòng nhập tên đăng nhập!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Focus();
                return;
            }

            try
            {
                // Kiểm tra đăng nhập từ file Users.config
                string site = ValidateLogin(username, password);
                
                if (!string.IsNullOrEmpty(site))
                {
                    this.Username = username;
                    this.UserSite = site;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Tên đăng nhập hoặc mật khẩu không đúng!", "Lỗi đăng nhập", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi đăng nhập: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string ValidateLogin(string username, string password)
        {
            try
            {
                string configPath = Path.Combine(Application.StartupPath, "Users.config");
                
                // Nếu không tìm thấy file config, sử dụng phương thức cũ (xác định site theo username)
                if (!File.Exists(configPath))
                {
                    // Fallback: xác định site dựa trên username và cho phép đăng nhập với bất kỳ password nào
                    return DetermineSiteByUsername(username);
                }

                // Đọc file Users.config
                XmlDocument doc = new XmlDocument();
                doc.Load(configPath);
                
                XmlNodeList users = doc.SelectNodes("//User");
                
                foreach (XmlNode user in users)
                {
                    string configUsername = user.SelectSingleNode("Username")?.InnerText?.Trim();
                    string configPassword = user.SelectSingleNode("Password")?.InnerText?.Trim();
                    string configSite = user.SelectSingleNode("Site")?.InnerText?.Trim();
                    
                    if (configUsername != null && configUsername.Equals(username, StringComparison.OrdinalIgnoreCase))
                    {
                        // Tìm thấy username, kiểm tra password
                        if (configPassword != null && configPassword == password)
                        {
                            return configSite; // Đăng nhập thành công, trả về site
                        }
                        else
                        {
                            return null; // Password sai
                        }
                    }
                }
                
                // Không tìm thấy username trong config, sử dụng phương thức cũ
                return DetermineSiteByUsername(username);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi đọc file cấu hình: " + ex.Message + "\nSử dụng phương thức xác định site theo username.", 
                    "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                // Fallback: xác định site theo username
                return DetermineSiteByUsername(username);
            }
        }

        private string DetermineSiteByUsername(string username)
        {
            username = username.ToLower();
            
            // Kiểm tra Frag1 (server_T1)
            if (username.Contains("frag1") || username.Contains("t1") || username.Contains("server_t1"))
            {
                return "Frag1";
            }
            
            // Kiểm tra Frag2 (server_T2)
            if (username.Contains("frag2") || username.Contains("t2") || username.Contains("server_t2"))
            {
                return "Frag2";
            }
            
            // Mặc định là QLTV (chính)
            return "QLTV";
        }

        private void btnThoat_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void txtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                btnDangNhap_Click(sender, e);
            }
        }

        private void txtUsername_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                txtPassword.Focus();
            }
        }
    }
}

