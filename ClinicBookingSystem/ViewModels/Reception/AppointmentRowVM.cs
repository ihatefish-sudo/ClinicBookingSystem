using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace ClinicBookingSystem.ViewModels.Reception
{
    public class AppointmentRowVM
    {
        public int Id { get; set; }
        public string DoctorName { get; set; }
        public string PatientName { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string TimeSlot { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
    }
    public class AppointmentFilterVM
    {
        public int? DoctorId { get; set; }
        public DateTime? Date { get; set; }
        public string Status { get; set; }
        public IEnumerable<SelectListItem> Doctors { get; set; }
        
    }
    public class PatientVM
    {
        public int PatientID { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Address { get; set; }
        public string MedicalHistory { get; set; }
        
    }
    public class AppointmentFormVM
    {
        public int AppointmentID { get; set; }
        public int PatientID { get; set; }
        public int DoctorID { get; set; }
        public int ServiceID { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string TimeSlot { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
    }

}