using System;
using QRCoder;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Infrastructure.Services
{
    public class QrCodeService : IQrCodeService
    {
        public string GenerateQrCodeBase64(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            using (var qrGenerator = new QRCodeGenerator())
            using (var qrCodeData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q))
            using (var qrCode = new PngByteQRCode(qrCodeData))
            {
                byte[] qrCodeImage = qrCode.GetGraphic(20);
                return Convert.ToBase64String(qrCodeImage);
            }
        }
    }
}
