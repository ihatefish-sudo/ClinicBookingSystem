using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using ClinicBookingSystem.ViewModels.Patient;
using System.Net;
using System.Net.Mail;
namespace ClinicBookingSystem.Controllers
{
    public class BookingController : Controller
    {
        private readonly string connStr =
            ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;

        // ========================= GET: Booking =========================
        [HttpGet]
        public ActionResult Index()
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                // 🔹 Lấy danh sách bác sĩ
                var doctors = new List<SelectListItem>();
                using (var cmd = new SqlCommand(@"
                    SELECT D.DoctorID, U.FullName 
                    FROM Doctors D
                    INNER JOIN Users U ON D.UserID = U.UserID
                    WHERE D.WorkingStatus = 'Active'
                    ORDER BY U.FullName", conn))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            doctors.Add(new SelectListItem
                            {
                                Value = reader["DoctorID"].ToString(),
                                Text = reader["FullName"].ToString()
                            });
                        }
                    }
                }

                // 🔹 Lấy danh sách dịch vụ
                var services = new List<SelectListItem>();
                using (var cmd = new SqlCommand(@"
                    SELECT ServiceID, ServiceName 
                    FROM Services
                    ORDER BY ServiceName", conn))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            services.Add(new SelectListItem
                            {
                                Value = reader["ServiceID"].ToString(),
                                Text = reader["ServiceName"].ToString()
                            });
                        }
                    }
                }

                ViewBag.Doctors = doctors;
                ViewBag.Services = services;
            }

            return View();
        }

        // ========================= AJAX: Lấy dịch vụ theo bác sĩ =========================
        [HttpGet]
        public JsonResult GetServicesByDoctor(int doctorId)
        {
            var list = new List<object>();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT DISTINCT S.ServiceID, S.ServiceName
                    FROM Services S
                    INNER JOIN Specialties SP ON S.SpecialtyID = SP.SpecialtyID
                    INNER JOIN Doctors D ON D.SpecialtyID = SP.SpecialtyID
                    WHERE D.DoctorID = @doctorId
                    ORDER BY S.ServiceName";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@doctorId", doctorId);
                    var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        list.Add(new
                        {
                            ServiceID = reader["ServiceID"],
                            ServiceName = reader["ServiceName"].ToString()
                        });
                    }
                }
            }

            return Json(list, JsonRequestBehavior.AllowGet);
        }

        // ========================= AJAX: Lấy bác sĩ theo dịch vụ =========================
        [HttpGet]
        public JsonResult GetDoctorsByService(int serviceId)
        {
            var list = new List<object>();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT DISTINCT D.DoctorID, U.FullName AS DoctorName
                    FROM Doctors D
                    INNER JOIN Users U ON D.UserID = U.UserID
                    INNER JOIN Specialties SP ON D.SpecialtyID = SP.SpecialtyID
                    INNER JOIN Services S ON S.SpecialtyID = SP.SpecialtyID
                    WHERE S.ServiceID = @serviceId AND D.WorkingStatus = 'Active'
                    ORDER BY U.FullName";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@serviceId", serviceId);
                    var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        list.Add(new
                        {
                            DoctorID = reader["DoctorID"],
                            DoctorName = reader["DoctorName"].ToString()
                        });
                    }
                }
            }

            return Json(list, JsonRequestBehavior.AllowGet);
        }

        // ========================= AJAX: Lấy giá dịch vụ =========================
        // 🔹 Lấy giá dịch vụ
        [HttpGet]
        public JsonResult GetServicePrice(int serviceId)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT Fee FROM Services WHERE ServiceID = @id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", serviceId);
                    var result = cmd.ExecuteScalar();
                    decimal price = result != null ? Convert.ToDecimal(result) : 0;
                    return Json(new { price = price }, JsonRequestBehavior.AllowGet);
                }
            }
        }

        // 🔹 Kiểm tra khuyến mãi theo tên dịch vụ
        [HttpGet]
        public JsonResult CheckPromotionCode(string code)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(code))
                    return Json(new { valid = false, message = "Mã trống." }, JsonRequestBehavior.AllowGet);

                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();

                    string sql = @"
                SELECT TOP 1 DiscountPercent
                FROM Promotions
                WHERE UPPER(Code) = @code
                  AND IsActive = 1
                  AND GETDATE() BETWEEN StartDate AND EndDate";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        // 🔹 Trim & Upper để đảm bảo không bị lệch ký tự
                        cmd.Parameters.AddWithValue("@code", code.Trim().ToUpper());

                        var result = cmd.ExecuteScalar();

                        if (result != null)
                        {
                            return Json(new
                            {
                                valid = true,
                                discount = Convert.ToDecimal(result)
                            }, JsonRequestBehavior.AllowGet);
                        }
                        else
                        {
                            return Json(new { valid = false, message = "Không tìm thấy mã hợp lệ." }, JsonRequestBehavior.AllowGet);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { valid = false, message = "Lỗi hệ thống: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public JsonResult GetUnavailableTimeSlots(int doctorId, DateTime date)
        {
            var unavailable = new List<string>();
            using (var conn = new SqlConnection(ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString))
            {
                conn.Open();
                string sql = @"SELECT TimeSlot FROM Appointments 
                       WHERE DoctorID = @docId AND CAST(AppointmentDate AS DATE) = @date
                       AND Status IN ('Scheduled', 'Rescheduled')";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@docId", doctorId);
                    cmd.Parameters.AddWithValue("@date", date.Date);
                    using (var reader = cmd.ExecuteReader())
                        while (reader.Read())
                            unavailable.Add(reader["TimeSlot"].ToString());
                }
            }
            return Json(unavailable, JsonRequestBehavior.AllowGet);
        }

        // ========================= POST: Đặt lịch =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(BookingViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = "Vui lòng nhập đầy đủ thông tin.";
                return RedirectToAction("Index");
            }

            if (Session["UserID"] == null)
            {
                TempData["error"] = "Vui lòng đăng nhập trước khi đặt lịch.";
                return RedirectToAction("Login", "Account");
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                int doctorId = model.DoctorId;
                int serviceId = model.ServiceId;

                // 🔹 Kiểm tra trùng lịch
                string checkSql = @"
                    SELECT COUNT(*) FROM Schedules 
                    WHERE DoctorID = @doctorId 
                      AND CAST(AppointmentDate AS DATE) = @date 
                      AND TimeSlot = @slot";
                using (var checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@doctorId", doctorId);
                    checkCmd.Parameters.AddWithValue("@date", model.AppointmentDate.Date);
                    checkCmd.Parameters.AddWithValue("@slot", model.TimeSlot);
                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0)
                    {
                        TempData["error"] = "Bác sĩ đã có lịch trong khung giờ này. Vui lòng chọn giờ khác.";
                        return RedirectToAction("Index");
                    }
                }

                // 🔹 Lấy hoặc thêm bệnh nhân
                int patientId;
                string checkPatient = "SELECT PatientID FROM Patients WHERE UserID = @uid";
                using (var cmd = new SqlCommand(checkPatient, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    var result = cmd.ExecuteScalar();

                    if (result != null)
                    {
                        patientId = Convert.ToInt32(result);
                    }
                    else
                    {
                        string insertPatient = @"
                            INSERT INTO Patients (UserID, Patient_name, Patient_phone, DateOfBirth, Gender, Address, MedicalHistory)
                            OUTPUT INSERTED.PatientID
                            VALUES (@UserID, @Name, @Phone, @Dob, @Gender, @Address, @History)";
                        using (var cmd2 = new SqlCommand(insertPatient, conn))
                        {
                            cmd2.Parameters.AddWithValue("@UserID", userId);
                            cmd2.Parameters.AddWithValue("@Name", model.FullName ?? (object)DBNull.Value);
                            cmd2.Parameters.AddWithValue("@Phone", model.Phone ?? (object)DBNull.Value);
                            cmd2.Parameters.AddWithValue("@Dob", (object)model.DateOfBirth ?? DBNull.Value);
                            cmd2.Parameters.AddWithValue("@Gender", model.Gender ?? (object)DBNull.Value);
                            cmd2.Parameters.AddWithValue("@Address", model.Address ?? (object)DBNull.Value);
                            cmd2.Parameters.AddWithValue("@History", model.MedicalHistory ?? (object)DBNull.Value);

                            patientId = Convert.ToInt32(cmd2.ExecuteScalar());
                        }
                    }
                }

                // 🔹 Thêm lịch làm việc
                int scheduleId;
                string insertSchedule = @"
                    INSERT INTO Schedules (DoctorID, AppointmentDate, TimeSlot)
                    VALUES (@doctorId, @date, @slot);
                    SELECT SCOPE_IDENTITY();";
                using (var cmd = new SqlCommand(insertSchedule, conn))
                {
                    cmd.Parameters.AddWithValue("@doctorId", doctorId);
                    cmd.Parameters.AddWithValue("@date", model.AppointmentDate);
                    cmd.Parameters.AddWithValue("@slot", model.TimeSlot);
                    scheduleId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 🔹 Lưu lịch hẹn + giá
                string insertApp = @"
                    INSERT INTO Appointments 
                    (PatientID, DoctorID, ServiceID, ScheduleID, AppointmentDate, TimeSlot, Status, Notes, CreatedBy, CreatedAt, Price)
                    VALUES 
                    (@pid, @doctorId, @serviceId, @scheduleId, @date, @slot, 'Scheduled', @note, @createdBy, GETDATE(), @price)";
                using (var cmd = new SqlCommand(insertApp, conn))
                {
                    cmd.Parameters.AddWithValue("@pid", patientId);
                    cmd.Parameters.AddWithValue("@doctorId", doctorId);
                    cmd.Parameters.AddWithValue("@serviceId", serviceId);
                    cmd.Parameters.AddWithValue("@scheduleId", scheduleId);
                    cmd.Parameters.AddWithValue("@date", model.AppointmentDate);
                    cmd.Parameters.AddWithValue("@slot", model.TimeSlot);
                    cmd.Parameters.AddWithValue("@note", (object)model.Notes ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@createdBy", userId);
                    cmd.Parameters.AddWithValue("@price", model.Price > 0 ? model.Price : 0);
                    cmd.ExecuteNonQuery();
                }
            }

            try
            {
                // Lấy thông tin người dùng, bác sĩ, dịch vụ
                string patientEmail = "";
                string patientName = "";
                string doctorName = "";
                string serviceName = "";

                using (var conn2 = new SqlConnection(connStr))
                {
                    conn2.Open();

                    // Email & tên bệnh nhân
                    using (var cmd = new SqlCommand("SELECT U.Email, U.FullName FROM Users U WHERE U.UserID = @uid", conn2))
                    {
                        cmd.Parameters.AddWithValue("@uid", userId);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                patientEmail = r["Email"].ToString();
                                patientName = r["FullName"].ToString();
                            }
                        }
                    }

                    // Tên bác sĩ
                    using (var cmd = new SqlCommand("SELECT U.FullName FROM Doctors D INNER JOIN Users U ON D.UserID = U.UserID WHERE D.DoctorID = @id", conn2))
                    {
                        cmd.Parameters.AddWithValue("@id", model.DoctorId);
                        doctorName = cmd.ExecuteScalar()?.ToString();
                    }

                    // Tên dịch vụ
                    using (var cmd = new SqlCommand("SELECT ServiceName FROM Services WHERE ServiceID = @sid", conn2))
                    {
                        cmd.Parameters.AddWithValue("@sid", model.ServiceId);
                        serviceName = cmd.ExecuteScalar()?.ToString();
                    }
                }

                // Gửi email
                if (!string.IsNullOrEmpty(patientEmail))
                    SendAppointmentEmail(patientEmail, patientName, doctorName, serviceName, model.AppointmentDate, model.TimeSlot);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("⚠️ Không thể gửi email xác nhận: " + ex.Message);
            }

            TempData["success"] = "✅ Đặt lịch thành công! Thông tin chi tiết đã được gửi đến email của bạn.";
            return RedirectToAction("Index");
        }
        // ========================= GỬI EMAIL XÁC NHẬN LỊCH HẸN =========================
        private bool SendAppointmentEmail(string toEmail, string patientName, string doctorName, string serviceName, DateTime date, string timeSlot)
        {
            try
            {
                string fromEmail = "vodinhtri2004@gmail.com"; // 🔹 Gmail thật
                string password = "cjpm tqbu ltfs eqxq";     // 🔹 App Password (16 ký tự)

                var smtp = new SmtpClient
                {
                    Host = "smtp.gmail.com",
                    Port = 587,
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(fromEmail, password)
                };

                string subject = "Xác nhận lịch hẹn khám tại phòng khám GITCHEE";
                string body = $@"
            <p>Xin chào <b>{patientName}</b>,</p>
            <p>Bạn đã đặt lịch hẹn thành công tại <b>Phòng khám GITCHEE</b>.</p>
            <p><b>Thông tin chi tiết:</b></p>
            <ul>
                <li><b>Bác sĩ:</b> {doctorName}</li>
                <li><b>Dịch vụ:</b> {serviceName}</li>
                <li><b>Ngày hẹn:</b> {date:dd/MM/yyyy}</li>
                <li><b>Giờ:</b> {timeSlot}</li>
            </ul>
            <p>Vui lòng đến đúng giờ và mang theo giấy tờ cần thiết.</p>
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
                System.Diagnostics.Debug.WriteLine("❌ Lỗi gửi email xác nhận: " + ex.Message);
                return false;
            }
        }
    }
}
