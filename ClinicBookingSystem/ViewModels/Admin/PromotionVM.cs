using System;
using System.ComponentModel.DataAnnotations;

namespace ClinicBookingSystem.ViewModels.Admin
{
    public class PromotionVM
    {
        public int PromotionID { get; set; }

        [Required(ErrorMessage = "Mã khuyến mãi là bắt buộc")]
        public string Code { get; set; }

        public string Description { get; set; }

        [Required]
        [Range(1, 100, ErrorMessage = "Phần trăm giảm giá phải từ 1 đến 100")]
        public decimal DiscountPercent { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        public bool IsActive { get; set; }
    }
}
