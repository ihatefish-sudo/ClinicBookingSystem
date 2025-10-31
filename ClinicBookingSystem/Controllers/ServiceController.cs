using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Web.Mvc;
using ClinicBookingSystem.ViewModels;

namespace ClinicBookingSystem.Controllers
{
    public class ServiceController : Controller
    {
        private readonly string connStr =
            ConfigurationManager.ConnectionStrings["ClinicBookingDB"].ConnectionString;

        public ActionResult Details(int id)
        {
            var model = new ServiceDetailVM();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                // 🔹 Lấy thông tin dịch vụ
                string sql = @"
                    SELECT S.ServiceID, S.ServiceName, S.Description, S.Fee, S.DurationMinutes, SP.Name AS SpecialtyName
                    FROM Services S
                    INNER JOIN Specialties SP ON S.SpecialtyID = SP.SpecialtyID
                    WHERE S.ServiceID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model.ServiceID = (int)reader["ServiceID"];
                            model.ServiceName = reader["ServiceName"].ToString();
                            model.Description = reader["Description"].ToString();
                            model.Fee = Convert.ToDecimal(reader["Fee"]);
                            model.DurationMinutes = Convert.ToInt32(reader["DurationMinutes"]);
                            model.SpecialtyName = reader["SpecialtyName"].ToString();
                        }
                    }
                }

                // 🔹 Gán ảnh dựa vào ID
                string imagePath = $"/Content/images/services/{id}.jpg";
                string serverPath = Server.MapPath(imagePath);
                model.ImageUrl = System.IO.File.Exists(serverPath)
                    ? imagePath
                    : "/Content/images/services/default.jpg";

                // 🔹 Lấy dịch vụ liên quan
                string sqlRelated = @"
                    SELECT TOP 4 S.ServiceID, S.ServiceName, S.Fee
                    FROM Services S
                    INNER JOIN Specialties SP ON S.SpecialtyID = SP.SpecialtyID
                    WHERE SP.Name = @specName AND S.ServiceID <> @id";

                using (var cmd = new SqlCommand(sqlRelated, conn))
                {
                    cmd.Parameters.AddWithValue("@specName", model.SpecialtyName);
                    cmd.Parameters.AddWithValue("@id", id);

                    var related = new List<ServiceSummaryVM>();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int relatedId = (int)reader["ServiceID"];
                            string relatedPath = $"/Content/images/services/{relatedId}.jpg";
                            string relatedServerPath = Server.MapPath(relatedPath);

                            related.Add(new ServiceSummaryVM
                            {
                                ServiceID = relatedId,
                                ServiceName = reader["ServiceName"].ToString(),
                                Fee = Convert.ToDecimal(reader["Fee"]),
                                ImageUrl = System.IO.File.Exists(relatedServerPath)
                                    ? relatedPath
                                    : "/Content/images/services/default.jpg"
                            });
                        }
                    }
                    model.RelatedServices = related;
                }
            }

            return View(model);
        }
    }
}
