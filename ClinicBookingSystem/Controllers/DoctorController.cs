using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using ClinicBookingSystem.ViewModels;
using ClinicBookingSystem.ViewModels.Doctor;

namespace ClinicBookingSystem.Controllers
{
    public class DoctorController : Controller
    {
        private readonly string connStr =
            ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;
        // ====================== DOCTOR DETAILS (Public Profile) ======================
        public ActionResult Details(int id)
        {
            DoctorDetailVM model = null;

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                // ✅ Lấy thông tin cơ bản của bác sĩ
                string sqlDoctor = @"
            SELECT 
                D.DoctorID,
                U.FullName,
                S.Name AS Specialty,
                D.Qualification,
                D.ExperienceYears,
                D.SpecialtyID
            FROM Doctors D
            INNER JOIN Users U ON D.UserID = U.UserID
            INNER JOIN Specialties S ON D.SpecialtyID = S.SpecialtyID
            WHERE D.DoctorID = @id";

                int specialtyId = 0;

                using (var cmd = new SqlCommand(sqlDoctor, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            specialtyId = Convert.ToInt32(reader["SpecialtyID"]);

                            model = new DoctorDetailVM
                            {
                                DoctorID = Convert.ToInt32(reader["DoctorID"]),
                                FullName = reader["FullName"].ToString(),
                                Specialty = reader["Specialty"].ToString(),
                                Qualification = reader["Qualification"].ToString(),
                                ExperienceYears = reader["ExperienceYears"] != DBNull.Value
                                    ? Convert.ToInt32(reader["ExperienceYears"])
                                    : 0,
                                // ✅ Ảnh bác sĩ theo ID
                                ImageUrl = $"/Content/images/doctors/doctor_{id}.jpg",
                                Schedules = new List<string>()
                            };
                        }
                    }
                }

                if (model == null)
                {
                    TempData["error"] = "Không tìm thấy thông tin bác sĩ.";
                    return RedirectToAction("Index", "Home");
                }

                // ✅ Tính giá khám trung bình (AvgFee)
                string sqlFee = @"
            SELECT AVG(Fee) 
            FROM Services 
            WHERE SpecialtyID = @specialtyId";

                using (var cmdFee = new SqlCommand(sqlFee, conn))
                {
                    cmdFee.Parameters.AddWithValue("@specialtyId", specialtyId);
                    var feeResult = cmdFee.ExecuteScalar();
                    model.AvgFee = feeResult != DBNull.Value ? Convert.ToDecimal(feeResult) : 0;
                }

                // ✅ Lấy 5 lịch khám sắp tới
                string sqlSchedules = @"
            SELECT TOP 5 AppointmentDate, TimeSlot 
            FROM Appointments 
            WHERE DoctorID = @id 
              AND AppointmentDate >= CAST(GETDATE() AS DATE)
            ORDER BY AppointmentDate, TimeSlot";

                using (var cmdSchedule = new SqlCommand(sqlSchedules, conn))
                {
                    cmdSchedule.Parameters.AddWithValue("@id", id);
                    using (var reader = cmdSchedule.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var date = Convert.ToDateTime(reader["AppointmentDate"]);
                            var slot = reader["TimeSlot"].ToString();
                            model.Schedules.Add($"{date:dd/MM/yyyy} ({slot})");
                        }
                    }
                }
            }

            return View(model);
        }
        // ====================== DASHBOARD ======================
        public ActionResult Dashboard(string viewMode = "day", string status = "", string searchTerm = "", DateTime? baseDate = null)
        {
            if (Session["UserID"] == null || Session["RoleName"]?.ToString() != "Doctor")
                return RedirectToAction("Login", "Account");

            // 🔹 Lấy DoctorID từ Session
            int? doctorId = Session["DoctorID"] as int?;
            if (doctorId == null)
            {
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    string sql = "SELECT DoctorID FROM Doctors WHERE UserID = @uid";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", Session["UserID"]);
                        var result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            doctorId = Convert.ToInt32(result);
                            Session["DoctorID"] = doctorId;
                        }
                    }
                }
            }

            if (doctorId == null)
            {
                TempData["error"] = "Không tìm thấy thông tin bác sĩ!";
                return RedirectToAction("Login", "Account");
            }

            // 🔹 Xác định ngày gốc
            DateTime baseDt = baseDate ?? DateTime.Today;

            DateTime startDate = baseDt;
            DateTime endDate = baseDt;

            if (viewMode == "week")
            {
                int diff = (7 + (baseDt.DayOfWeek - DayOfWeek.Monday)) % 7;
                startDate = baseDt.AddDays(-1 * diff).Date;
                endDate = startDate.AddDays(6);
            }
            else if (viewMode == "month")
            {
                startDate = new DateTime(baseDt.Year, baseDt.Month, 1);
                endDate = startDate.AddMonths(1).AddDays(-1);
            }

            // 🔹 Lấy trạng thái làm việc của bác sĩ
            string currentStatus = "Active";
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string statusSql = "SELECT WorkingStatus FROM Doctors WHERE DoctorID = @docId";
                using (var cmd = new SqlCommand(statusSql, conn))
                {
                    cmd.Parameters.AddWithValue("@docId", doctorId);
                    var result = cmd.ExecuteScalar();
                    if (result != null)
                        currentStatus = result.ToString();
                }
            }

            ViewBag.CurrentStatus = currentStatus;
            ViewBag.ViewType = viewMode;
            ViewBag.BaseDate = baseDt;
            ViewBag.DisplayRange = viewMode == "day"
                ? baseDt.ToString("dd/MM/yyyy")
                : $"{startDate:dd/MM/yyyy} - {endDate:dd/MM/yyyy}";
            ViewBag.Status = status;
            ViewBag.SearchTerm = searchTerm;

            var appointments = new List<DoctorAppointmentVM>();
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
            SELECT A.AppointmentID, P.Patient_name AS PatientName, 
                   S.ServiceName, A.TimeSlot, A.Status, A.PatientID
            FROM Appointments A
            INNER JOIN Patients P ON A.PatientID = P.PatientID
            INNER JOIN Services S ON A.ServiceID = S.ServiceID
            WHERE A.DoctorID = @docId
              AND CAST(A.AppointmentDate AS DATE) BETWEEN @start AND @end";

                if (!string.IsNullOrEmpty(status))
                    sql += " AND A.Status = @status";
                if (!string.IsNullOrEmpty(searchTerm))
                    sql += " AND (P.Patient_name LIKE @term OR S.ServiceName LIKE @term OR A.TimeSlot LIKE @term)";

                sql += " ORDER BY A.AppointmentDate, A.TimeSlot";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@docId", doctorId);
                    cmd.Parameters.AddWithValue("@start", startDate);
                    cmd.Parameters.AddWithValue("@end", endDate);
                    if (!string.IsNullOrEmpty(status))
                        cmd.Parameters.AddWithValue("@status", status);
                    if (!string.IsNullOrEmpty(searchTerm))
                        cmd.Parameters.AddWithValue("@term", "%" + searchTerm + "%");

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            appointments.Add(new DoctorAppointmentVM
                            {
                                AppointmentID = Convert.ToInt32(reader["AppointmentID"]),
                                PatientName = reader["PatientName"].ToString(),
                                ServiceName = reader["ServiceName"].ToString(),
                                TimeSlot = reader["TimeSlot"].ToString(),
                                Status = reader["Status"].ToString(),
                                PatientID = Convert.ToInt32(reader["PatientID"])
                            });
                        }
                    }
                }
            }

            return View(appointments);
        }
     
        // ====================== CẬP NHẬT TRẠNG THÁI LÀM VIỆC ======================
        [HttpPost]
        public ActionResult UpdateStatus(string status)
        {
            int? userId = Session["UserID"] as int?;
            if (userId == null) return RedirectToAction("Login", "Account");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                var cmd = new SqlCommand("UPDATE Doctors SET WorkingStatus = @status WHERE UserID = @uid", conn);
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@uid", userId);
                cmd.ExecuteNonQuery();
            }

            TempData["success"] = "Cập nhật trạng thái làm việc thành công.";
            return RedirectToAction("Dashboard");
        }


        // ====================== XEM THÔNG TIN BỆNH NHÂN ======================
        public ActionResult PatientInfo(int pid)
        {
            var patient = new DoctorPatientInfoVM();
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT U.FullName, U.Email, U.Phone, P.DateOfBirth, P.Gender, P.Address, P.MedicalHistory
                    FROM Patients P
                    INNER JOIN Users U ON P.UserID = U.UserID
                    WHERE P.PatientID = @pid";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@pid", pid);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            patient.FullName = reader["FullName"].ToString();
                            patient.Email = reader["Email"].ToString();
                            patient.Phone = reader["Phone"].ToString();
                            patient.DateOfBirth = Convert.ToDateTime(reader["DateOfBirth"]);
                            patient.Gender = reader["Gender"].ToString();
                            patient.Address = reader["Address"].ToString();
                            patient.MedicalHistory = reader["MedicalHistory"].ToString();
                        }
                    }
                }
            }
            return View(patient);
        }


        // ====================== MARK COMPLETE ======================
        // Hiển thị trang xác nhận
        [HttpPost]

        public ActionResult MarkComplete(int id)
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "UPDATE Appointments SET Status = 'Examined' WHERE AppointmentID = @id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SuccessMessage"] = "Lịch hẹn đã được đánh dấu hoàn tất.";
            return RedirectToAction("Dashboard");
        }

    }
}