using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ClinicBookingSystem.ViewModels.Doctor
{
    public class DoctorPatientInfoVM
    {
        public int PatientID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Gender { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Address { get; set; }
        public string MedicalHistory { get; set; }
    }
}