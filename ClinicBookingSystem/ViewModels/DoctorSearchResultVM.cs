using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ClinicBookingSystem.ViewModels
{
    public class DoctorSearchResultVM
    {
        public int DoctorID { get; set; }
        public string FullName { get; set; }
        public string Specialization { get; set; } // hoặc SpecialtyName
        public string ImageUrl { get; set; } // nếu có đường dẫn ảnh
        public string Link { get; set; }
    }
}