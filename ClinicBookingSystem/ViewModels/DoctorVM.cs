using System;
using System.Collections.Generic;

namespace ClinicBookingSystem.ViewModels
{
    public class DoctorVM
    {
        public int DoctorID { get; set; }
        public string FullName { get; set; }
        public string Specialty { get; set; }
        public string Qualification { get; set; }
        public int ExperienceYears { get; set; }
    }

    public class DoctorDetailVM : DoctorVM
    {
        public decimal AvgFee { get; set; }
        public string ImageUrl { get; set; }
        public List<string> Schedules { get; set; }
    }

}
