using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace QLTV
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            // Vòng lặp để xử lý đăng nhập và đăng xuất
            while (true)
            {
                // Hiển thị form đăng nhập
                using (FormLogin loginForm = new FormLogin())
                {
                    if (loginForm.ShowDialog() == DialogResult.OK)
                    {
                        // Lưu thông tin đăng nhập
                        DatabaseHelper.CurrentSite = loginForm.UserSite;
                        
                        // Mở form chính
                        Form1 mainForm = new Form1(loginForm.UserSite, loginForm.Username);
                        Application.Run(mainForm);
                        
                        // Kiểm tra nếu người dùng đăng xuất
                        if (mainForm.ShouldLogout)
                        {
                            mainForm.Dispose();
                            continue; // Quay lại vòng lặp để hiển thị form đăng nhập
                        }
                        else
                        {
                            break; // Thoát ứng dụng
                        }
                    }
                    else
                    {
                        break; // Người dùng hủy đăng nhập, thoát ứng dụng
                    }
                }
            }
        }
    }
}
