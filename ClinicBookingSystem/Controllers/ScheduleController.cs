using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ClinicBookingSystem.Models;

namespace ClinicBookingSystem.Controllers
{
    public class ScheduleController : Controller
    {
        private readonly ClinicBookingDBEntities1 db = new ClinicBookingDBEntities1();
        // GET: Schedule
        public ActionResult Index()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Schedule schedule)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra trùng lịch cho bác sĩ
                bool isConflict = db.Schedules.Any(s =>
                    s.DoctorID == schedule.DoctorID &&
                    s.WorkDate == schedule.WorkDate &&
                    (
                        (schedule.StartTime >= s.StartTime && schedule.StartTime < s.EndTime) ||
                        (schedule.EndTime > s.StartTime && schedule.EndTime <= s.EndTime) ||
                        (schedule.StartTime <= s.StartTime && schedule.EndTime >= s.EndTime)
                    )
                );

                if (isConflict)
                {
                    ModelState.AddModelError("", "Khung giờ này đã được đặt cho bác sĩ. Vui lòng chọn khung giờ khác.");
                    ViewBag.DoctorID = new SelectList(db.Doctors, "DoctorID", "DoctorID", schedule.DoctorID);
                    return View(schedule);
                }

                db.Schedules.Add(schedule);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.DoctorID = new SelectList(db.Doctors, "DoctorID", "DoctorID", schedule.DoctorID);
            return View(schedule);
        }
        [HttpGet]
        [AllowAnonymous] // chỉ đọc dữ liệu, không cần token
        public JsonResult GetUnavailableSlots(int doctorId, DateTime date)
        {
            using (var db = new ClinicBookingDBEntities1())
            {
                // Lấy danh sách khung giờ đã có lịch (đã có appointment hoặc IsAvailable = false)
                var bookedSlots = db.Schedules
                    .Where(s => s.DoctorID == doctorId && s.WorkDate == date && s.IsAvailable == false)
                    .Select(s => new
                    {
                        start = s.StartTime.ToString(@"hh\:mm"),
                        end = s.EndTime.ToString(@"hh\:mm")
                    })
                    .ToList();

                return Json(bookedSlots, JsonRequestBehavior.AllowGet);
            }
        }

    }
}