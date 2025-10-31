using System;
using System.ComponentModel.DataAnnotations;

namespace ClinicBookingSystem.ViewModels.Admin
{
    public class AdminPromotionVM
    {
        public int PromotionID { get; set; }

        [Required(ErrorMessage = "Mã khuyến mãi là bắt buộc")]
        [Display(Name = "Mã khuyến mãi")]
        public string Code { get; set; }

        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [Range(0, 100, ErrorMessage = "Giá trị giảm phải nằm trong khoảng 0 - 100%")]
        [Display(Name = "Phần trăm giảm (%)")]
        public decimal DiscountPercent { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime StartDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Ngày kết thúc")]
        public DateTime EndDate { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }
    }
}
