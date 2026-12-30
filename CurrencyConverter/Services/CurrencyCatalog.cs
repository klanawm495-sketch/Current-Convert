using System;
using System.Collections.Generic;

namespace CurrencyConverter.Services
{
    public static class CurrencyCatalog
    {
        private static readonly Dictionary<string, string> ArabicNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "USD", "دولار أمريكي" },
                { "ILS", "شيكل" },
                { "JOD", "دينار أردني" },
                { "EGP", "جنيه مصري" },
                { "SAR", "ريال سعودي" },
                { "AED", "درهم إماراتي" },
                { "KWD", "دينار كويتي" },
                { "QAR", "ريال قطري" },
                { "BHD", "دينار بحريني" },
                { "OMR", "ريال عماني" },
                { "TRY", "ليرة تركية" }
            };

        public static string GetArabicName(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return string.Empty;
            return ArabicNames.TryGetValue(code.Trim(), out var name) ? name : code.Trim().ToUpperInvariant();
        }
    }
}