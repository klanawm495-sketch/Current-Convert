using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CurrencyConverter.Models;
using Newtonsoft.Json;

namespace CurrencyConverter.Services
{
    public sealed class ExchangeRateService : IExchangeRateService
    {
        private readonly SortedList<DateTime, RateSnapshot> _archive = new SortedList<DateTime, RateSnapshot>();
        private readonly List<FavoritePair> _favorites = new List<FavoritePair>();

        public IReadOnlyList<DateTime> AvailableDates => _archive.Keys.OrderByDescending(d => d).ToList();
        public DateTime? LatestDate => _archive.Count > 0 ? _archive.Keys.Max() : (DateTime?)null;
        public IReadOnlyList<FavoritePair> Favorites => _favorites;

        public void LoadDirectory(string directoryPath, out List<string> errors)
        {
            errors = new List<string>();
            if (!Directory.Exists(directoryPath))
            {
                errors.Add($"مجلد البيانات غير موجود: {directoryPath}");
                return;
            }

            var files = Directory.GetFiles(directoryPath, "*.json", SearchOption.TopDirectoryOnly);
            ImportFiles(files, out _, out errors);
        }

        public void ImportFiles(IEnumerable<string> filePaths, out int importedCount, out List<string> errors)
        {
            importedCount = 0;
            errors = new List<string>();
            if (filePaths == null) return;

            foreach (var path in filePaths)
            {
                try
                {
                    var content = File.ReadAllText(path);
                    var snapshot = JsonConvert.DeserializeObject<RateSnapshot>(content);

                    if (snapshot == null || snapshot.Rates == null || snapshot.Rates.Count == 0)
                    {
                        errors.Add($"{Path.GetFileName(path)}: محتوى JSON فارغ أو غير صالح.");
                        continue;
                    }

                    if (!DateTime.TryParseExact(
                            snapshot.DateText?.Trim(),
                            "yyyy-MM-dd",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out var parsedDate))
                    {
                        errors.Add($"{Path.GetFileName(path)}: صيغة التاريخ غير صحيحة (المطلوب yyyy-MM-dd).");
                        continue;
                    }

                    if (!string.Equals(snapshot.BaseCurrency?.Trim(), "USD", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add($"{Path.GetFileName(path)}: العملة المرجعية يجب أن تكون USD.");
                        continue;
                    }

                    if (!snapshot.Rates.TryGetValue("USD", out var usdRate) || usdRate != 1.0m)
                    {
                        errors.Add($"{Path.GetFileName(path)}: يجب توفر USD بسعر 1.0.");
                        continue;
                    }

                    var cleanRates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                    bool invalidRate = false;
                    foreach (var kv in snapshot.Rates)
                    {
                        var code = kv.Key?.Trim().ToUpperInvariant();
                        if (string.IsNullOrWhiteSpace(code) || kv.Value <= 0m)
                        {
                            invalidRate = true;
                            break;
                        }
                        cleanRates[code] = kv.Value;
                    }

                    if (invalidRate)
                    {
                        errors.Add($"{Path.GetFileName(path)}: تحتوي الأسعار على قيم صفرية أو سالبة.");
                        continue;
                    }

                    snapshot.ParsedDate = parsedDate.Date;
                    snapshot.BaseCurrency = "USD";
                    snapshot.Rates = cleanRates;

                    _archive[snapshot.ParsedDate] = snapshot;
                    importedCount++;
                }
                catch (Exception ex)
                {
                    errors.Add($"{Path.GetFileName(path)}: فشل القراءة ({ex.Message}).");
                }
            }
        }

        public bool TryGetSnapshot(DateTime date, out RateSnapshot snapshot)
            => _archive.TryGetValue(date.Date, out snapshot);

        public decimal Convert(decimal amount, string fromCurrency, string toCurrency, out decimal unitRate)
        {
            unitRate = 0m;
            if (!LatestDate.HasValue)
                throw new InvalidOperationException("لا توجد ملفات أسعار متاحة للتحويل.");

            var latest = _archive[LatestDate.Value];
            if (!latest.Rates.TryGetValue(fromCurrency, out var rateFrom) ||
                !latest.Rates.TryGetValue(toCurrency, out var rateTo))
                throw new KeyNotFoundException("إحدى العملات المختارة غير متوفرة في أحدث ملف.");

            if (amount < 0m)
                throw new ArgumentException("المبلغ يجب أن يكون غير سالب.");

            unitRate = rateTo / rateFrom;
            return amount * unitRate;
        }

        public HistoryAnalysisResult AnalyzeHistory(string currencyCode, DateTime fromDate, DateTime toDate)
        {
            var start = fromDate.Date;
            var end = toDate.Date;
            if (start > end)
                throw new ArgumentException("تاريخ البداية يجب أن يكون أصغر من أو يساوي تاريخ النهاية.");

            var points = new List<HistoryPoint>();
            foreach (var kv in _archive)
            {
                if (kv.Key >= start && kv.Key <= end &&
                    kv.Value.Rates.TryGetValue(currencyCode, out var rate))
                {
                    points.Add(new HistoryPoint { Date = kv.Key, Rate = rate });
                }
            }

            if (points.Count == 0)
                throw new InvalidOperationException("لا توجد بيانات متوفرة ضمن الفترة المحددة.");

            return new HistoryAnalysisResult
            {
                DaysCount = points.Count,
                MinRate = points.Min(p => p.Rate),
                MaxRate = points.Max(p => p.Rate),
                AverageRate = points.Average(p => p.Rate),
                Points = points
            };
        }

        public bool AddFavorite(string fromCurrency, string toCurrency)
        {
            var from = fromCurrency?.Trim().ToUpperInvariant();
            var to = toCurrency?.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || from == to)
                return false;

            if (_favorites.Any(f => f.FromCurrency == from && f.ToCurrency == to))
                return false;

            _favorites.Add(new FavoritePair { FromCurrency = from, ToCurrency = to });
            return true;
        }

        public void RemoveFavoriteAt(int index)
        {
            if (index >= 0 && index < _favorites.Count)
                _favorites.RemoveAt(index);
        }

        public void ClearFavorites() => _favorites.Clear();
    }
}