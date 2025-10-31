namespace ClinicBookingSystem.ViewModels
{
    public class SearchResultVM
    {
        public string Name { get; set; }      // Tên đối tượng (VD: tên bác sĩ, tên dịch vụ)
        public string Type { get; set; }      // Loại đối tượng (Doctor / Service / Patient / etc)
        public string Info { get; set; }      // Thông tin bổ sung
        public string Link { get; set; }      // Link chi tiết
    }
}
