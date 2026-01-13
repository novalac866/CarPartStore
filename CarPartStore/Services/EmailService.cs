using CarPartsStore.Data;
using CarPartsStore.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Text;

namespace CarPartStore.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;
        private readonly ApplicationDbContext _dbContext;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger, ApplicationDbContext dbContext)
        {
            _configuration = configuration;
            _logger = logger;
            _dbContext = dbContext;
        }

        private (string SmtpServer, int Port, string Username, string Password, string SenderName, string SenderEmail, string AdminEmail) GetEmailSettings()
        {
            var section = _configuration.GetSection("EmailSettings");

            string defaultSenderEmail = section["SenderEmail"] ?? "noreply@carparts.com";
            string defaultAdminEmail = section["AdminEmail"] ?? defaultSenderEmail;

            // جلب آخر بريد إداري من قاعدة البيانات
            string adminEmailFromDb = _dbContext.Settings
                .OrderByDescending(s => s.Id)
                .Select(s => s.StoreEmail)
                .FirstOrDefault();

            // إذا لم يوجد بريد في DB، استخدم البريد الافتراضي
            string adminEmail = string.IsNullOrEmpty(adminEmailFromDb) ? adminEmailFromDb : defaultAdminEmail;

            return (
                SmtpServer: section["SmtpServer"] ?? "smtp.gmail.com",
                Port: int.Parse(section["Port"] ?? "587"),
                Username: section["Username"],
                Password: section["Password"],
                SenderName: section["SenderName"] ?? "متجر قطع غيار السيارات",
                SenderEmail: "carpartstore2@gmail.com", // ثابت من الكود
                adminEmailFromDb: adminEmailFromDb // البريد من قاعدة البيانات أو الافتراضي
            );

        }

        public async Task SendOrderEmailAsync(string toEmail, string customerName, string phoneNumber,
            List<CartItem> cartItems, byte[] excelFile, string fileName)
        {
            try
            {
                var settings = GetEmailSettings();

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(settings.SenderName, settings.SenderEmail));
                message.To.Add(MailboxAddress.Parse(toEmail));
                message.Subject = $"طلب جديد - {customerName} - {DateTime.Now:yyyy/MM/dd HH:mm}";

                var bodyBuilder = new BodyBuilder();
                var waNumber = phoneNumber.TrimStart('0'); // تحويل الرقم للصيغة الدولية
                bodyBuilder.HtmlBody = $@"
<!DOCTYPE html>
<html dir='rtl' lang='ar'>
<head><meta charset='UTF-8'><style>
body {{ font-family: Arial,sans-serif; line-height:1.6; color:#333; }}
.container {{ max-width:600px; margin:0 auto; padding:20px; background:#f9f9f9; }}
.header {{ background: linear-gradient(135deg, #2d3047 0%, #1a1c2f 100%); color:white; padding:20px; text-align:center; border-radius:5px 5px 0 0; }}
.content {{ background:white; padding:20px; border-radius:0 0 5px 5px; }}
.order-info {{ background:#f8f9fa; border:1px solid #dee2e6; padding:15px; border-radius:5px; margin-bottom:20px; }}
.order-item {{ border-bottom:1px solid #eee; padding:10px 0; }}
.footer {{ text-align:center; margin-top:30px; color:#666; font-size:12px; }}
.btn {{ display:inline-block; padding:10px 20px; background:#25D366; color:white; text-decoration:none; border-radius:5px; margin:10px 0; }}
table {{ width:100%; border-collapse:collapse; }}
th, td {{ padding:10px; text-align:right; border-bottom:1px solid #ddd; }}
th {{ background-color:#f2f2f2; }}
</style></head>
<body>
<div class='container'>
<div class='header'><h2>🚗 طلب جديد - متجر قطع غيار السيارات</h2></div>
<div class='content'>
<div class='order-info'>
<h3>معلومات العميل</h3>
<p><strong>👤 الاسم:</strong> {customerName}</p>
<p><strong>📞 الهاتف:</strong> {phoneNumber}</p>
<p><strong>📅 تاريخ الطلب:</strong> {DateTime.Now:yyyy/MM/dd HH:mm}</p>
<p><strong>🆔 رقم الطلب:</strong> ORD-{DateTime.Now:yyyyMMddHHmmss}</p>
</div>
<h3>تفاصيل الطلب ({cartItems.Count} منتجات)</h3>
<table>
<thead><tr><th>م</th><th>رقم القطعة</th><th>اسم المنتج</th><th>الكمية</th></tr></thead>
<tbody>
{string.Join("", cartItems.Select((item, index) => $@"<tr><td>{index + 1}</td><td>{item.PartNumber}</td><td>{item.NameAr}</td><td>{item.Quantity}</td></tr>"))}
</tbody>
<tfoot><tr style='background:#f8f9fa; font-weight:bold;'><td colspan='3'>المجموع</td><td>{cartItems.Sum(i => i.Quantity)}</td></tr></tfoot>
</table>
<div style='margin-top:30px; text-align:center;'>
<p>📎 تم إرفاق ملف Excel يحتوي على تفاصيل الطلب الكاملة</p>
<p>⏱️ يرجى التواصل مع العميل خلال 24 ساعة</p>
<p style='color:#666; font-size:14px;'>
<a href='https://wa.me/966 {waNumber}' style='color:#25D366; text-decoration:none;'>💬 التواصل عبر واتساب</a>
</p>
</div>
</div>
<div class='footer'>
<p>© {DateTime.Now.Year} متجر قطع غيار السيارات - جميع الحقوق محفوظة</p>
<p>هذا البريد تم إرساله تلقائياً من نظام إدارة الطلبات</p>
</div>
</div>
</body>
</html>";

                bodyBuilder.Attachments.Add(fileName, excelFile,
                    new ContentType("application", "vnd.openxmlformats-officedocument.spreadsheetml.sheet"));

                message.Body = bodyBuilder.ToMessageBody();

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync(settings.SmtpServer, settings.Port, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(settings.Username, settings.Password);
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);

                _logger.LogInformation($"تم إرسال بريد طلب جديد إلى {toEmail}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"خطأ في إرسال بريد الطلب إلى {toEmail}");
                throw;
            }
        }

        public async Task SendConfirmationEmailAsync(string toEmail, string customerName, string phoneNumber)
        {
            try
            {
                var settings = GetEmailSettings();
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(settings.SenderName, settings.SenderEmail));
                message.To.Add(MailboxAddress.Parse(toEmail));
                message.Subject = "تأكيد استلام طلبك - متجر قطع غيار السيارات";

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = $@"
<!DOCTYPE html>
<html dir='rtl' lang='ar'>
<head><meta charset='UTF-8'><style>
body {{ font-family: Arial,sans-serif; }}
.container {{ max-width:600px; margin:0 auto; padding:20px; }}
.header {{ background:#2d3047; color:white; padding:20px; text-align:center; }}
.content {{ padding:20px; background:#f9f9f9; }}
.footer {{ text-align:center; margin-top:20px; color:#666; }}
</style></head>
<body>
<div class='container'>
<div class='header'><h2>✅ تم استلام طلبك بنجاح</h2></div>
<div class='content'>
<p>عزيزي/عزيزتي <strong>{customerName}</strong>،</p>
<p>نشكرك على ثقتك بنا! تم استلام طلبك بنجاح وسيتم التواصل معك قريباً على الرقم:</p>
<p style='text-align:center; font-size:18px; color:#2d3047;'><strong>{phoneNumber}</strong></p>
<p>يرجى التأكد من أن هاتفك متاح للرد.</p>
<p>مع تحيات،<br>فريق متجر قطع غيار السيارات</p>
</div>
<div class='footer'>
<p>© {DateTime.Now.Year} متجر قطع غيار السيارات</p>
</div>
</div>
</body>
</html>";

                message.Body = bodyBuilder.ToMessageBody();

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync(settings.SmtpServer, settings.Port, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(settings.Username, settings.Password);
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في إرسال بريد التأكيد");
            }
        }

        public async Task SendErrorEmailAsync(string errorMessage, string stackTrace)
        {
            try
            {
                var settings = GetEmailSettings();
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("نظام إدارة الطلبات", settings.SenderEmail));
                message.To.Add(MailboxAddress.Parse(settings.AdminEmail));
                message.Subject = $"[خطأ] - {DateTime.Now:yyyy/MM/dd HH:mm}";

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = $@"
<h2>🚨 خطأ في نظام إدارة الطلبات</h2>
<p><strong>الوقت:</strong> {DateTime.Now:yyyy/MM/dd HH:mm:ss}</p>
<p><strong>الرسالة:</strong> {errorMessage}</p>
<p><strong>تفاصيل الخطأ:</strong></p>
<pre style='background:#f8f9fa; padding:15px; border-radius:5px;'>{stackTrace}</pre>
<hr>
<p>هذا البريد تم إرساله تلقائياً من النظام</p>";

                message.Body = bodyBuilder.ToMessageBody();

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync(settings.SmtpServer, settings.Port, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(settings.Username, settings.Password);
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في إرسال بريد الخطأ");
            }
        }

        public async Task SendEmailWithAttachmentAsync(
            string toEmail,
            string subject,
            string body,
            byte[] attachmentBytes,
            string attachmentFileName)
        {
            try
            {
                var settings = GetEmailSettings();

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(settings.SenderName, settings.SenderEmail));
                message.To.Add(MailboxAddress.Parse(toEmail));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = body;

                if (attachmentBytes != null && attachmentBytes.Length > 0)
                {
                    bodyBuilder.Attachments.Add(attachmentFileName, attachmentBytes,
                        new ContentType("application", "vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
                }

                message.Body = bodyBuilder.ToMessageBody();

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync(settings.SmtpServer, settings.Port, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(settings.Username, settings.Password);
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);

                _logger.LogInformation($"Email sent to {toEmail} with attachment {attachmentFileName}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send email with attachment to {toEmail}");
                throw;
            }
        }
    }
}
