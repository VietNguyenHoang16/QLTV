using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace QLTV
{
    public partial class FormBaoCao : Form
    {
        public FormBaoCao()
        {
            InitializeComponent();
            ApplyModernUI();
        }

        private void ApplyModernUI()
        {
            // Style DataGridViews
            StyleDataGridView(dgvKetQua2);
            StyleDataGridView(dgvKetQua3);
            StyleDataGridView(dgvKetQua4);
            StyleDataGridView(dgvKetQua6);
            StyleDataGridView(dgvKetQua7);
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

        // Câu 1: Nhập vào tên nhà xuất bản, cho biết tổng số tên sách khác nhau của nhà xuất bản này 
        // được xuất bản trong năm 1998.
        private void btnThucHien1_Click(object sender, EventArgs e)
        {
            string tenNXB = txtTenNXB1.Text.Trim();

            if (string.IsNullOrWhiteSpace(tenNXB))
            {
                MessageBox.Show("Vui lòng nhập tên nhà xuất bản!", "Thông báo", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Query: Đếm số tên sách khác nhau (DISTINCT) của nhà xuất bản xuất bản năm 1998
                string query = @"
                    SELECT COUNT(DISTINCT s.tensach) AS SoLuongSach
                    FROM sach s
                    INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb
                    WHERE nxb.tennxb = @tennxb AND s.namxb = 1998";

                object result = DatabaseHelper.ExecuteScalar(query, DatabaseHelper.CurrentSite,
                    new SqlParameter("@tennxb", tenNXB));

                int soLuong = 0;
                if (result != null && result != DBNull.Value)
                {
                    soLuong = Convert.ToInt32(result);
                }

                txtKetQua1.Text = soLuong.ToString();
                
                if (soLuong == 0)
                {
                    MessageBox.Show($"Không tìm thấy sách nào của nhà xuất bản '{tenNXB}' xuất bản trong năm 1998.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thực hiện truy vấn: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtKetQua1.Clear();
            }
        }

        // Câu 2: Nhập vào tên nhà xuất bản, cho biết mã sách và tên sách của các sách 
        // thuộc nhà xuất bản này mà chưa có độc giả nào mượn.
        private void btnThucHien2_Click(object sender, EventArgs e)
        {
            string tenNXB = txtTenNXB2.Text.Trim();

            if (string.IsNullOrWhiteSpace(tenNXB))
            {
                MessageBox.Show("Vui lòng nhập tên nhà xuất bản!", "Thông báo", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Query: Tìm các sách của nhà xuất bản chưa được mượn
                // Sử dụng LEFT JOIN với muon và WHERE muon.masach IS NULL
                string query = @"
                    SELECT s.masach AS N'Mã Sách', s.tensach AS N'Tên Sách'
                    FROM sach s
                    INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb
                    LEFT JOIN muon m ON s.masach = m.masach
                    WHERE nxb.tennxb = @tennxb AND m.masach IS NULL
                    ORDER BY s.masach";

                DataTable dt = DatabaseHelper.ExecuteQuery(query, DatabaseHelper.CurrentSite,
                    new SqlParameter("@tennxb", tenNXB));

                dgvKetQua2.DataSource = dt;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show($"Tất cả sách của nhà xuất bản '{tenNXB}' đều đã được mượn.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"Tìm thấy {dt.Rows.Count} sách chưa được mượn.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thực hiện truy vấn: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                dgvKetQua2.DataSource = null;
            }
        }

        // Câu 3: Cho biết mã và tên của các nhà xuất bản có sách được độc giả mượn
        private void btnThucHien3_Click(object sender, EventArgs e)
        {
            try
            {
                // Query: Tìm các nhà xuất bản có sách được mượn
                // Sử dụng DISTINCT để loại bỏ trùng lặp
                string query = @"
                    SELECT DISTINCT nxb.manxb AS N'Mã Nhà Xuất Bản', 
                           nxb.tennxb AS N'Tên Nhà Xuất Bản'
                    FROM nhaxb nxb
                    INNER JOIN sach s ON nxb.manxb = s.manxb
                    INNER JOIN muon m ON s.masach = m.masach
                    ORDER BY nxb.manxb";

                DataTable dt = DatabaseHelper.ExecuteQuery(query, DatabaseHelper.CurrentSite);

                dgvKetQua3.DataSource = dt;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không có nhà xuất bản nào có sách được mượn.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"Tìm thấy {dt.Rows.Count} nhà xuất bản có sách được mượn.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thực hiện truy vấn: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                dgvKetQua3.DataSource = null;
            }
        }

        // Câu 4: Nhập vào mã tác giả, cho biết mã sách và tên sách của các sách do tác giả này viết 
        // mà được mượn với ngày mượn nằm trong khoảng từ ngày 01/01/1999 đến ngày 30/06/1999.
        private void btnThucHien4_Click(object sender, EventArgs e)
        {
            string matg = txtMatg4.Text.Trim();

            if (string.IsNullOrWhiteSpace(matg))
            {
                MessageBox.Show("Vui lòng nhập mã tác giả!", "Thông báo", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string query = @"
                    SELECT DISTINCT s.masach AS N'Mã Sách', s.tensach AS N'Tên Sách'
                    FROM sach s
                    INNER JOIN tacgia tg ON s.matg = tg.matg
                    INNER JOIN muon m ON s.masach = m.masach
                    WHERE tg.matg = @matg 
                    AND m.ngaymuon >= '1999-01-01' 
                    AND m.ngaymuon <= '1999-06-30'
                    ORDER BY s.masach";

                DataTable dt = DatabaseHelper.ExecuteQuery(query, DatabaseHelper.CurrentSite,
                    new SqlParameter("@matg", matg));

                dgvKetQua4.DataSource = dt;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show($"Không tìm thấy sách nào của tác giả '{matg}' được mượn trong khoảng thời gian từ 01/01/1999 đến 30/06/1999.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"Tìm thấy {dt.Rows.Count} sách được mượn trong khoảng thời gian từ 01/01/1999 đến 30/06/1999.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thực hiện truy vấn: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                dgvKetQua4.DataSource = null;
            }
        }

        // Câu 5: Sửa thành phố từ 'T2' thành 'T1' của nhà xuất bản có tên là 'KHKT'.
        private void btnThucHien5_Click(object sender, EventArgs e)
        {
            try
            {
                // Kiểm tra nhà xuất bản KHKT có tồn tại không
                string checkQuery = "SELECT COUNT(*) FROM nhaxb WHERE tennxb = @tennxb";
                int count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(checkQuery, DatabaseHelper.CurrentSite,
                    new SqlParameter("@tennxb", "KHKT")));

                if (count == 0)
                {
                    MessageBox.Show("Không tìm thấy nhà xuất bản có tên 'KHKT'.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Kiểm tra thanhpho hiện tại
                string checkThanhphoQuery = "SELECT thanhpho FROM nhaxb WHERE tennxb = @tennxb";
                object currentThanhpho = DatabaseHelper.ExecuteScalar(checkThanhphoQuery, DatabaseHelper.CurrentSite,
                    new SqlParameter("@tennxb", "KHKT"));

                if (currentThanhpho != null && currentThanhpho.ToString() == "T1")
                {
                    MessageBox.Show("Nhà xuất bản 'KHKT' đã có thành phố là 'T1' rồi.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Thực hiện UPDATE
                string updateQuery = "UPDATE nhaxb SET thanhpho = 'T1' WHERE tennxb = @tennxb AND thanhpho = 'T2'";
                int result = DatabaseHelper.ExecuteNonQuery(updateQuery, DatabaseHelper.CurrentSite,
                    new SqlParameter("@tennxb", "KHKT"));

                if (result > 0)
                {
                    MessageBox.Show("Đã sửa thành phố của nhà xuất bản 'KHKT' từ 'T2' thành 'T1' thành công!", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtKetQua5.Text = "Đã cập nhật thành công";
                }
                else
                {
                    MessageBox.Show("Không thể cập nhật. Có thể nhà xuất bản 'KHKT' không có thành phố là 'T2'.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtKetQua5.Text = "Không thể cập nhật";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thực hiện cập nhật: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtKetQua5.Text = "Lỗi";
            }
        }

        // Câu 6: Cho biết mã và tên của các nhà xuất bản có số lượng sách được in là nhiều nhất.
        // Chỉ xét các nhà xuất bản có in sách.
        private void btnThucHien6_Click(object sender, EventArgs e)
        {
            try
            {
                // Query: Tìm nhà xuất bản có số lượng sách nhiều nhất
                // Sử dụng GROUP BY và HAVING để chỉ lấy nhà xuất bản có sách
                // Sử dụng TOP với ORDER BY để lấy số lượng lớn nhất
                string query = @"
                    SELECT TOP 1 WITH TIES
                           nxb.manxb AS N'Mã Nhà Xuất Bản',
                           nxb.tennxb AS N'Tên Nhà Xuất Bản',
                           COUNT(s.masach) AS N'Số Lượng Sách'
                    FROM nhaxb nxb
                    INNER JOIN sach s ON nxb.manxb = s.manxb
                    GROUP BY nxb.manxb, nxb.tennxb
                    ORDER BY COUNT(s.masach) DESC";

                DataTable dt = DatabaseHelper.ExecuteQuery(query, DatabaseHelper.CurrentSite);

                dgvKetQua6.DataSource = dt;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không có nhà xuất bản nào có sách.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    int soLuong = Convert.ToInt32(dt.Rows[0]["Số Lượng Sách"]);
                    MessageBox.Show($"Tìm thấy {dt.Rows.Count} nhà xuất bản có số lượng sách nhiều nhất ({soLuong} sách).", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thực hiện truy vấn: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                dgvKetQua6.DataSource = null;
            }
        }

        // Câu 7: Nhập vào tên nhà xuất bản và mã tác giả, cho biết mã và tên của các sách 
        // do tác giả này viết và do nhà xuất bản này xuất bản.
        private void btnThucHien7_Click(object sender, EventArgs e)
        {
            string tenNXB = txtTenNXB7.Text.Trim();
            string matg = txtMatg7.Text.Trim();

            if (string.IsNullOrWhiteSpace(tenNXB))
            {
                MessageBox.Show("Vui lòng nhập tên nhà xuất bản!", "Thông báo", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(matg))
            {
                MessageBox.Show("Vui lòng nhập mã tác giả!", "Thông báo", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string query = @"
                    SELECT s.masach AS N'Mã Sách', s.tensach AS N'Tên Sách'
                    FROM sach s
                    INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb
                    INNER JOIN tacgia tg ON s.matg = tg.matg
                    WHERE nxb.tennxb = @tennxb AND tg.matg = @matg
                    ORDER BY s.masach";

                DataTable dt = DatabaseHelper.ExecuteQuery(query, DatabaseHelper.CurrentSite,
                    new SqlParameter("@tennxb", tenNXB),
                    new SqlParameter("@matg", matg));

                dgvKetQua7.DataSource = dt;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show($"Không tìm thấy sách nào do tác giả '{matg}' viết và do nhà xuất bản '{tenNXB}' xuất bản.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"Tìm thấy {dt.Rows.Count} sách do tác giả '{matg}' viết và do nhà xuất bản '{tenNXB}' xuất bản.", 
                        "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thực hiện truy vấn: " + ex.Message, "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                dgvKetQua7.DataSource = null;
            }
        }
    }
}



