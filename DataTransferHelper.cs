using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace QLTV
{
    public class TransferResult
    {
        public bool Success { get; set; }
        public int RecordsTransferred { get; set; }
        public int RecordsSkipped { get; set; }
        public string Message { get; set; }
        public List<string> Errors { get; set; }

        public TransferResult()
        {
            Errors = new List<string>();
        }
    }

    public static class DataTransferHelper
    {
        private static string GetConnectionString(string site)
        {
            switch (site)
            {
                case "Frag1":
                    return ConfigurationManager.ConnectionStrings["QLTVConnection_Frag1"].ConnectionString;
                case "Frag2":
                    return ConfigurationManager.ConnectionStrings["QLTVConnection_Frag2"].ConnectionString;
                default:
                    return ConfigurationManager.ConnectionStrings["QLTVConnection"].ConnectionString;
            }
        }

        // Kiểm tra record đã tồn tại trong target database
        private static bool CheckExists(string table, string keyColumn, string keyValue, string connectionString)
        {
            try
            {
                string query = $"SELECT COUNT(*) FROM {table} WHERE {keyColumn} = @keyValue";
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@keyValue", keyValue);
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        return count > 0;
                    }
                }
            }
            catch
            {
                // Nếu có lỗi khi check, return false - lỗi sẽ được bắt khi insert
                return false;
            }
        }

        // Kiểm tra nhà xuất bản tồn tại và trả về thanhpho hiện tại (null nếu không tồn tại)
        // Có thể kiểm tra trong transaction hoặc với connection string riêng
        private static string GetNhaXBThanhpho(string manxb, SqlConnection conn, SqlTransaction trans = null)
        {
            try
            {
                string query = "SELECT thanhpho FROM nhaxb WHERE manxb = @manxb";
                using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@manxb", manxb);
                    object result = cmd.ExecuteScalar();
                    return result != null ? result.ToString() : null;
                }
            }
            catch
            {
                return null;
            }
        }

        // Kiểm tra tác giả tồn tại và trả về chuyenmon hiện tại (null nếu không tồn tại)
        private static string GetTacGiaChuyenmon(string matg, SqlConnection conn, SqlTransaction trans = null)
        {
            try
            {
                string query = "SELECT chuyenmon FROM tacgia WHERE matg = @matg";
                using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@matg", matg);
                    object result = cmd.ExecuteScalar();
                    return result != null ? result.ToString() : null;
                }
            }
            catch
            {
                return null;
            }
        }

        // Kiểm tra độc giả tồn tại và trả về doituong hiện tại (null nếu không tồn tại)
        private static string GetDocGiaDoituong(string madg, SqlConnection conn, SqlTransaction trans = null)
        {
            try
            {
                string query = "SELECT doituong FROM docgia WHERE madg = @madg";
                using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@madg", madg);
                    object result = cmd.ExecuteScalar();
                    return result != null ? result.ToString() : null;
                }
            }
            catch
            {
                return null;
            }
        }

        // Chuyển Nhà Xuất Bản
        public static TransferResult TransferNhaXB(List<string> manxbList, string sourceSite, string targetSite)
        {
            TransferResult result = new TransferResult();
            string sourceConn = GetConnectionString(sourceSite);
            string targetConn = GetConnectionString(targetSite);
            List<string> transferredManxb = new List<string>(); // Lưu danh sách đã chuyển thành công

            // Xác định giá trị phân mảnh
            string sourceThanhpho = sourceSite == "Frag1" ? "T1" : "T2";
            string targetThanhpho = targetSite == "Frag1" ? "T1" : "T2";

            try
            {
                // Load dữ liệu từ source
                string query = $"SELECT manxb, tennxb, thanhpho FROM nhaxb WHERE thanhpho = '{sourceThanhpho}' AND manxb IN ({string.Join(",", manxbList.Select(m => $"'{m}'"))})";

                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(sourceConn))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.Fill(dt);
                    }
                }

                // Insert vào target
                using (SqlConnection targetConnObj = new SqlConnection(targetConn))
                {
                    targetConnObj.Open();
                    using (SqlTransaction trans = targetConnObj.BeginTransaction())
                    {
                        try
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string manxb = row["manxb"].ToString();
                                string tennxb = row["tennxb"].ToString();
                                
                                // Kiểm tra nhà xuất bản đã tồn tại trong TARGET database và lấy thanhpho hiện tại
                                // Kiểm tra trong transaction để tránh race condition
                                string existingThanhpho = GetNhaXBThanhpho(manxb, targetConnObj, trans);
                                
                                if (existingThanhpho != null)
                                {
                                    // Nếu đã tồn tại với thanhpho đúng (targetThanhpho), bỏ qua
                                    if (existingThanhpho == targetThanhpho)
                                    {
                                        result.RecordsSkipped++;
                                        result.Errors.Add($"Mã NXB '{manxb}' đã tồn tại trong {targetSite} với thanhpho = '{targetThanhpho}'.");
                                        continue;
                                    }
                                    
                                    // Nếu tồn tại nhưng với thanhpho sai (do replication), cập nhật thanhpho
                                    // Đây là trường hợp merge replication có thể tạo ra
                                    try
                                    {
                                        string updateQuery = $"UPDATE nhaxb SET tennxb = @tennxb, thanhpho = '{targetThanhpho}' WHERE manxb = @manxb";
                                        using (SqlCommand cmd = new SqlCommand(updateQuery, targetConnObj, trans))
                                        {
                                            cmd.Parameters.AddWithValue("@manxb", manxb);
                                            cmd.Parameters.AddWithValue("@tennxb", tennxb);
                                            int rowsAffected = cmd.ExecuteNonQuery();
                                            if (rowsAffected > 0)
                                            {
                                                transferredManxb.Add(manxb); // Lưu lại để xóa sau
                                                result.RecordsTransferred++;
                                            }
                                        }
                                    }
                                    catch (Exception updateEx)
                                    {
                                        result.RecordsSkipped++;
                                        result.Errors.Add($"Không thể cập nhật mã NXB '{manxb}' trong {targetSite}: {updateEx.Message}");
                                    }
                                }
                                else
                                {
                                    // Chưa tồn tại, insert mới
                                    try
                                    {
                                        string insertQuery = $"INSERT INTO nhaxb (manxb, tennxb, thanhpho) VALUES (@manxb, @tennxb, '{targetThanhpho}')";
                                        using (SqlCommand cmd = new SqlCommand(insertQuery, targetConnObj, trans))
                                        {
                                            cmd.Parameters.AddWithValue("@manxb", manxb);
                                            cmd.Parameters.AddWithValue("@tennxb", tennxb);
                                            cmd.ExecuteNonQuery();
                                            transferredManxb.Add(manxb); // Lưu lại để xóa sau
                                            result.RecordsTransferred++;
                                        }
                                    }
                                    catch (SqlException sqlEx)
                                    {
                                        // Bắt lỗi duplicate key từ SQL Server (race condition)
                                        if (sqlEx.Number == 2627 || sqlEx.Number == 2601) // Duplicate key error
                                        {
                                            result.RecordsSkipped++;
                                            result.Errors.Add($"Mã NXB '{manxb}' đã tồn tại trong {targetSite} (SQL Server constraint - có thể do replication).");
                                        }
                                        else
                                        {
                                            throw; // Re-throw nếu không phải duplicate key error
                                        }
                                    }
                                }
                            }
                            trans.Commit();
                            
                            // Sau khi commit thành công, xóa dữ liệu khỏi source
                            if (transferredManxb.Count > 0)
                            {
                                DeleteFromSource("nhaxb", "manxb", transferredManxb, sourceConn, result, sourceSite);
                            }
                            
                            result.Success = true;
                            result.Message = $"Đã chuyển {result.RecordsTransferred} nhà xuất bản, bỏ qua {result.RecordsSkipped} bản ghi đã tồn tại.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            throw ex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Lỗi khi chuyển dữ liệu: " + ex.Message;
                result.Errors.Add(ex.Message);
            }

            return result;
        }

        // Chuyển Tác Giả
        public static TransferResult TransferTacGia(List<string> matgList, string sourceSite, string targetSite)
        {
            TransferResult result = new TransferResult();
            string sourceConn = GetConnectionString(sourceSite);
            string targetConn = GetConnectionString(targetSite);
            List<string> transferredMatg = new List<string>(); // Lưu danh sách đã chuyển thành công

            // Xác định giá trị phân mảnh
            string sourceChuyenmon = sourceSite == "Frag1" ? "DT" : "MT";
            string targetChuyenmon = targetSite == "Frag1" ? "DT" : "MT";

            try
            {
                // Load dữ liệu từ source
                string query = $"SELECT matg, tentg, chuyenmon FROM tacgia WHERE chuyenmon = '{sourceChuyenmon}' AND matg IN ({string.Join(",", matgList.Select(m => $"'{m}'"))})";

                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(sourceConn))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.Fill(dt);
                    }
                }

                // Insert vào target
                using (SqlConnection targetConnObj = new SqlConnection(targetConn))
                {
                    targetConnObj.Open();
                    using (SqlTransaction trans = targetConnObj.BeginTransaction())
                    {
                        try
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string matg = row["matg"].ToString();
                                string tentg = row["tentg"].ToString();
                                
                                // Kiểm tra tác giả đã tồn tại trong TARGET database và lấy chuyenmon hiện tại
                                string existingChuyenmon = GetTacGiaChuyenmon(matg, targetConnObj, trans);
                                
                                if (existingChuyenmon != null)
                                {
                                    // Nếu đã tồn tại với chuyenmon đúng (targetChuyenmon), bỏ qua
                                    if (existingChuyenmon == targetChuyenmon)
                                    {
                                        result.RecordsSkipped++;
                                        result.Errors.Add($"Mã tác giả '{matg}' đã tồn tại trong {targetSite} với chuyenmon = '{targetChuyenmon}'.");
                                        continue;
                                    }
                                    
                                    // Nếu tồn tại nhưng với chuyenmon sai (do replication), cập nhật chuyenmon
                                    try
                                    {
                                        string updateQuery = $"UPDATE tacgia SET tentg = @tentg, chuyenmon = '{targetChuyenmon}' WHERE matg = @matg";
                                        using (SqlCommand cmd = new SqlCommand(updateQuery, targetConnObj, trans))
                                        {
                                            cmd.Parameters.AddWithValue("@matg", matg);
                                            cmd.Parameters.AddWithValue("@tentg", tentg);
                                            int rowsAffected = cmd.ExecuteNonQuery();
                                            if (rowsAffected > 0)
                                            {
                                                transferredMatg.Add(matg); // Lưu lại để xóa sau
                                                result.RecordsTransferred++;
                                            }
                                        }
                                    }
                                    catch (Exception updateEx)
                                    {
                                        result.RecordsSkipped++;
                                        result.Errors.Add($"Không thể cập nhật mã tác giả '{matg}' trong {targetSite}: {updateEx.Message}");
                                    }
                                }
                                else
                                {
                                    // Chưa tồn tại, insert mới
                                    try
                                    {
                                        string insertQuery = $"INSERT INTO tacgia (matg, tentg, chuyenmon) VALUES (@matg, @tentg, '{targetChuyenmon}')";
                                        using (SqlCommand cmd = new SqlCommand(insertQuery, targetConnObj, trans))
                                        {
                                            cmd.Parameters.AddWithValue("@matg", matg);
                                            cmd.Parameters.AddWithValue("@tentg", tentg);
                                            cmd.ExecuteNonQuery();
                                            transferredMatg.Add(matg); // Lưu lại để xóa sau
                                            result.RecordsTransferred++;
                                        }
                                    }
                                    catch (SqlException sqlEx)
                                    {
                                        // Bắt lỗi duplicate key từ SQL Server (race condition)
                                        if (sqlEx.Number == 2627 || sqlEx.Number == 2601) // Duplicate key error
                                        {
                                            result.RecordsSkipped++;
                                            result.Errors.Add($"Mã tác giả '{matg}' đã tồn tại trong {targetSite} (SQL Server constraint - có thể do replication).");
                                        }
                                        else
                                        {
                                            throw; // Re-throw nếu không phải duplicate key error
                                        }
                                    }
                                }
                            }
                            trans.Commit();
                            
                            // Sau khi commit thành công, xóa dữ liệu khỏi source
                            if (transferredMatg.Count > 0)
                            {
                                DeleteFromSource("tacgia", "matg", transferredMatg, sourceConn, result, sourceSite);
                            }
                            
                            result.Success = true;
                            result.Message = $"Đã chuyển {result.RecordsTransferred} tác giả, bỏ qua {result.RecordsSkipped} bản ghi đã tồn tại.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            throw ex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Lỗi khi chuyển dữ liệu: " + ex.Message;
                result.Errors.Add(ex.Message);
            }

            return result;
        }

        // Chuyển Độc Giả
        public static TransferResult TransferDocGia(List<string> madgList, string sourceSite, string targetSite)
        {
            TransferResult result = new TransferResult();
            string sourceConn = GetConnectionString(sourceSite);
            string targetConn = GetConnectionString(targetSite);
            List<string> transferredMadg = new List<string>(); // Lưu danh sách đã chuyển thành công

            // Xác định giá trị phân mảnh
            string sourceDoituong = sourceSite == "Frag1" ? "HS" : "SV";
            string targetDoituong = targetSite == "Frag1" ? "HS" : "SV";

            try
            {
                // Load dữ liệu từ source
                string query = $"SELECT madg, tendg, doituong FROM docgia WHERE doituong = '{sourceDoituong}' AND madg IN ({string.Join(",", madgList.Select(m => $"'{m}'"))})";

                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(sourceConn))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.Fill(dt);
                    }
                }

                // Insert vào target
                using (SqlConnection targetConnObj = new SqlConnection(targetConn))
                {
                    targetConnObj.Open();
                    using (SqlTransaction trans = targetConnObj.BeginTransaction())
                    {
                        try
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string madg = row["madg"].ToString();
                                string tendg = row["tendg"].ToString();
                                
                                // Kiểm tra độc giả đã tồn tại trong TARGET database và lấy doituong hiện tại
                                string existingDoituong = GetDocGiaDoituong(madg, targetConnObj, trans);
                                
                                if (existingDoituong != null)
                                {
                                    // Nếu đã tồn tại với doituong đúng (targetDoituong), bỏ qua
                                    if (existingDoituong == targetDoituong)
                                    {
                                        result.RecordsSkipped++;
                                        result.Errors.Add($"Mã độc giả '{madg}' đã tồn tại trong {targetSite} với doituong = '{targetDoituong}'.");
                                        continue;
                                    }
                                    
                                    // Nếu tồn tại nhưng với doituong sai (do replication), cập nhật doituong
                                    try
                                    {
                                        string updateQuery = $"UPDATE docgia SET tendg = @tendg, doituong = '{targetDoituong}' WHERE madg = @madg";
                                        using (SqlCommand cmd = new SqlCommand(updateQuery, targetConnObj, trans))
                                        {
                                            cmd.Parameters.AddWithValue("@madg", madg);
                                            cmd.Parameters.AddWithValue("@tendg", tendg);
                                            int rowsAffected = cmd.ExecuteNonQuery();
                                            if (rowsAffected > 0)
                                            {
                                                transferredMadg.Add(madg); // Lưu lại để xóa sau
                                                result.RecordsTransferred++;
                                            }
                                        }
                                    }
                                    catch (Exception updateEx)
                                    {
                                        result.RecordsSkipped++;
                                        result.Errors.Add($"Không thể cập nhật mã độc giả '{madg}' trong {targetSite}: {updateEx.Message}");
                                    }
                                }
                                else
                                {
                                    // Chưa tồn tại, insert mới
                                    try
                                    {
                                        string insertQuery = $"INSERT INTO docgia (madg, tendg, doituong) VALUES (@madg, @tendg, '{targetDoituong}')";
                                        using (SqlCommand cmd = new SqlCommand(insertQuery, targetConnObj, trans))
                                        {
                                            cmd.Parameters.AddWithValue("@madg", madg);
                                            cmd.Parameters.AddWithValue("@tendg", tendg);
                                            cmd.ExecuteNonQuery();
                                            transferredMadg.Add(madg); // Lưu lại để xóa sau
                                            result.RecordsTransferred++;
                                        }
                                    }
                                    catch (SqlException sqlEx)
                                    {
                                        // Bắt lỗi duplicate key từ SQL Server (race condition)
                                        if (sqlEx.Number == 2627 || sqlEx.Number == 2601) // Duplicate key error
                                        {
                                            result.RecordsSkipped++;
                                            result.Errors.Add($"Mã độc giả '{madg}' đã tồn tại trong {targetSite} (SQL Server constraint - có thể do replication).");
                                        }
                                        else
                                        {
                                            throw; // Re-throw nếu không phải duplicate key error
                                        }
                                    }
                                }
                            }
                            trans.Commit();
                            
                            // Sau khi commit thành công, xóa dữ liệu khỏi source
                            if (transferredMadg.Count > 0)
                            {
                                DeleteFromSource("docgia", "madg", transferredMadg, sourceConn, result, sourceSite);
                            }
                            
                            result.Success = true;
                            result.Message = $"Đã chuyển {result.RecordsTransferred} độc giả, bỏ qua {result.RecordsSkipped} bản ghi đã tồn tại.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            throw ex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Lỗi khi chuyển dữ liệu: " + ex.Message;
                result.Errors.Add(ex.Message);
            }

            return result;
        }

        // Chuyển Sách
        public static TransferResult TransferSach(List<string> masachList, string sourceSite, string targetSite)
        {
            TransferResult result = new TransferResult();
            string sourceConn = GetConnectionString(sourceSite);
            string targetConn = GetConnectionString(targetSite);
            List<string> transferredMasach = new List<string>(); // Lưu danh sách đã chuyển thành công

            // Xác định giá trị phân mảnh
            string sourceThanhpho = sourceSite == "Frag1" ? "T1" : "T2";

            try
            {
                // Load dữ liệu từ source (có join với nhaxb để lọc)
                string query = $@"SELECT s.masach, s.tensach, s.namxb, s.manxb, s.matg 
                               FROM sach s 
                               INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                               WHERE nxb.thanhpho = '{sourceThanhpho}' AND s.masach IN ({string.Join(",", masachList.Select(m => $"'{m}'"))})";

                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(sourceConn))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.Fill(dt);
                    }
                }

                // Insert vào target
                using (SqlConnection targetConnObj = new SqlConnection(targetConn))
                {
                    targetConnObj.Open();
                    using (SqlTransaction trans = targetConnObj.BeginTransaction())
                    {
                        try
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string masach = row["masach"].ToString();
                                string manxb = row["manxb"].ToString();
                                string matg = row["matg"].ToString();
                                
                                // Kiểm tra masach đã tồn tại chưa
                                if (CheckExists("sach", "masach", masach, targetConn))
                                {
                                    result.RecordsSkipped++;
                                    continue;
                                }

                                // Kiểm tra manxb có tồn tại trong target không
                                if (!CheckExists("nhaxb", "manxb", manxb, targetConn))
                                {
                                    result.Errors.Add($"Mã nhà xuất bản {manxb} chưa tồn tại trong {targetSite}. Vui lòng chuyển nhà xuất bản trước.");
                                    result.RecordsSkipped++;
                                    continue;
                                }

                                // Kiểm tra matg có tồn tại trong target không
                                if (!CheckExists("tacgia", "matg", matg, targetConn))
                                {
                                    result.Errors.Add($"Mã tác giả {matg} chưa tồn tại trong {targetSite}. Vui lòng chuyển tác giả trước.");
                                    result.RecordsSkipped++;
                                    continue;
                                }

                                // Insert sách
                                string insertQuery = "INSERT INTO sach (masach, tensach, namxb, manxb, matg) VALUES (@masach, @tensach, @namxb, @manxb, @matg)";
                                using (SqlCommand cmd = new SqlCommand(insertQuery, targetConnObj, trans))
                                {
                                    cmd.Parameters.AddWithValue("@masach", masach);
                                    cmd.Parameters.AddWithValue("@tensach", row["tensach"].ToString());
                                    cmd.Parameters.AddWithValue("@namxb", Convert.ToInt32(row["namxb"]));
                                    cmd.Parameters.AddWithValue("@manxb", manxb);
                                    cmd.Parameters.AddWithValue("@matg", matg);
                                    cmd.ExecuteNonQuery();
                                    transferredMasach.Add(masach); // Lưu lại để xóa sau
                                    result.RecordsTransferred++;
                                }
                            }
                            trans.Commit();
                            
                            // Sau khi commit thành công, xóa dữ liệu khỏi source
                            if (transferredMasach.Count > 0)
                            {
                                DeleteSachFromSource(transferredMasach, sourceConn, result, sourceSite);
                            }
                            
                            result.Success = true;
                            result.Message = $"Đã chuyển {result.RecordsTransferred} sách, bỏ qua {result.RecordsSkipped} bản ghi.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            throw ex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Lỗi khi chuyển dữ liệu: " + ex.Message;
                result.Errors.Add(ex.Message);
            }

            return result;
        }

        // Chuyển Mượn
        public static TransferResult TransferMuon(List<MuonKey> muonKeys, string sourceSite, string targetSite)
        {
            TransferResult result = new TransferResult();
            string sourceConn = GetConnectionString(sourceSite);
            string targetConn = GetConnectionString(targetSite);
            List<MuonKey> transferredMuon = new List<MuonKey>(); // Lưu danh sách đã chuyển thành công

            // Xác định giá trị phân mảnh
            string sourceThanhpho = sourceSite == "Frag1" ? "T1" : "T2";
            string sourceDoituong = sourceSite == "Frag1" ? "HS" : "SV";

            try
            {
                // Load dữ liệu từ source
                List<string> conditions = new List<string>();
                foreach (var key in muonKeys)
                {
                    conditions.Add($"(madg = '{key.Madg}' AND masach = '{key.Masach}' AND ngaymuon = '{key.Ngaymuon:yyyy-MM-dd}')");
                }
                string whereClause = string.Join(" OR ", conditions);

                string query = $@"SELECT m.madg, m.masach, m.ngaymuon, m.ngaytra 
                                FROM muon m 
                                INNER JOIN docgia dg ON m.madg = dg.madg 
                                INNER JOIN sach s ON m.masach = s.masach 
                                INNER JOIN nhaxb nxb ON s.manxb = nxb.manxb 
                                WHERE nxb.thanhpho = '{sourceThanhpho}' AND dg.doituong = '{sourceDoituong}' AND ({whereClause})";

                DataTable dt = new DataTable();
                using (SqlConnection conn = new SqlConnection(sourceConn))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.Fill(dt);
                    }
                }

                // Insert vào target
                using (SqlConnection targetConnObj = new SqlConnection(targetConn))
                {
                    targetConnObj.Open();
                    using (SqlTransaction trans = targetConnObj.BeginTransaction())
                    {
                        try
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string madg = row["madg"].ToString();
                                string masach = row["masach"].ToString();
                                DateTime ngaymuon = Convert.ToDateTime(row["ngaymuon"]);
                                object ngaytra = row["ngaytra"] == DBNull.Value ? DBNull.Value : (object)Convert.ToDateTime(row["ngaytra"]);

                                // Kiểm tra madg có tồn tại trong target không
                                if (!CheckExists("docgia", "madg", madg, targetConn))
                                {
                                    result.Errors.Add($"Mã độc giả {madg} chưa tồn tại trong {targetSite}. Vui lòng chuyển độc giả trước.");
                                    result.RecordsSkipped++;
                                    continue;
                                }

                                // Kiểm tra masach có tồn tại trong target không
                                if (!CheckExists("sach", "masach", masach, targetConn))
                                {
                                    result.Errors.Add($"Mã sách {masach} chưa tồn tại trong {targetSite}. Vui lòng chuyển sách trước.");
                                    result.RecordsSkipped++;
                                    continue;
                                }

                                // Kiểm tra mượn đã tồn tại chưa
                                string checkQuery = "SELECT COUNT(*) FROM muon WHERE madg = @madg AND masach = @masach AND ngaymuon = @ngaymuon";
                                bool exists = false;
                                using (SqlCommand checkCmd = new SqlCommand(checkQuery, targetConnObj, trans))
                                {
                                    checkCmd.Parameters.AddWithValue("@madg", madg);
                                    checkCmd.Parameters.AddWithValue("@masach", masach);
                                    checkCmd.Parameters.AddWithValue("@ngaymuon", ngaymuon);
                                    exists = Convert.ToInt32(checkCmd.ExecuteScalar()) > 0;
                                }

                                if (exists)
                                {
                                    result.RecordsSkipped++;
                                    continue;
                                }

                                // Insert mượn
                                string insertQuery = "INSERT INTO muon (madg, masach, ngaymuon, ngaytra) VALUES (@madg, @masach, @ngaymuon, @ngaytra)";
                                using (SqlCommand cmd = new SqlCommand(insertQuery, targetConnObj, trans))
                                {
                                    cmd.Parameters.AddWithValue("@madg", madg);
                                    cmd.Parameters.AddWithValue("@masach", masach);
                                    cmd.Parameters.AddWithValue("@ngaymuon", ngaymuon);
                                    cmd.Parameters.AddWithValue("@ngaytra", ngaytra);
                                    cmd.ExecuteNonQuery();
                                    transferredMuon.Add(new MuonKey { Madg = madg, Masach = masach, Ngaymuon = ngaymuon }); // Lưu lại để xóa sau
                                    result.RecordsTransferred++;
                                }
                            }
                            trans.Commit();
                            
                            // Sau khi commit thành công, xóa dữ liệu khỏi source
                            if (transferredMuon.Count > 0)
                            {
                                DeleteMuonFromSource(transferredMuon, sourceConn, result, sourceSite);
                            }
                            
                            result.Success = true;
                            result.Message = $"Đã chuyển {result.RecordsTransferred} mượn, bỏ qua {result.RecordsSkipped} bản ghi.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            throw ex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Lỗi khi chuyển dữ liệu: " + ex.Message;
                result.Errors.Add(ex.Message);
            }

            return result;
        }

        // Xóa dữ liệu khỏi source database sau khi chuyển thành công
        // Thêm điều kiện phân tán để đảm bảo chỉ xóa đúng bản ghi
        private static void DeleteFromSource(string table, string keyColumn, List<string> keyValues, string sourceConn, TransferResult result, string sourceSite = null)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(sourceConn))
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (string keyValue in keyValues)
                            {
                                // Xóa đơn giản dựa trên key - không cần điều kiện phân tán
                                // vì dữ liệu đã được load từ source với điều kiện phân tán rồi
                                string deleteQuery = $"DELETE FROM {table} WHERE {keyColumn} = @keyValue";
                                
                                using (SqlCommand cmd = new SqlCommand(deleteQuery, conn, trans))
                                {
                                    cmd.Parameters.AddWithValue("@keyValue", keyValue);
                                    int rowsAffected = cmd.ExecuteNonQuery();
                                    
                                    if (rowsAffected == 0)
                                    {
                                        // Cảnh báo nhưng không coi là lỗi nghiêm trọng
                                        // (có thể đã bị xóa trước đó do replication hoặc lý do khác)
                                        result.Errors.Add($"Cảnh báo: Không tìm thấy {table} với {keyColumn} = {keyValue} để xóa khỏi source. Có thể đã bị xóa trước đó.");
                                    }
                                    else if (rowsAffected > 1)
                                    {
                                        // Nếu xóa nhiều hơn 1 dòng (không nên xảy ra với primary key)
                                        result.Errors.Add($"Cảnh báo: Đã xóa {rowsAffected} dòng {table} với {keyColumn} = {keyValue} khỏi source (không mong đợi).");
                                    }
                                }
                            }
                            trans.Commit();
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            result.Errors.Add($"Lỗi khi xóa dữ liệu khỏi source: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Lỗi kết nối khi xóa dữ liệu khỏi source: {ex.Message}");
            }
        }

        // Xóa sách khỏi source database (chỉ xóa sách có manxb thuộc fragment nguồn)
        private static void DeleteSachFromSource(List<string> masachList, string sourceConn, TransferResult result, string sourceSite)
        {
            try
            {
                string sourceThanhpho = sourceSite == "Frag1" ? "T1" : "T2";
                using (SqlConnection conn = new SqlConnection(sourceConn))
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (string masach in masachList)
                            {
                                // Chỉ xóa sách có manxb thuộc fragment nguồn
                                string deleteQuery = @"DELETE FROM sach 
                                                       WHERE masach = @masach 
                                                       AND manxb IN (SELECT manxb FROM nhaxb WHERE thanhpho = @thanhpho)";
                                using (SqlCommand cmd = new SqlCommand(deleteQuery, conn, trans))
                                {
                                    cmd.Parameters.AddWithValue("@masach", masach);
                                    cmd.Parameters.AddWithValue("@thanhpho", sourceThanhpho);
                                    int rowsAffected = cmd.ExecuteNonQuery();
                                    if (rowsAffected == 0)
                                    {
                                        result.Errors.Add($"Không thể xóa sách với masach = {masach} khỏi source. Có thể đã bị xóa trước đó hoặc không thuộc fragment này.");
                                    }
                                }
                            }
                            trans.Commit();
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            result.Errors.Add($"Lỗi khi xóa sách khỏi source: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Lỗi kết nối khi xóa sách khỏi source: {ex.Message}");
            }
        }

        // Xóa mượn khỏi source database (cần 3 key: madg, masach, ngaymuon)
        // Chỉ xóa mượn có docgia và sách thuộc fragment nguồn
        private static void DeleteMuonFromSource(List<MuonKey> muonKeys, string sourceConn, TransferResult result, string sourceSite)
        {
            try
            {
                string sourceThanhpho = sourceSite == "Frag1" ? "T1" : "T2";
                string sourceDoituong = sourceSite == "Frag1" ? "HS" : "SV";
                
                using (SqlConnection conn = new SqlConnection(sourceConn))
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (MuonKey key in muonKeys)
                            {
                                // Chỉ xóa mượn có docgia và sách thuộc fragment nguồn
                                string deleteQuery = @"DELETE FROM muon 
                                                       WHERE madg = @madg 
                                                       AND masach = @masach 
                                                       AND ngaymuon = @ngaymuon
                                                       AND madg IN (SELECT madg FROM docgia WHERE doituong = @doituong)
                                                       AND masach IN (SELECT masach FROM sach WHERE manxb IN (SELECT manxb FROM nhaxb WHERE thanhpho = @thanhpho))";
                                using (SqlCommand cmd = new SqlCommand(deleteQuery, conn, trans))
                                {
                                    cmd.Parameters.AddWithValue("@madg", key.Madg);
                                    cmd.Parameters.AddWithValue("@masach", key.Masach);
                                    cmd.Parameters.AddWithValue("@ngaymuon", key.Ngaymuon);
                                    cmd.Parameters.AddWithValue("@doituong", sourceDoituong);
                                    cmd.Parameters.AddWithValue("@thanhpho", sourceThanhpho);
                                    int rowsAffected = cmd.ExecuteNonQuery();
                                    if (rowsAffected == 0)
                                    {
                                        result.Errors.Add($"Không thể xóa muon với madg = {key.Madg}, masach = {key.Masach}, ngaymuon = {key.Ngaymuon} khỏi source. Có thể đã bị xóa trước đó hoặc không thuộc fragment này.");
                                    }
                                }
                            }
                            trans.Commit();
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            result.Errors.Add($"Lỗi khi xóa muon khỏi source: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Lỗi kết nối khi xóa muon khỏi source: {ex.Message}");
            }
        }
    }

    // Class để lưu key của mượn
    public class MuonKey
    {
        public string Madg { get; set; }
        public string Masach { get; set; }
        public DateTime Ngaymuon { get; set; }
    }
}
