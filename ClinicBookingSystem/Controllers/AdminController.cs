using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using ClinicBookingSystem.Models;
using ClinicBookingSystem.ViewModels.Admin;

namespace ClinicBookingSystem.Controllers
{
    public class AdminController : Controller
    {
        private readonly string connStr =
            ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;

        // ==================== KIỂM TRA QUYỀN ADMIN ====================
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var role = filterContext.HttpContext.Session["RoleName"] as string;
            var user = filterContext.HttpContext.Session["Username"] as string;

            if (string.IsNullOrEmpty(role))
            {
                filterContext.Result = new RedirectResult("~/Account/Login");
                return;
            }

            if (role != "Admin")
            {
                filterContext.Result = new RedirectResult("~/Home/Index");
                return;
            }

            ViewBag.CurrentUser = user;
            base.OnActionExecuting(filterContext);
        }

        // ==================== DASHBOARD ====================
        public ActionResult Index()
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                var cmdUserCount = new SqlCommand("SELECT COUNT(*) FROM Users", conn);
                var cmdRoleCount = new SqlCommand("SELECT COUNT(*) FROM Roles", conn);

                ViewBag.UsersCount = (int)cmdUserCount.ExecuteScalar();
                ViewBag.RolesCount = (int)cmdRoleCount.ExecuteScalar();
            }

            return View();
        }

        // ==================== DANH SÁCH NGƯỜI DÙNG (CÓ TÌM KIẾM & LỌC) ====================
        public ActionResult Users(string keyword = "", string role = "All", string status = "All")
        {
            var users = new List<AdminUserVM>();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"
            SELECT U.UserID, U.Username, U.FullName, U.Email, R.RoleName, U.IsActive
            FROM Users U
            LEFT JOIN Roles R ON U.RoleID = R.RoleID
            WHERE 1=1";

                // 🔍 Điều kiện tìm kiếm
                if (!string.IsNullOrEmpty(keyword))
                {
                    sql += " AND (U.Username LIKE @kw OR U.FullName LIKE @kw)";
                }

                if (role != "All")
                {
                    sql += " AND R.RoleName = @role";
                }

                if (status == "Active")
                {
                    sql += " AND U.IsActive = 1";
                }
                else if (status == "Inactive")
                {
                    sql += " AND U.IsActive = 0";
                }

                sql += " ORDER BY U.Username";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (!string.IsNullOrEmpty(keyword))
                        cmd.Parameters.AddWithValue("@kw", "%" + keyword + "%");
                    if (role != "All")
                        cmd.Parameters.AddWithValue("@role", role);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            users.Add(new AdminUserVM
                            {
                                UserID = Convert.ToInt32(reader["UserID"]),
                                Username = reader["Username"].ToString(),
                                FullName = reader["FullName"].ToString(),
                                Email = reader["Email"].ToString(),
                                RoleName = reader["RoleName"].ToString(),
                                IsActive = Convert.ToBoolean(reader["IsActive"])
                            });
                        }
                    }
                }
            }

            // Lưu giá trị filter để hiển thị lại trên view
            ViewBag.Keyword = keyword;
            ViewBag.Role = role;
            ViewBag.Status = status;

            return View(users);
        }

        // ==================== THÊM NGƯỜI DÙNG ====================
        [HttpGet]
        public ActionResult CreateUser()
        {
            ViewBag.Roles = GetRolesList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateUser(AdminCreateUserVM model, string ConfirmPassword)
        {
            if (model.Password != ConfirmPassword)
            {
                ViewBag.PasswordError = "Mật khẩu xác nhận không khớp!";
                ViewBag.Roles = GetRolesList();
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Roles = GetRolesList();
                return View(model);
            }

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Username=@u", conn);
                checkCmd.Parameters.AddWithValue("@u", model.Username);
                int exists = (int)checkCmd.ExecuteScalar();
                if (exists > 0)
                {
                    ModelState.AddModelError("", "Tên đăng nhập đã tồn tại.");
                    ViewBag.Roles = GetRolesList();
                    return View(model);
                }

                var roleCmd = new SqlCommand("SELECT RoleID FROM Roles WHERE RoleName=@r", conn);
                roleCmd.Parameters.AddWithValue("@r", model.RoleName);
                var roleResult = roleCmd.ExecuteScalar();
                int roleId = roleResult != null ? Convert.ToInt32(roleResult) : 4; // mặc định là Patient

                var insertCmd = new SqlCommand(@"
                    INSERT INTO Users (Username, Password, Email, FullName, Phone, RoleID, IsActive, CreatedAt)
                    VALUES (@u, @p, @e, @f, @ph, @r, 1, GETDATE())", conn);
                insertCmd.Parameters.AddWithValue("@u", model.Username);
                insertCmd.Parameters.AddWithValue("@p", model.Password);
                insertCmd.Parameters.AddWithValue("@e", model.Email ?? (object)DBNull.Value);
                insertCmd.Parameters.AddWithValue("@f", model.FullName ?? model.Username);
                insertCmd.Parameters.AddWithValue("@ph", model.Phone ?? (object)DBNull.Value);
                insertCmd.Parameters.AddWithValue("@r", roleId);
                insertCmd.ExecuteNonQuery();
            }

            TempData["ok"] = "Thêm người dùng thành công!";
            return RedirectToAction("Users");
        }

        // ==================== XÓA NGƯỜI DÙNG ====================
        [HttpGet]
        public ActionResult DeleteUser(int id)
        {
            var user = GetUserById(id);
            if (user == null) return HttpNotFound();
            return View(user);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteUserConfirmed(int userID)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                var cmd = new SqlCommand(
                    "DELETE FROM Users WHERE UserID=@UserID", conn);
                cmd.Parameters.AddWithValue("@UserID", userID);
                cmd.ExecuteNonQuery();
            }

            TempData["ok"] = "Đã xóa người dùng thành công.";
            return RedirectToAction("Users");
        }

        // ==================== KHÓA & MỞ KHÓA ====================
        public ActionResult LockUser(int id)
        {
            var user = GetUserById(id);
            if (user == null)
            {
                TempData["error"] = "Không tìm thấy người dùng.";
                return RedirectToAction("Users");
            }

            return View(new AdminLockUserVM
            {
                UserID = user.UserID,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LockUserConfirmed(int userID)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                var cmd = new SqlCommand("UPDATE Users SET IsActive=0 WHERE UserID=@UserID", conn);
                cmd.Parameters.AddWithValue("@UserID", userID);
                cmd.ExecuteNonQuery();
            }

            TempData["success"] = "Đã khóa tài khoản.";
            return RedirectToAction("Users");
        }

        public ActionResult UnlockUser(int id)
        {
            var user = GetUserById(id);
            if (user == null)
            {
                TempData["error"] = "Không tìm thấy người dùng.";
                return RedirectToAction("Users");
            }

            return View(new AdminUnlockUserVM
            {
                UserID = user.UserID,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UnlockUserConfirmed(int userID)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                var cmd = new SqlCommand("UPDATE Users SET IsActive=1 WHERE UserID=@UserID", conn);
                cmd.Parameters.AddWithValue("@UserID", userID);
                cmd.ExecuteNonQuery();
            }

            TempData["success"] = "Đã mở khóa tài khoản.";
            return RedirectToAction("Users");
        }

        // ==================== GÁN VAI TRÒ ====================
        [HttpGet]
        public ActionResult AssignRole(int id)
        {
            AdminAssignRoleVM model = null;

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"SELECT U.UserID, U.Username, U.Email, R.RoleName
                               FROM Users U
                               LEFT JOIN Roles R ON U.RoleID = R.RoleID
                               WHERE U.UserID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new AdminAssignRoleVM
                            {
                                UserID = Convert.ToInt32(reader["UserID"]),
                                Username = reader["Username"].ToString(),
                                Email = reader["Email"].ToString(),
                                Roles = new List<RolePick>()
                            };
                        }
                    }
                }

                // lấy danh sách role
                string sqlRoles = "SELECT RoleName FROM Roles ORDER BY RoleName";
                using (var cmd = new SqlCommand(sqlRoles, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string roleName = reader["RoleName"].ToString();
                        model.Roles.Add(new RolePick
                        {
                            Name = roleName,
                            Selected = false
                        });
                    }
                }
            }

            if (model == null) return HttpNotFound();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignRole(AdminAssignRoleVM model)
        {
            if (model == null || model.UserID <= 0)
            {
                TempData["error"] = "Không tìm thấy người dùng.";
                return RedirectToAction("Users");
            }

            string selectedRole = model.Roles?.FirstOrDefault(r => r.Selected)?.Name;
            if (string.IsNullOrEmpty(selectedRole))
            {
                TempData["error"] = "Vui lòng chọn vai trò.";
                return RedirectToAction("AssignRole", new { id = model.UserID });
            }

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                var cmd = new SqlCommand(
                    @"UPDATE Users 
                      SET RoleID = (SELECT TOP 1 RoleID FROM Roles WHERE RoleName = @RoleName)
                      WHERE UserID = @UserID", conn);
                cmd.Parameters.AddWithValue("@RoleName", selectedRole);
                cmd.Parameters.AddWithValue("@UserID", model.UserID);
                cmd.ExecuteNonQuery();
            }

            TempData["ok"] = "Cập nhật vai trò thành công.";
            return RedirectToAction("Users");
        }

        // ==================== RESET PASSWORD ====================
        public ActionResult ResetPassword(int id)
        {
            var user = GetUserById(id);
            if (user == null) return HttpNotFound();

            return View(new ResetPasswordVM
            {
                UserID = user.UserID,
                Email = user.Email
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(ResetPasswordVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                var query = "UPDATE Users SET Password = @Password WHERE UserID = @UserID";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Password", model.NewPassword);
                    cmd.Parameters.AddWithValue("@UserID", model.UserID);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["ok"] = $"Đổi mật khẩu thành công cho {model.Email}";
            return RedirectToAction("Users");
        }

        // ==================== HÀM PHỤ ====================
        private List<string> GetRolesList()
        {
            var roles = new List<string>();
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT RoleName FROM Roles ORDER BY RoleName", conn);
                var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    roles.Add(reader["RoleName"].ToString());
                }
            }
            return roles;
        }

        private AdminUserVM GetUserById(int userId)
        {
            AdminUserVM user = null;
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"SELECT U.UserID, U.Username, U.FullName, U.Email, U.Phone,
                                      R.RoleName, U.IsActive
                               FROM Users U
                               LEFT JOIN Roles R ON U.RoleID = R.RoleID
                               WHERE U.UserID = @UserID";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            user = new AdminUserVM
                            {
                                UserID = Convert.ToInt32(reader["UserID"]),
                                Username = reader["Username"].ToString(),
                                FullName = reader["FullName"].ToString(),
                                Email = reader["Email"].ToString(),
                                Phone = reader["Phone"] == DBNull.Value ? null : reader["Phone"].ToString(),
                                RoleName = reader["RoleName"].ToString(),
                                IsActive = Convert.ToBoolean(reader["IsActive"])
                            };
                        }
                    }
                }
            }
            return user;
        }
        // ==================== QUẢN LÝ KHUYẾN MÃI ====================
        public ActionResult Promotions(string keyword, string dateFilter, string sort)
        {
            var list = new List<AdminPromotionVM>();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT * FROM Promotions";

                // Xây dựng điều kiện lọc
                var whereClauses = new List<string>();

                if (!string.IsNullOrEmpty(keyword))
                {
                    whereClauses.Add("(Code LIKE @kw OR Description LIKE @kw)");
                }

                if (whereClauses.Any())
                {
                    sql += " WHERE " + string.Join(" AND ", whereClauses);
                }

                // Thêm sắp xếp mặc định
                sql += " ORDER BY StartDate DESC";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (!string.IsNullOrEmpty(keyword))
                        cmd.Parameters.AddWithValue("@kw", "%" + keyword + "%");

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new AdminPromotionVM
                            {
                                PromotionID = Convert.ToInt32(reader["PromotionID"]),
                                Code = reader["Code"].ToString(),
                                Description = reader["Description"].ToString(),
                                DiscountPercent = Convert.ToDecimal(reader["DiscountPercent"]),
                                StartDate = Convert.ToDateTime(reader["StartDate"]),
                                EndDate = Convert.ToDateTime(reader["EndDate"]),
                                IsActive = Convert.ToBoolean(reader["IsActive"])
                            });
                        }
                    }
                }
            }

            // Bộ lọc thời gian (xử lý sau khi lấy dữ liệu)
            if (!string.IsNullOrEmpty(dateFilter))
            {
                DateTime today = DateTime.Today;
                if (dateFilter == "active")
                    list = list.Where(p => p.StartDate <= today && p.EndDate >= today).ToList();
                else if (dateFilter == "expired")
                    list = list.Where(p => p.EndDate < today).ToList();
                else if (dateFilter == "upcoming")
                    list = list.Where(p => p.StartDate > today).ToList();
            }

            // Sắp xếp theo phần trăm
            if (sort == "asc")
                list = list.OrderBy(p => p.DiscountPercent).ToList();
            else if (sort == "desc")
                list = list.OrderByDescending(p => p.DiscountPercent).ToList();

            return View(list);
        }

        // ========== TẠO MỚI ==========
        [HttpGet]
        public ActionResult CreatePromotion() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreatePromotion(AdminPromotionVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
            INSERT INTO Promotions (Code, Description, DiscountPercent, StartDate, EndDate, IsActive)
            VALUES (@Code, @Description, @Discount, @Start, @End, @Active)";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Code", model.Code);
                    cmd.Parameters.AddWithValue("@Description", (object)model.Description ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Discount", model.DiscountPercent);
                    cmd.Parameters.AddWithValue("@Start", model.StartDate);
                    cmd.Parameters.AddWithValue("@End", model.EndDate);
                    cmd.Parameters.AddWithValue("@Active", model.IsActive);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["ok"] = "Thêm khuyến mãi thành công!";
            return RedirectToAction("Promotions");
        }

        // ========== CHỈNH SỬA ==========
        // ==================== EDIT PROMOTION ====================
        [HttpGet]
        public ActionResult EditPromotion(int id)
        {
            PromotionVM model = null;
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT * FROM Promotions WHERE PromotionID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new PromotionVM
                            {
                                PromotionID = (int)reader["PromotionID"],
                                Code = reader["Code"].ToString(),
                                Description = reader["Description"].ToString(),
                                DiscountPercent = Convert.ToDecimal(reader["DiscountPercent"]),
                                StartDate = Convert.ToDateTime(reader["StartDate"]),
                                EndDate = Convert.ToDateTime(reader["EndDate"]),
                                IsActive = Convert.ToBoolean(reader["IsActive"])
                            };
                        }
                    }
                }
            }
            if (model == null) return HttpNotFound();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditPromotion(PromotionVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"UPDATE Promotions SET 
                        Code=@c, Description=@d, DiscountPercent=@dp, 
                        StartDate=@s, EndDate=@e, IsActive=@a
                       WHERE PromotionID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@c", model.Code);
                    cmd.Parameters.AddWithValue("@d", (object)model.Description ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@dp", model.DiscountPercent);
                    cmd.Parameters.AddWithValue("@s", model.StartDate);
                    cmd.Parameters.AddWithValue("@e", model.EndDate);
                    cmd.Parameters.AddWithValue("@a", model.IsActive);
                    cmd.Parameters.AddWithValue("@id", model.PromotionID);
                    cmd.ExecuteNonQuery();
                }
            }
            TempData["ok"] = "Cập nhật khuyến mãi thành công!";
            return RedirectToAction("Promotions");
        }

        // ==================== DELETE PROMOTION ====================
        [HttpGet]
        public ActionResult DeletePromotion(int id)
        {
            var promo = GetPromotionById(id);
            if (promo == null) return HttpNotFound();
            return View(promo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeletePromotionConfirmed(int PromotionID)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "DELETE FROM Promotions WHERE PromotionID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", PromotionID);
                    cmd.ExecuteNonQuery();
                }
            }
            TempData["ok"] = "Đã xóa khuyến mãi thành công!";
            return RedirectToAction("Promotions");
        }

        private PromotionVM GetPromotionById(int id)
        {
            PromotionVM promo = null;
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT * FROM Promotions WHERE PromotionID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            promo = new PromotionVM
                            {
                                PromotionID = (int)reader["PromotionID"],
                                Code = reader["Code"].ToString(),
                                Description = reader["Description"].ToString(),
                                DiscountPercent = Convert.ToDecimal(reader["DiscountPercent"]),
                                StartDate = Convert.ToDateTime(reader["StartDate"]),
                                EndDate = Convert.ToDateTime(reader["EndDate"]),
                                IsActive = Convert.ToBoolean(reader["IsActive"])
                            };
                        }
                    }
                }
            }
            return promo;
        }

        // ==================== BÁO CÁO / THỐNG KÊ ====================
        public ActionResult Reports()
        {
            var report = new AdminReportVM();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                // Tổng số lịch hẹn
                var totalCmd = new SqlCommand("SELECT COUNT(*) FROM Appointments", conn);
                report.TotalAppointments = (int)totalCmd.ExecuteScalar();

                // Lịch hoàn thành
                var completedCmd = new SqlCommand("SELECT COUNT(*) FROM Appointments WHERE Status = 'Completed'", conn);
                report.CompletedAppointments = (int)completedCmd.ExecuteScalar();

                // Lịch bị hủy
                var canceledCmd = new SqlCommand("SELECT COUNT(*) FROM Appointments WHERE Status = 'Canceled'", conn);
                report.CanceledAppointments = (int)canceledCmd.ExecuteScalar();

                // --- Thống kê theo ngày ---
                var today = DateTime.Today;
                var weekStart = today.AddDays(-(int)today.DayOfWeek + 1); // Thứ 2
                var monthStart = new DateTime(today.Year, today.Month, 1);

                // Lịch theo ngày
                var todayCmd = new SqlCommand("SELECT COUNT(*) FROM Appointments WHERE CAST(AppointmentDate AS DATE) = @d", conn);
                todayCmd.Parameters.AddWithValue("@d", today);
                report.AppointmentsToday = (int)todayCmd.ExecuteScalar();

                // Lịch theo tuần
                var weekCmd = new SqlCommand("SELECT COUNT(*) FROM Appointments WHERE AppointmentDate >= @s AND AppointmentDate < DATEADD(DAY,7,@s)", conn);
                weekCmd.Parameters.AddWithValue("@s", weekStart);
                report.AppointmentsThisWeek = (int)weekCmd.ExecuteScalar();

                // Lịch theo tháng
                var monthCmd = new SqlCommand("SELECT COUNT(*) FROM Appointments WHERE AppointmentDate >= @s AND AppointmentDate < DATEADD(MONTH,1,@s)", conn);
                monthCmd.Parameters.AddWithValue("@s", monthStart);
                report.AppointmentsThisMonth = (int)monthCmd.ExecuteScalar();

                // --- Doanh thu ---
                var revToday = new SqlCommand("SELECT ISNULL(SUM(Price),0) FROM Appointments WHERE CAST(AppointmentDate AS DATE)=@d AND Status='Completed'", conn);
                revToday.Parameters.AddWithValue("@d", today);
                report.RevenueToday = Convert.ToDecimal(revToday.ExecuteScalar());

                var revWeek = new SqlCommand("SELECT ISNULL(SUM(Price),0) FROM Appointments WHERE AppointmentDate >= @s AND AppointmentDate < DATEADD(DAY,7,@s) AND Status='Completed'", conn);
                revWeek.Parameters.AddWithValue("@s", weekStart);
                report.RevenueThisWeek = Convert.ToDecimal(revWeek.ExecuteScalar());

                var revMonth = new SqlCommand("SELECT ISNULL(SUM(Price),0) FROM Appointments WHERE AppointmentDate >= @s AND AppointmentDate < DATEADD(MONTH,1,@s) AND Status='Completed'", conn);
                revMonth.Parameters.AddWithValue("@s", monthStart);
                report.RevenueThisMonth = Convert.ToDecimal(revMonth.ExecuteScalar());

                // --- Dữ liệu biểu đồ 7 ngày gần nhất ---
                var chartSql = @"
            SELECT 
                CONVERT(varchar(10), CAST(AppointmentDate AS DATE), 120) AS [Date],
                COUNT(*) AS Total,
                ISNULL(SUM(Price),0) AS Revenue
            FROM Appointments
            WHERE AppointmentDate >= DATEADD(DAY, -6, CAST(GETDATE() AS DATE))
            GROUP BY CONVERT(varchar(10), CAST(AppointmentDate AS DATE), 120)
            ORDER BY [Date]";
                using (var cmdChart = new SqlCommand(chartSql, conn))
                using (var reader = cmdChart.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        report.ChartData.Add(new ReportChartItem
                        {
                            Label = reader["Date"].ToString(),
                            AppointmentCount = Convert.ToInt32(reader["Total"]),
                            Revenue = Convert.ToDecimal(reader["Revenue"])
                        });
                    }
                }
            }

            return View(report);
        }
    }
 }
