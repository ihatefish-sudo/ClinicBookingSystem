using System.Net;
using System.Net.Mail;
using System.Configuration;

namespace ClinicBookingSystem.Services
{
    public class EmailService
    {
        public static void SendEmail(string toEmail, string subject, string body)
        {
            var from = ConfigurationManager.AppSettings["MailFrom"] ?? "clinic.gitchee@gmail.com";
            var smtp = new SmtpClient
            {
                Host = "smtp.gmail.com",
                Port = 587,
                EnableSsl = true,
                Credentials = new NetworkCredential("clinic.gitchee@gmail.com", "MẬT_KHẨU_ỨNG_DỤNG")
            };

            var message = new MailMessage(from, toEmail)
            {
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };

            smtp.Send(message);
        }
    }
}
