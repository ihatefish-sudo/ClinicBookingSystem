using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;
using System.Web.Mvc;
using ClinicBookingSystem.ViewModels.Patient;

namespace ClinicBookingSystem.Controllers
{
    public class PatientAppointmentsController : Controller
    {
        private readonly string connStr = ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;

        // ================== DANH SÁCH LỊCH HẸN ==================
        public ActionResult Index()
        {
            int? userId = Session["UserID"] as int?;
            if (userId == null)
                return RedirectToAction("Login", "Account");

            var appointments = new List<PatientAppointmentVM>();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT A.AppointmentID, S.ServiceName, D.UserID AS DoctorUserID,
                           U.FullName AS DoctorName, A.AppointmentDate, A.TimeSlot, A.Status, A.Price
                    FROM Appointments A
                    INNER JOIN Services S ON A.ServiceID = S.ServiceID
                    INNER JOIN Doctors D ON A.DoctorID = D.DoctorID
                    INNER JOIN Users U ON D.UserID = U.UserID
                    INNER JOIN Patients P ON A.PatientID = P.PatientID
                    WHERE P.UserID = @uid
                    ORDER BY A.AppointmentDate DESC";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            appointments.Add(new PatientAppointmentVM
                            {
                                AppointmentID = Convert.ToInt32(reader["AppointmentID"]),
                                ServiceName = reader["ServiceName"].ToString(),
                                DoctorName = reader["DoctorName"].ToString(),
                                AppointmentDate = Convert.ToDateTime(reader["AppointmentDate"]),
                                TimeSlot = reader["TimeSlot"].ToString(),
                                Status = reader["Status"].ToString(),
                                Price = Convert.ToDecimal(reader["Price"])
                            });
                        }
                    }
                }
            }

            return View(appointments);
        }
        // ================== DỜI LỊCH HẸN ==================
        [HttpGet]
        public ActionResult Reschedule(int id)
        {
            int? userId = Session["UserID"] as int?;
            if (userId == null)
                return RedirectToAction("Login", "Account");

            ViewBag.AppointmentID = id;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RescheduleConfirmed(int id, DateTime newDate, string newTimeSlot)
        {
            if (newDate == default || string.IsNullOrEmpty(newTimeSlot))
            {
                TempData["error"] = "Vui lòng chọn ngày và khung giờ mới.";
                ViewBag.AppointmentID = id;
                return View("Reschedule");
            }

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                // 🔹 Lấy thông tin bác sĩ từ cuộc hẹn cũ
                int doctorId = 0;
                string getDoctorSql = "SELECT DoctorID FROM Appointments WHERE AppointmentID = @id";
                using (var cmd = new SqlCommand(getDoctorSql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    var result = cmd.ExecuteScalar();
                    if (result != null)
                        doctorId = Convert.ToInt32(result);
                }

                // 🔹 Kiểm tra xem bác sĩ có bị trùng khung giờ mới không
                string checkSql = @"
            SELECT COUNT(*) FROM Schedules
            WHERE DoctorID = @doctorId 
              AND CAST(AppointmentDate AS DATE) = @newDate 
              AND TimeSlot = @slot";
                using (var cmd = new SqlCommand(checkSql, conn))
                {
                    cmd.Parameters.AddWithValue("@doctorId", doctorId);
                    cmd.Parameters.AddWithValue("@newDate", newDate.Date);
                    cmd.Parameters.AddWithValue("@slot", newTimeSlot);

                    int exists = (int)cmd.ExecuteScalar();
                    if (exists > 0)
                    {
                        TempData["error"] = "Bác sĩ đã có lịch trong khung giờ này. Vui lòng chọn giờ khác.";
                        ViewBag.AppointmentID = id;
                        return View("Reschedule");
                    }
                }

                // 🔹 Thêm dòng mới vào bảng Schedules cho khung giờ mới
                int newScheduleId;
                string insertSchedule = @"
            INSERT INTO Schedules (DoctorID, AppointmentDate, TimeSlot)
            VALUES (@doctorId, @date, @slot);
            SELECT SCOPE_IDENTITY();";
                using (var cmd = new SqlCommand(insertSchedule, conn))
                {
                    cmd.Parameters.AddWithValue("@doctorId", doctorId);
                    cmd.Parameters.AddWithValue("@date", newDate);
                    cmd.Parameters.AddWithValue("@slot", newTimeSlot);
                    newScheduleId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 🔹 Cập nhật lịch hẹn sang thời gian mới
                string updateSql = @"
            UPDATE Appointments
            SET AppointmentDate = @date,
                TimeSlot = @slot,
                ScheduleID = @scheduleId,
                Status = 'Rescheduled'
            WHERE AppointmentID = @id";
                using (var cmd = new SqlCommand(updateSql, conn))
                {
                    cmd.Parameters.AddWithValue("@date", newDate);
                    cmd.Parameters.AddWithValue("@slot", newTimeSlot);
                    cmd.Parameters.AddWithValue("@scheduleId", newScheduleId);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                // 🔹 Lấy email bệnh nhân để gửi thông báo
                string sqlInfo = @"
            SELECT u.Email, u.FullName, s.ServiceName, a.AppointmentDate, a.TimeSlot
            FROM Appointments a
            INNER JOIN Patients p ON a.PatientID = p.PatientID
            INNER JOIN Users u ON p.UserID = u.UserID
            INNER JOIN Services s ON a.ServiceID = s.ServiceID
            WHERE a.AppointmentID = @id";

                string email = null, fullName = null, serviceName = null, slot = null;
                DateTime apptDate = DateTime.Now;

                using (var cmd = new SqlCommand(sqlInfo, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            email = reader["Email"].ToString();
                            fullName = reader["FullName"].ToString();
                            serviceName = reader["ServiceName"].ToString();
                            apptDate = Convert.ToDateTime(reader["AppointmentDate"]);
                            slot = reader["TimeSlot"].ToString();
                        }
                    }
                }

                // 🔹 Gửi email thông báo dời lịch
                if (!string.IsNullOrEmpty(email))
                {
                    try
                    {
                        var mail = new MailMessage();
                        mail.From = new MailAddress("vodinhtri2004@gmail.com");
                        mail.To.Add(email);
                        mail.Subject = "Xác nhận dời lịch hẹn tại Clinic Booking System";
                        mail.Body =
                            $"<p>Xin chào <b>{fullName}</b>,</p>" +
                            $"<p>Lịch hẹn của bạn cho dịch vụ <b>{serviceName}</b> đã được dời đến:</p>" +
                            $"<p><b>Ngày:</b> {apptDate:dd/MM/yyyy}<br/><b>Giờ:</b> {slot}</p>" +
                            "<p>Nếu bạn không yêu cầu thay đổi này, vui lòng liên hệ lại phòng khám.</p>" +
                            "<p>Trân trọng,<br><b>Clinic Booking System</b></p>";
                        mail.IsBodyHtml = true;

                        var smtp = new SmtpClient("smtp.gmail.com", 587)
                        {
                            Credentials = new NetworkCredential("vodinhtri2004@gmail.com", "ahff uhlk lhqc sgdzk"),
                            EnableSsl = true
                        };

                        smtp.Send(mail);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("Lỗi gửi email: " + ex.Message);
                    }
                }
            }

            TempData["success"] = "Lịch hẹn đã được dời thành công!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            using (var conn = new SqlConnection(ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString))
            {
                conn.Open();

                // --- Lấy thông tin cuộc hẹn + email bệnh nhân ---
                string sqlInfo = @"
            SELECT a.AppointmentID, a.AppointmentDate, a.TimeSlot, u.Email, u.FullName
            FROM Appointments a
            INNER JOIN Users u ON a.PatientID = u.UserID
            WHERE a.AppointmentID = @id";
                var cmdInfo = new SqlCommand(sqlInfo, conn);
                cmdInfo.Parameters.AddWithValue("@id", id);

                string email = null;
                string fullName = null;
                DateTime apptDate = DateTime.Now;
                string timeSlot = null;

                using (var reader = cmdInfo.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        email = reader["Email"].ToString();
                        fullName = reader["FullName"].ToString();
                        apptDate = Convert.ToDateTime(reader["AppointmentDate"]);
                        timeSlot = reader["TimeSlot"].ToString();
                    }
                }

                // --- Cập nhật trạng thái lịch hẹn ---
                var cmdCancel = new SqlCommand("UPDATE Appointments SET Status = 'Cancelled' WHERE AppointmentID = @id", conn);
                cmdCancel.Parameters.AddWithValue("@id", id);
                cmdCancel.ExecuteNonQuery();

                // --- Gửi email thông báo cho bệnh nhân ---
                if (!string.IsNullOrEmpty(email))
                {
                    try
                    {
                        var mail = new MailMessage();
                        mail.From = new MailAddress("vodinhtri2004@gmail.com");
                        mail.To.Add(email);
                        mail.Subject = "Xác nhận hủy lịch hẹn tại Clinic Booking System";
                        mail.Body =
                            $"<p>Xin chào <b>{fullName}</b>,</p>" +
                            $"<p>Lịch hẹn của bạn vào <b>{apptDate:dd/MM/yyyy}</b> lúc <b>{timeSlot}</b> đã được hủy thành công.</p>" +
                            "<p>Nếu đây là nhầm lẫn, vui lòng đặt lại lịch qua hệ thống.</p>" +
                            "<p>Trân trọng,<br><b>Clinic Booking System</b></p>";
                        mail.IsBodyHtml = true;

                        var smtp = new SmtpClient("smtp.gmail.com", 587)
                        {
                            Credentials = new NetworkCredential("vodinhtri2004@gmail.com", "ahff uhlk lhqc sgdzk"),
                            EnableSsl = true
                        };

                        smtp.Send(mail);
                    }
                    catch (Exception ex)
                    {
                        // Ghi log lỗi nếu cần
                        System.Diagnostics.Debug.WriteLine("Lỗi gửi email: " + ex.Message);
                    }
                }
            }

            TempData["success"] = "Lịch hẹn đã được hủy thành công.";
            return RedirectToAction("Index");
        }
    }
}
