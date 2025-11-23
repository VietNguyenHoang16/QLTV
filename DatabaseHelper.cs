using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace QLTV
{
    public class DatabaseHelper
    {
        // Site hiện tại: "QLTV", "Frag1", "Frag2"
        public static string CurrentSite { get; set; } = "QLTV";

        private static string GetConnectionString(string site)
        {
            string connectionName;
            switch (site)
            {
                case "Frag1":
                    connectionName = "QLTVConnection_Frag1";
                    break;
                case "Frag2":
                    connectionName = "QLTVConnection_Frag2";
                    break;
                case "QLTV":
                default:
                    connectionName = "QLTVConnection";
                    break;
            }

            if (ConfigurationManager.ConnectionStrings[connectionName] == null)
            {
                throw new Exception($"Connection string '{connectionName}' không tồn tại trong App.config");
            }

            return ConfigurationManager.ConnectionStrings[connectionName].ConnectionString;
        }

        public static SqlConnection GetConnection(string site = null)
        {
            if (string.IsNullOrEmpty(site))
            {
                site = CurrentSite;
            }
            return new SqlConnection(GetConnectionString(site));
        }

        // Thực thi query và trả về DataTable
        public static DataTable ExecuteQuery(string query, string site = null, params SqlParameter[] parameters)
        {
            DataTable dt = new DataTable();
            try
            {
                if (string.IsNullOrEmpty(site))
                {
                    site = CurrentSite;
                }
                using (SqlConnection conn = GetConnection(site))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        if (parameters != null)
                        {
                            cmd.Parameters.AddRange(parameters);
                        }
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Lỗi khi thực thi query: " + ex.Message, ex);
            }
            return dt;
        }

        // Thực thi query INSERT, UPDATE, DELETE
        public static int ExecuteNonQuery(string query, string site = null, params SqlParameter[] parameters)
        {
            if (string.IsNullOrEmpty(site))
            {
                site = CurrentSite;
            }
            using (SqlConnection conn = GetConnection(site))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                    {
                        cmd.Parameters.AddRange(parameters);
                    }
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        // Thực thi query và trả về giá trị đơn
        public static object ExecuteScalar(string query, string site = null, params SqlParameter[] parameters)
        {
            if (string.IsNullOrEmpty(site))
            {
                site = CurrentSite;
            }
            using (SqlConnection conn = GetConnection(site))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                    {
                        cmd.Parameters.AddRange(parameters);
                    }
                    return cmd.ExecuteScalar();
                }
            }
        }
    }
}

