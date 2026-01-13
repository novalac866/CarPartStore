using CarPartsStore.Models;

namespace CarPartStore.Services
{
    public interface IEmailService
    {
        Task SendOrderEmailAsync(string toEmail, string customerName, string phoneNumber,
            List<CartItem> cartItems, byte[] excelFile, string fileName);

        Task SendConfirmationEmailAsync(string toEmail, string customerName, string phoneNumber);

        Task SendErrorEmailAsync(string errorMessage, string stackTrace);
        Task SendEmailWithAttachmentAsync(string toEmail, string subject, string body, byte[] attachmentBytes, string attachmentFileName);

    }
}
