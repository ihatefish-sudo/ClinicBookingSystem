using System.Collections.Generic;

namespace ClinicBookingSystem.ViewModels
{
    public class ServiceDetailVM
    {
        public int ServiceID { get; set; }
        public string ServiceName { get; set; }
        public string Description { get; set; }
        public decimal Fee { get; set; }
        public int DurationMinutes { get; set; }
        public string SpecialtyName { get; set; }
        public string ImageUrl { get; set; }   // ✅ cần trường này để hiển thị ảnh
        public List<ServiceSummaryVM> RelatedServices { get; set; } = new List<ServiceSummaryVM>();
    }

    public class ServiceSummaryVM
    {
        public int ServiceID { get; set; }
        public string ServiceName { get; set; }
        public decimal Fee { get; set; }
        public string ImageUrl { get; set; }   // ✅ ảnh nhỏ ở danh sách liên quan
    }
}