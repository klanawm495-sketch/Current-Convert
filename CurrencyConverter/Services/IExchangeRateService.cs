using System;
using System.Collections.Generic;
using CurrencyConverter.Models;

namespace CurrencyConverter.Services
{
    public interface IExchangeRateService
    {
        IReadOnlyList<DateTime> AvailableDates { get; }
        DateTime? LatestDate { get; }

        void LoadDirectory(string directoryPath, out List<string> errors);
        void ImportFiles(IEnumerable<string> filePaths, out int importedCount, out List<string> errors);
        bool TryGetSnapshot(DateTime date, out RateSnapshot snapshot);
        decimal Convert(decimal amount, string fromCurrency, string toCurrency, out decimal unitRate);
        HistoryAnalysisResult AnalyzeHistory(string currencyCode, DateTime fromDate, DateTime toDate);

        IReadOnlyList<FavoritePair> Favorites { get; }
        bool AddFavorite(string fromCurrency, string toCurrency);
        void RemoveFavoriteAt(int index);
        void ClearFavorites();
    }
}