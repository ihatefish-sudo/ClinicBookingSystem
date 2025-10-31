using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ClinicBookingSystem.ViewModels.Patient
{
    public class PatientAppointmentVM
    {
        public int AppointmentID { get; set; }
        public string ServiceName { get; set; }
        public string DoctorName { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string TimeSlot { get; set; }
        public string Status { get; set; }
        public decimal Price { get; set; }
    }
}