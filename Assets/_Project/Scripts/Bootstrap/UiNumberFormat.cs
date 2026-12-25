using System.Globalization;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Cách viết số trên giao diện, giống nhau trên mọi máy bất kể ngôn ngữ hệ thống.</summary>
    internal static class UiNumberFormat
    {
        /// <summary>Dấu thập phân là dấu phẩy.</summary>
        internal static readonly NumberFormatInfo Vietnamese = new NumberFormatInfo
        {
            NumberDecimalSeparator = ","
        };
    }
}
