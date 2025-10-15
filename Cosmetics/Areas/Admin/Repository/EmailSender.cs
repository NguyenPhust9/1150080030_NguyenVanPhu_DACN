using Cosmetics.Areas.Admin.Repository;
using System.Net;
using System.Net.Mail;

namespace Cosmetics
{
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string message)
        {
            var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true, //bật bảo mật
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential("1150080030@sv.hcmunre.edu.vn", "ufzm mjiw ronz zdeg")
            };

            return client.SendMailAsync(
                new MailMessage(from: "1150080030@sv.hcmunre.edu.vn",
                                to: email,
                                subject,
                                message
                                ));
        }
    }
}