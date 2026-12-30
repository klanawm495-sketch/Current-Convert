using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace CurrencyConverter.Models
{
    public sealed class RateSnapshot
    {
        [JsonProperty("date")]
        public string DateText { get; set; }

        [JsonProperty("base")]
        public string BaseCurrency { get; set; }

        [JsonProperty("rates")]
        public Dictionary<string, decimal> Rates { get; set; } =
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        [JsonIgnore]
        public DateTime ParsedDate { get; set; }
    }

    public sealed class CurrencyRowView
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public decimal RatePerUsd { get; set; }
    }

    public sealed class FavoritePair
    {
        public string FromCurrency { get; set; }
        public string ToCurrency { get; set; }
    }

    public sealed class HistoryPoint
    {
        public DateTime Date { get; set; }
        public decimal Rate { get; set; }
    }

    public sealed class HistoryAnalysisResult
    {
        public int DaysCount { get; set; }
        public decimal MinRate { get; set; }
        public decimal MaxRate { get; set; }
        public decimal AverageRate { get; set; }
        public List<HistoryPoint> Points { get; set; } = new List<HistoryPoint>();
    }
}