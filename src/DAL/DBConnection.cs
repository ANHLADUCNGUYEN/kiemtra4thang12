using System.Configuration;
using Microsoft.Data.SqlClient;

namespace BilliardsClub.DAL;

/// <summary>
/// Quản lý chuỗi kết nối và tạo SqlConnection tới CSDL BilliardsDB.
/// </summary>
public static class DBConnection
{
    private const string DefaultConnectionString =
        @"Data Source=.\SQLEXPRESS;Initial Catalog=BilliardsDB;Integrated Security=True;TrustServerCertificate=True;";

    /// <summary>
    /// Lấy chuỗi kết nối theo thứ tự ưu tiên: biến môi trường -> App.config -> mặc định SQLEXPRESS.
    /// </summary>
    public static string ConnectionString
    {
        get
        {
            string? envConn = Environment.GetEnvironmentVariable("BILLIARDS_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(envConn))
            {
                return envConn;
            }

            string? configConn = ConfigurationManager.ConnectionStrings["BilliardsDB"]?.ConnectionString;
            if (!string.IsNullOrWhiteSpace(configConn))
            {
                return configConn;
            }

            return DefaultConnectionString;
        }
    }

    public static SqlConnection GetConnection()
    {
        return new SqlConnection(ConnectionString);
    }
}
