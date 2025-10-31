using System.Collections.Generic;

namespace ClinicBookingSystem.Models
{
    public class SearchResultViewModel
    {
        public string Keyword { get; set; }
        public IEnumerable<object> Doctors { get; set; }
        public IEnumerable<object> Services { get; set; }
    }
}
