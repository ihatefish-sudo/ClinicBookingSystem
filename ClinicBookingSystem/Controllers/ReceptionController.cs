using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using ClinicBookingSystem.Models;
using ClinicBookingSystem.ViewModels.Reception;

namespace ClinicBookingSystem.Controllers
{
    public class ReceptionController : Controller
    {
        private readonly string connStr = ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;

        // ========================= INDEX =========================
        // Hiển thị danh sách lịch hẹn
        public ActionResult Index(int? doctorId, DateTime? date, string status = "")
        {
            if (Session["UserID"] == null || Session["RoleName"]?.ToString() != "Receptionist")
                return RedirectToAction("Login", "Account");

            var filter = new AppointmentFilterVM
            {
                DoctorId = doctorId,
                Date = date ?? DateTime.Today,
                Status = status
            };

            // Lấy danh sách bác sĩ cho dropdown
            var doctors = new List<SelectListItem>();
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT DoctorID, u.FullName FROM Doctors d INNER JOIN Users u ON d.UserID = u.UserID";
                using (var cmd = new SqlCommand(sql, conn))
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
            filter.Doctors = doctors;

            var appointments = new List<AppointmentRowVM>();
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT A.AppointmentID, U.FullName AS DoctorName, 
                           P.Patient_name AS PatientName, A.AppointmentDate, 
                           A.TimeSlot, A.Price, A.Status, A.Notes
                    FROM Appointments A
                    INNER JOIN Doctors D ON A.DoctorID = D.DoctorID
                    INNER JOIN Users U ON D.UserID = U.UserID
                    INNER JOIN Patients P ON A.PatientID = P.PatientID
                    WHERE 1=1";

                if (doctorId.HasValue)
                    sql += " AND A.DoctorID = @docId";
                if (date.HasValue)
                    sql += " AND CAST(A.AppointmentDate AS DATE) = @date";
                if (!string.IsNullOrEmpty(status))
                    sql += " AND A.Status = @status";

                sql += " ORDER BY A.AppointmentDate DESC, A.TimeSlot";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (doctorId.HasValue) cmd.Parameters.AddWithValue("@docId", doctorId);
                    if (date.HasValue) cmd.Parameters.AddWithValue("@date", date.Value.Date);
                    if (!string.IsNullOrEmpty(status)) cmd.Parameters.AddWithValue("@status", status);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            appointments.Add(new AppointmentRowVM
                            {
                                Id = Convert.ToInt32(reader["AppointmentID"]),
                                DoctorName = reader["DoctorName"].ToString(),
                                PatientName = reader["PatientName"].ToString(),
                                AppointmentDate = Convert.ToDateTime(reader["AppointmentDate"]),
                                TimeSlot = reader["TimeSlot"].ToString(),
                                Price = Convert.ToDecimal(reader["Price"]),
                                Status = reader["Status"].ToString(),
                                Note = reader["Notes"].ToString()
                            });
                        }
                    }
                }
            }

            ViewBag.Filter = filter;
            return View(appointments);
        }

        // ========================= CREATE =========================
        [HttpGet]
        public ActionResult Create()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            ViewBag.Doctors = GetDoctorList();
            ViewBag.Patients = GetPatientList();
            ViewBag.Services = GetServiceList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(AppointmentFormVM model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Doctors = GetDoctorList();
                ViewBag.Patients = GetPatientList();
                ViewBag.Services = GetServiceList();
                return View(model);
            }

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    INSERT INTO Appointments (PatientID, DoctorID, ServiceID, AppointmentDate, TimeSlot, Price, Status, Notes, CreatedBy)
                    VALUES (@pat, @doc, @srv, @date, @slot, @price, 'Scheduled', @note, @uid)";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@pat", model.PatientID);
                    cmd.Parameters.AddWithValue("@doc", model.DoctorID);
                    cmd.Parameters.AddWithValue("@srv", model.ServiceID);
                    cmd.Parameters.AddWithValue("@date", model.AppointmentDate);
                    cmd.Parameters.AddWithValue("@slot", model.TimeSlot);
                    cmd.Parameters.AddWithValue("@price", model.Price);
                    cmd.Parameters.AddWithValue("@note", model.Note ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@uid", Session["UserID"]);

                    cmd.ExecuteNonQuery();
                }
            }

            TempData["ok"] = "Tạo lịch hẹn mới thành công!";
            return RedirectToAction("Index");
        }

        // ========================= EDIT =========================
        [HttpGet]
        public ActionResult Edit(int id)
        {
            AppointmentFormVM model = null;
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT AppointmentID, PatientID, DoctorID, ServiceID, AppointmentDate, TimeSlot, Price, Status, Notes
                    FROM Appointments WHERE AppointmentID = @id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new AppointmentFormVM
                            {
                                AppointmentID = id,
                                PatientID = Convert.ToInt32(reader["PatientID"]),
                                DoctorID = Convert.ToInt32(reader["DoctorID"]),
                                ServiceID = Convert.ToInt32(reader["ServiceID"]),
                                AppointmentDate = Convert.ToDateTime(reader["AppointmentDate"]),
                                TimeSlot = reader["TimeSlot"].ToString(),
                                Price = Convert.ToDecimal(reader["Price"]),
                                Status = reader["Status"].ToString(),
                                Note = reader["Notes"].ToString()
                            };
                        }
                    }
                }
            }

            if (model == null)
            {
                TempData["err"] = "Không tìm thấy lịch hẹn.";
                return RedirectToAction("Index");
            }

            ViewBag.Doctors = GetDoctorList();
            ViewBag.Patients = GetPatientList();
            ViewBag.Services = GetServiceList();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(AppointmentFormVM model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Doctors = GetDoctorList();
                ViewBag.Patients = GetPatientList();
                ViewBag.Services = GetServiceList();
                return View(model);
            }

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    UPDATE Appointments
                    SET PatientID=@pat, DoctorID=@doc, ServiceID=@srv,
                        AppointmentDate=@date, TimeSlot=@slot, Price=@price,
                        Status=@status, Notes=@note
                    WHERE AppointmentID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@pat", model.PatientID);
                    cmd.Parameters.AddWithValue("@doc", model.DoctorID);
                    cmd.Parameters.AddWithValue("@srv", model.ServiceID);
                    cmd.Parameters.AddWithValue("@date", model.AppointmentDate);
                    cmd.Parameters.AddWithValue("@slot", model.TimeSlot);
                    cmd.Parameters.AddWithValue("@price", model.Price);
                    cmd.Parameters.AddWithValue("@status", model.Status);
                    cmd.Parameters.AddWithValue("@note", model.Note ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@id", model.AppointmentID);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["ok"] = "Cập nhật lịch hẹn thành công!";
            return RedirectToAction("Index");
        }

        // ========================= CANCEL =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "UPDATE Appointments SET Status='Cancelled' WHERE AppointmentID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["ok"] = "Lịch hẹn đã được hủy.";
            return RedirectToAction("Index");
        }

        // ========================= DELETE =========================
        [HttpGet]
        public ActionResult Delete(int id)
        {
            AppointmentRowVM model = null;
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT A.AppointmentID, U.FullName AS DoctorName, P.Patient_name AS PatientName,
                           A.AppointmentDate, A.TimeSlot, A.Status, A.Notes
                    FROM Appointments A
                    INNER JOIN Doctors D ON A.DoctorID = D.DoctorID
                    INNER JOIN Users U ON D.UserID = U.UserID
                    INNER JOIN Patients P ON A.PatientID = P.PatientID
                    WHERE A.AppointmentID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new AppointmentRowVM
                            {
                                Id = id,
                                DoctorName = reader["DoctorName"].ToString(),
                                PatientName = reader["PatientName"].ToString(),
                                AppointmentDate = Convert.ToDateTime(reader["AppointmentDate"]),
                                TimeSlot = reader["TimeSlot"].ToString(),
                                Status = reader["Status"].ToString(),
                                Note = reader["Notes"].ToString()
                            };
                        }
                    }
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "DELETE FROM Appointments WHERE AppointmentID=@id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["ok"] = "Đã xóa lịch hẹn.";
            return RedirectToAction("Index");
        }

        // ========================= PATIENTS =========================
        public ActionResult Patients()
        {
            var patients = new List<PatientVM>();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"
            SELECT 
                p.PatientID,
                u.FullName,
                p.Gender,
                p.DateOfBirth,
                u.Phone,
                p.Address,
                ISNULL(p.MedicalHistory, '') AS MedicalHistory
            FROM Patients p
            INNER JOIN Users u ON p.UserID = u.UserID
            ORDER BY u.FullName";

                using (var cmd = new SqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        patients.Add(new PatientVM
                        {
                            PatientID = Convert.ToInt32(reader["PatientID"]),
                            FullName = reader["FullName"].ToString(),
                            Gender = reader["Gender"]?.ToString(),
                            DateOfBirth = reader["DateOfBirth"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DateOfBirth"]),
                            Phone = reader["Phone"]?.ToString(),
                            Address = reader["Address"]?.ToString(),
                            MedicalHistory = reader["MedicalHistory"]?.ToString()
                        });
                    }
                }
            }

            return View(patients);
        }

        // ========================= HELPER METHODS =========================
        private List<SelectListItem> GetDoctorList()
        {
            var list = new List<SelectListItem>();
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT DoctorID, u.FullName FROM Doctors d INNER JOIN Users u ON d.UserID = u.UserID WHERE d.WorkingStatus = 'Active'";
                using (var cmd = new SqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new SelectListItem
                        {
                            Value = reader["DoctorID"].ToString(),
                            Text = reader["FullName"].ToString()
                        });
                    }
                }
            }
            return list;
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateMedicalHistory(int id, string medicalHistory)
        {
            try
            {
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    string sql = "UPDATE Patients SET MedicalHistory = @history WHERE PatientID = @id";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@history", (object)medicalHistory ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }

                TempData["ok"] = "Cập nhật tiểu sử bệnh án thành công!";
            }
            catch (Exception ex)
            {
                TempData["err"] = "Lỗi khi cập nhật bệnh án: " + ex.Message;
            }

            return RedirectToAction("Patients");
        }
        private List<SelectListItem> GetPatientList()
        {
            var list = new List<SelectListItem>();
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT PatientID, Patient_name FROM Patients";
                using (var cmd = new SqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new SelectListItem
                        {
                            Value = reader["PatientID"].ToString(),
                            Text = reader["Patient_name"].ToString()
                        });
                    }
                }
            }
            return list;
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateMedicalHistoryAjax(int id, string medicalHistory)
        {
            try
            {
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    string sql = "UPDATE Patients SET MedicalHistory = @history WHERE PatientID = @id";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@history", (object)medicalHistory ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new
                {
                    success = true,
                    newText = string.IsNullOrWhiteSpace(medicalHistory) ? "<i>Chưa có</i>" : medicalHistory
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi khi cập nhật bệnh án: " + ex.Message
                });
            }
        }
        // ========================= AJAX: Lấy giá dịch vụ =========================
        [HttpGet]
        public JsonResult GetServiceFee(int serviceId)
        {
            decimal fee = 0;
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT Fee FROM Services WHERE ServiceID = @id";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", serviceId);
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        fee = Convert.ToDecimal(result);
                }
            }
            return Json(new { fee = fee }, JsonRequestBehavior.AllowGet);
        }

        private List<SelectListItem> GetServiceList()
        {
            var list = new List<SelectListItem>();
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT ServiceID, ServiceName FROM Services";
                using (var cmd = new SqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new SelectListItem
                        {
                            Value = reader["ServiceID"].ToString(),
                            Text = reader["ServiceName"].ToString()
                        });
                    }
                }
            }
            return list;
        }
    }
}
