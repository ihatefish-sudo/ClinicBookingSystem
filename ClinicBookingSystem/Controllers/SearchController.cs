using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;

namespace ClinicBookingSystem.Controllers
{
    public class SearchController : Controller
    {
        private readonly string connStr =
            ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;

        // 🔍 Action trả JSON cho AJAX gợi ý
        [HttpGet]
        public JsonResult GetSuggestions(string term)
        {
            var results = new List<object>();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                // 🔹 1. Tìm bác sĩ
                string sqlDoctors = @"
                    SELECT TOP 5 
                        d.DoctorID, 
                        u.FullName 
                    FROM Doctors d
                    INNER JOIN Users u ON d.UserID = u.UserID
                    WHERE u.FullName LIKE @term";

                using (var cmd = new SqlCommand(sqlDoctors, conn))
                {
                    cmd.Parameters.AddWithValue("@term", "%" + term + "%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            results.Add(new
                            {
                                Label = reader["FullName"].ToString(),
                                Type = "Bác sĩ",
                                Link = Url.Action("Details", "Doctor", new { id = reader["DoctorID"] })
                            });
                        }
                    }
                }

                // 🔹 2. Tìm dịch vụ
                string sqlServices = @"
                    SELECT TOP 5 
                        ServiceID, ServiceName 
                    FROM Services
                    WHERE ServiceName LIKE @term";

                using (var cmd = new SqlCommand(sqlServices, conn))
                {
                    cmd.Parameters.AddWithValue("@term", "%" + term + "%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            results.Add(new
                            {
                                Label = reader["ServiceName"].ToString(),
                                Type = "Dịch vụ",
                                Link = Url.Action("Details", "Service", new { sid = reader["ServiceID"] })
                            });
                        }
                    }
                }
            }

            return Json(results, JsonRequestBehavior.AllowGet);
        }

        // 🔎 Trang kết quả tìm kiếm (khi nhấn Enter)
        public ActionResult Index(string keyword)
        {
            var doctorResults = new List<dynamic>();
            var serviceResults = new List<dynamic>();
            if (string.IsNullOrWhiteSpace(keyword))
            {
                ViewBag.Keyword = "";
                ViewBag.Doctors = doctorResults;
                ViewBag.Services = serviceResults;
                return View();
            }
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                // Tìm bác sĩ
                string sqlDoctor = @"
                    SELECT d.DoctorID, u.FullName, s.Name AS Specialty
                    FROM Doctors d
                    INNER JOIN Users u ON d.UserID = u.UserID
                    LEFT JOIN Specialties s ON d.SpecialtyID = s.SpecialtyID
                    WHERE u.FullName LIKE @keyword";

                using (var cmd = new SqlCommand(sqlDoctor, conn))
                {
                    cmd.Parameters.AddWithValue("@keyword", "%" + keyword + "%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            doctorResults.Add(new
                            {
                                ID = reader["DoctorID"],
                                Name = reader["FullName"],
                                Specialty = reader["Specialty"]
                            });
                        }
                    }
                }

                // Tìm dịch vụ
                string sqlService = @"
                    SELECT ServiceID, ServiceName, Fee
                    FROM Services
                    WHERE ServiceName LIKE @keyword";

                using (var cmd = new SqlCommand(sqlService, conn))
                {
                    cmd.Parameters.AddWithValue("@keyword", "%" + keyword + "%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            serviceResults.Add(new
                            {
                                ID = reader["ServiceID"],
                                Name = reader["ServiceName"],
                                Fee = Convert.ToDecimal(reader["Fee"])
                            });
                        }
                    }
                }
            }

            ViewBag.Keyword = keyword;
            ViewBag.Doctors = doctorResults;
            ViewBag.Services = serviceResults;

            return View();
        }
    }
}
