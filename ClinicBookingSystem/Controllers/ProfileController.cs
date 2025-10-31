using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using ClinicBookingSystem.ViewModels.Account;

namespace ClinicBookingSystem.Controllers
{
    public class ProfileController : Controller
    {
        private readonly string connStr =
            ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;

        // ==================== HIỂN THỊ TRANG HỒ SƠ ====================
        [HttpGet]
        public ActionResult Index()
        {
            int? userId = Session["UserID"] as int?;
            if (userId == null)
                return RedirectToAction("Login", "Account");

            var model = new ProfileViewModel();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"SELECT U.Username, U.FullName, U.Email, U.Phone, R.RoleName
                               FROM Users U
                               INNER JOIN Roles R ON U.RoleID = R.RoleID
                               WHERE U.UserID = @uid";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model.Username = reader["Username"].ToString();
                            model.FullName = reader["FullName"].ToString();
                            model.Email = reader["Email"].ToString();
                            model.Phone = reader["Phone"] == DBNull.Value ? "" : reader["Phone"].ToString();
                            model.RoleName = reader["RoleName"].ToString();
                        }
                    }
                }
            }

            return View(model);
        }

        // ==================== CẬP NHẬT HỒ SƠ ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(ProfileViewModel model)
        {
            int? userId = Session["UserID"] as int?;
            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return View(model);

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"UPDATE Users 
                               SET FullName=@f, Email=@e, Phone=@p
                               WHERE UserID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@f", model.FullName ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@e", model.Email ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p", model.Phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@id", userId);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["success"] = "Cập nhật hồ sơ thành công!";
            return RedirectToAction("Index");
        }

        // ==================== HIỂN THỊ TRANG ĐỔI MẬT KHẨU ====================
        [HttpGet]
        public ActionResult ChangePassword()
        {
            int? userId = Session["UserID"] as int?;
            if (userId == null)
                return RedirectToAction("Login", "Account");

            return View(new ChangePasswordViewModel());
        }

        // ==================== XỬ LÝ ĐỔI MẬT KHẨU ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            int? userId = Session["UserID"] as int?;
            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return View(model);

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                // ✅ Kiểm tra mật khẩu cũ
                string checkSql = "SELECT Password FROM Users WHERE UserID=@id";
                string oldPass = null;
                using (var checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@id", userId);
                    oldPass = checkCmd.ExecuteScalar()?.ToString();
                }

                if (oldPass == null || oldPass != model.CurrentPassword)
                {
                    TempData["error"] = "Mật khẩu hiện tại không đúng!";
                    return View(model);
                }

                // ✅ Cập nhật mật khẩu mới
                string updateSql = "UPDATE Users SET Password=@p WHERE UserID=@id";
                using (var updateCmd = new SqlCommand(updateSql, conn))
                {
                    updateCmd.Parameters.AddWithValue("@p", model.NewPassword);
                    updateCmd.Parameters.AddWithValue("@id", userId);
                    updateCmd.ExecuteNonQuery();
                }
            }

            TempData["success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Index");
        }
    }
}
