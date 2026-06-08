namespace SmartAttendance.Core.Entities
{
    public class SmtpSettings
    {
        public int SettingId { get; set; }
        public string Server { get; set; } = "smtp.gmail.com";
        public int Port { get; set; } = 587;
        public string SenderName { get; set; } = "Smart University Management System";
        public string SenderEmail { get; set; } = "noreply@smartattendance.com";
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty; // Store encrypted or plain for simple demo
        public bool EnableSsl { get; set; } = true;
    }
}
