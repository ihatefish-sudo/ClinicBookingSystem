using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using ClinicBookingSystem.Models;
using ClinicBookingSystem.ViewModels;

namespace ClinicBookingSystem.Controllers
{
    public class HomeController : Controller
    {

        public ActionResult Index()
        {
            return View();
        }
        public JsonResult GetSuggestions(string term)
        {
            var suggestions = new[]
            {
        new { Label = "Bác sĩ Nguyễn Văn A", Type = "Bác sĩ", Link = Url.Action("Details", "Doctor", new { id = 1 }) },
        new { Label = "Dịch vụ Khám tổng quát", Type = "Dịch vụ", Link = Url.Action("Details", "Service", new { id = 2 }) },
        new { Label = "Phòng khám GITCHEE", Type = "Cơ sở y tế", Link = Url.Action("Details", "Clinic", new { id = 3 }) }
    };

            var filtered = suggestions
                .Where(s => s.Label.ToLower().Contains(term.ToLower()))
                .ToList();

            return Json(filtered, JsonRequestBehavior.AllowGet);
        }

    }
}
