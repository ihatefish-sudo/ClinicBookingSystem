using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ClinicBookingSystem.ViewModels.Admin
{
    // Hiển thị danh sách user
    public class AdminUserVM
    {
        public int UserID { get; set; }

        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; }

        [Display(Name = "Họ tên")]
        public string FullName { get; set; }

        [Display(Name = "Email")]
        public string Email { get; set; }

        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; }

        [Display(Name = "Vai trò")]
        public string RoleName { get; set; }

        [Display(Name = "Trạng thái")]
        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    // Tạo user mới (phiên bản thuần SQL)
    public class AdminCreateUserVM
    {
        [Required(ErrorMessage = "Tên đăng nhập là bắt buộc")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Họ tên là bắt buộc")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }

        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public string RoleName { get; set; }
    }

    // Gán vai trò
    public class AdminAssignRoleVM
    {
        public int UserID { get; set; }

        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; }

        [Display(Name = "Email")]
        public string Email { get; set; }

        public List<RolePick> Roles { get; set; }
    }

    public class RolePick
    {
        public string Name { get; set; }
        public bool Selected { get; set; }
    }

    public class ResetPasswordVM
    {
        public int UserID { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string ConfirmPassword { get; set; }

        public string Email { get; set; }
    }
    public class AdminLockUserVM
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
    }
    public class AdminUnlockUserVM
    {
        public int UserID { get; set; }

        public string Username { get; set; }

        public string FullName { get; set; }

        public string Email { get; set; }

        public bool IsActive { get; set; }
    }
    // ==================== BÁO CÁO THỐNG KÊ ====================
    public class AdminReportVM
    {
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CanceledAppointments { get; set; }

        // Thống kê theo ngày/tuần/tháng
        public int AppointmentsToday { get; set; }
        public int AppointmentsThisWeek { get; set; }
        public int AppointmentsThisMonth { get; set; }

        // Doanh thu
        public decimal RevenueToday { get; set; }
        public decimal RevenueThisWeek { get; set; }
        public decimal RevenueThisMonth { get; set; }

        // Dữ liệu biểu đồ (nếu cần)
        public List<ReportChartItem> ChartData { get; set; } = new List<ReportChartItem>();
    }

    public class ReportChartItem
    {
        public string Label { get; set; }
        public int AppointmentCount { get; set; }
        public decimal Revenue { get; set; }
    }
}
