using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Net.Mail;
using System.Net;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using ClinicBookingSystem.Models;

namespace ClinicBookingSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly string connStr = ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;

        // ========================= LOGIN =========================
        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT U.UserID, U.Username, U.FullName, U.Password, U.IsActive, U.RoleID, R.RoleName
                    FROM Users U
                    INNER JOIN Roles R ON U.RoleID = R.RoleID
                    WHERE U.Username=@u";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@u", model.Username);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string dbPassword = reader["Password"].ToString();
                            bool isActive = Convert.ToBoolean(reader["IsActive"]);

                            // ⚠ Nếu tài khoản bị khóa
                            if (!isActive)
                            {
                                ModelState.AddModelError("","Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.");
                                return View(model);
                            }

                            // 🔐 Kiểm tra mật khẩu
                            if (model.Password == dbPassword)
                            {
                                // ✅ Lưu thông tin đăng nhập vào Session
                                Session["UserID"] = reader["UserID"];
                                Session["Username"] = reader["Username"];
                                Session["FullName"] = reader["FullName"];
                                Session["RoleID"] = reader["RoleID"];
                                Session["RoleName"] = reader["RoleName"];
                                if (Session["RoleName"] != null &&
                                    Session["RoleName"].ToString().Equals("Doctor", StringComparison.OrdinalIgnoreCase))
                                {
                                    using (var conn2 = new SqlConnection(connStr))
                                    {
                                        conn2.Open();
                                        string getDoctorIdSql = "SELECT DoctorID FROM Doctors WHERE UserID = @uid";
                                        using (var cmd2 = new SqlCommand(getDoctorIdSql, conn2))
                                        {
                                            cmd2.Parameters.AddWithValue("@uid", Session["UserID"]);
                                            var result = cmd2.ExecuteScalar();
                                            if (result != null)
                                            {
                                                Session["DoctorID"] = Convert.ToInt32(result);
                                            }
                                        }
                                    }
                                }
                                string role = reader["RoleName"].ToString();

                                switch (role.ToLower())
                                {
                                    case "patient":
                                        return RedirectToAction("Index", "Home");

                                    case "doctor":
                                        return RedirectToAction("Dashboard", "Doctor");

                                    case "receptionist":
                                        return RedirectToAction("Index", "Reception");

                                    case "admin":
                                        return RedirectToAction("Index", "Admin");

                                    default:
                                        return RedirectToAction("Index", "Home");
                                }
                            }
                            else
                            {
                                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
                            }
                        }
                        else
                        {
                            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
                        }
                    }
                }
            }

            return View(model);
        }

        // ========================= REGISTER =========================
        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (!IsStrongPassword(model.Password))
            {
                ModelState.AddModelError("Password", "Mật khẩu phải có ít nhất 10 ký tự, chứa 1 chữ in hoa và 1 ký tự đặc biệt.");
                return View(model);
            }

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                string checkUser = "SELECT COUNT(*) FROM Users WHERE Username=@u OR Email=@e";
                using (var checkCmd = new SqlCommand(checkUser, conn))
                {
                    checkCmd.Parameters.AddWithValue("@u", model.Username);
                    checkCmd.Parameters.AddWithValue("@e", model.Email);
                    int exists = (int)checkCmd.ExecuteScalar();
                    if (exists > 0)
                    {
                        ModelState.AddModelError("", "Tên đăng nhập hoặc email đã tồn tại.");
                        return View(model);
                    }
                }

                int patientRoleId = 0;
                using (var roleCmd = new SqlCommand("SELECT RoleID FROM Roles WHERE RoleName='Patient'", conn))
                {
                    var result = roleCmd.ExecuteScalar();
                    if (result != null)
                        patientRoleId = Convert.ToInt32(result);
                }

                string insert = @"
                    INSERT INTO Users (Username, Password, Email, Phone, FullName, RoleID, IsActive, CreatedAt)
                    VALUES (@u, @p, @e, @ph, @f, @r, 1, GETDATE())";

                using (var cmd = new SqlCommand(insert, conn))
                {
                    cmd.Parameters.AddWithValue("@u", model.Username);
                    cmd.Parameters.AddWithValue("@p", model.Password);
                    cmd.Parameters.AddWithValue("@e", model.Email);
                    cmd.Parameters.AddWithValue("@ph", (object)model.Phone ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@f", (object)model.FullName ?? model.Username);
                    cmd.Parameters.AddWithValue("@r", patientRoleId);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Đăng ký thành công! Hãy đăng nhập để tiếp tục.";
            return RedirectToAction("Login");
        }
        [HttpGet]
        public ActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Vui lòng nhập địa chỉ email.";
                return View();
            }

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT UserID, FullName FROM Users WHERE Email=@e";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@e", email);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            ViewBag.Error = "Không tìm thấy tài khoản nào với email này.";
                            return View();
                        }

                        int userId = Convert.ToInt32(reader["UserID"]);
                        string fullName = reader["FullName"].ToString();

                        // ✅ Tạo mã OTP ngẫu nhiên
                        string otp = new Random().Next(100000, 999999).ToString();

                        // Lưu OTP vào Session (có thể thay bằng DB nếu muốn bảo mật hơn)
                        Session["ResetOTP"] = otp;
                        Session["ResetUserID"] = userId;
                        Session["ResetEmail"] = email;
                        Session["ResetExpire"] = DateTime.Now.AddMinutes(5);

                        // ✅ Gửi OTP qua email
                        bool sent = SendOtpEmail(email, fullName, otp);

                        if (sent)
                        {
                            TempData["Info"] = "Mã OTP đã được gửi đến email của bạn (hiệu lực 5 phút).";
                            return RedirectToAction("VerifyOtp");
                        }
                        else
                        {
                            ViewBag.Error = "Không thể gửi email OTP. Vui lòng thử lại.";
                            return View();
                        }
                    }
                }
            }
        }

        // ========================= XÁC NHẬN OTP =========================
        [HttpGet]
        public ActionResult VerifyOtp()
        {
            if (Session["ResetEmail"] == null)
                return RedirectToAction("ForgotPassword");

            ViewBag.Email = Session["ResetEmail"];
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult VerifyOtp(string otp, string newPassword)
        {
            if (Session["ResetOTP"] == null || Session["ResetExpire"] == null)
            {
                TempData["Error"] = "Phiên OTP không hợp lệ. Vui lòng thử lại.";
                return RedirectToAction("ForgotPassword");
            }

            string sessionOtp = Session["ResetOTP"].ToString();
            DateTime expire = (DateTime)Session["ResetExpire"];

            if (DateTime.Now > expire)
            {
                TempData["Error"] = "Mã OTP đã hết hạn. Vui lòng yêu cầu lại.";
                return RedirectToAction("ForgotPassword");
            }

            if (otp != sessionOtp)
            {
                ViewBag.Error = "Mã OTP không đúng.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            {
                ViewBag.Error = "Mật khẩu mới phải có ít nhất 8 ký tự.";
                return View();
            }

            // ✅ Cập nhật mật khẩu
            int userId = Convert.ToInt32(Session["ResetUserID"]);
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "UPDATE Users SET Password=@p WHERE UserID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@p", newPassword);
                    cmd.Parameters.AddWithValue("@id", userId);
                    cmd.ExecuteNonQuery();
                }
            }

            // Xóa session
            Session.Remove("ResetOTP");
            Session.Remove("ResetEmail");
            Session.Remove("ResetUserID");
            Session.Remove("ResetExpire");

            TempData["Success"] = "Đổi mật khẩu thành công! Bạn có thể đăng nhập lại.";
            return RedirectToAction("ResetSuccess");
        }
        [HttpGet]
        public ActionResult ResetSuccess()
        {
            return View();
        }
        // ========================= GỬI EMAIL OTP =========================
        private bool SendOtpEmail(string toEmail, string name, string otp)
        {
            try
            {
                string fromEmail = "vodinhtri2004@gmail.com";
                string password = "cjpm tqbu ltfs eqxq"; // 🔹 App Password từ Google

                var smtp = new SmtpClient
                {
                    Host = "smtp.gmail.com",
                    Port = 587,
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(fromEmail, password)
                };

                string subject = "Mã OTP xác nhận đặt lại mật khẩu";
                string body = $@"
            <p>Xin chào <b>{name}</b>,</p>
            <p>Bạn vừa yêu cầu đặt lại mật khẩu tài khoản trên trang đặt lịch online của phòng khám <b>GITCHEE</b>.</p>
            <p>Mã OTP của bạn là: <b style='color:blue;font-size:18px'>{otp}</b></p>
            <p>Mã có hiệu lực trong <b>5 phút</b>.</p>
            <p>Trân trọng,<br/>Phòng khám GITCHEE</p>";

                var message = new MailMessage(fromEmail, toEmail, subject, body)
                {
                    IsBodyHtml = true
                };

                smtp.Send(message);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("❌ Lỗi gửi email OTP: " + ex.Message);
                return false;
            }
        }

        // ========================= LOG OFF =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LogOff()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login");
        }

        // ========================= HELPER =========================
        private bool IsStrongPassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 10)
                return false;

            bool hasUpper = Regex.IsMatch(password, "[A-Z]");
            bool hasSpecial = Regex.IsMatch(password, "[!@#$%^&*(),.?\"':{}|<>]");
            return hasUpper && hasSpecial;
        }
    }
}
