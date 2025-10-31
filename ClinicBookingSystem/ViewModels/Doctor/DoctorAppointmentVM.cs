using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ClinicBookingSystem.ViewModels.Doctor
{
    public class DoctorAppointmentVM
    {
        public int AppointmentID { get; set; }
        public int PatientID { get; set; }
        public string PatientName { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string TimeSlot { get; set; }
        public string Status { get; set; }
        public string ServiceName { get; set; }
    }
}