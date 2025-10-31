using System;
using System.ComponentModel.DataAnnotations;

namespace ClinicBookingSystem.ViewModels.Patient
{
    public class MyAppointmentVM
    {
        public int AppointmentID { get; set; }
        public string ServiceName { get; set; }
        public string DoctorName { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string TimeSlot { get; set; }
        public string Status { get; set; }

        public decimal Price { get; set; }
    }

    public class BookingViewModel
    {
        // 🔹 Bác sĩ
        [Required(ErrorMessage = "Vui lòng chọn bác sĩ.")]
        [Display(Name = "Bác sĩ")]
        public int DoctorId { get; set; }

        // 🔹 Dịch vụ
        [Required(ErrorMessage = "Vui lòng chọn dịch vụ.")]
        [Display(Name = "Dịch vụ")]
        public int ServiceId { get; set; }

        // 🔹 Ngày hẹn
        [Required(ErrorMessage = "Vui lòng chọn ngày hẹn.")]
        [DataType(DataType.Date)]
        [Display(Name = "Ngày hẹn")]
        public DateTime AppointmentDate { get; set; }

        // 🔹 Khung giờ
        [Required(ErrorMessage = "Vui lòng chọn khung giờ.")]
        [Display(Name = "Khung giờ")]
        public string TimeSlot { get; set; }

        // 🔹 Thông tin bệnh nhân
        [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
        [StringLength(100)]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; }

        [Display(Name = "Giới tính")]
        public string Gender { get; set; }

        [Display(Name = "Địa chỉ")]
        public string Address { get; set; }

        [Display(Name = "Tiểu sử bệnh lý")]
        public string MedicalHistory { get; set; }

        [Display(Name = "Ghi chú thêm")]
        public string Notes { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Ngày sinh")]
        public DateTime? DateOfBirth { get; set; }

        // ✅ THÊM MỚI — Giá của dịch vụ (đã giảm hoặc chưa giảm)
        [Display(Name = "Giá dịch vụ")]
        [DataType(DataType.Currency)]
        public decimal Price { get; set; }

        // ✅ THÊM MỚI — Mã khuyến mãi người dùng nhập
        [Display(Name = "Mã khuyến mãi")]
        [StringLength(50)]
        public string Code { get; set; }
    }
}
