using System;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CurrencyConverter.Services;

namespace CurrencyConverter.Forms
{
    public sealed class ConverterForm : Form
    {
        private readonly IExchangeRateService _service;
        private readonly Action<string, string> _onAddFavorite;

        private readonly Label _lblLatestDate = new Label();
        private readonly ComboBox _cmbFrom = new ComboBox();
        private readonly ComboBox _cmbTo = new ComboBox();
        private readonly TextBox _txtAmount = new TextBox();
        private readonly TextBox _txtResult = new TextBox();
        private readonly Label _lblUnitRate = new Label();

        public ConverterForm(IExchangeRateService service, Action<string, string> onAddFavorite)
        {
            _service = service;
            _onAddFavorite = onAddFavorite;

            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            var latest = _service.LatestDate;
            _lblLatestDate.Text = latest.HasValue
                ? $"أحدث تاريخ للأسعار: {latest.Value.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)}"
                : "لا توجد بيانات أسعار.";
            _lblLatestDate.Location = new Point(25, 25);
            _lblLatestDate.AutoSize = true;
            _lblLatestDate.Font = new System.Drawing.Font("Tahoma", 12, System.Drawing.FontStyle.Bold);

            var lblFrom = new Label { Text = "من عملة", Location = new Point(25, 80), AutoSize = true };
            _cmbFrom.Location = new Point(120, 76);
            _cmbFrom.Width = 140;
            _cmbFrom.DropDownStyle = ComboBoxStyle.DropDownList;

            var lblTo = new Label { Text = "إلى عملة", Location = new Point(25, 125), AutoSize = true };
            _cmbTo.Location = new Point(120, 121);
            _cmbTo.Width = 140;
            _cmbTo.DropDownStyle = ComboBoxStyle.DropDownList;

            var btnSwap = new Button { Text = "تبديل العملات", Location = new Point(280, 95), Size = new Size(120, 34) };
            btnSwap.Click += (s, e) =>
            {
                var tmp = _cmbFrom.SelectedItem;
                _cmbFrom.SelectedItem = _cmbTo.SelectedItem;
                _cmbTo.SelectedItem = tmp;
                Recalculate();
            };

            var lblAmount = new Label { Text = "المبلغ", Location = new Point(25, 175), AutoSize = true };
            _txtAmount.Location = new Point(120, 171);
            _txtAmount.Width = 140;
            _txtAmount.Text = "100";

            var lblResult = new Label { Text = "المبلغ بعد التحويل", Location = new Point(25, 220), AutoSize = true };
            _txtResult.Location = new Point(120, 216);
            _txtResult.Width = 180;
            _txtResult.ReadOnly = true;

            var btnConvert = new Button { Text = "تحويل", Location = new Point(320, 170), Size = new Size(100, 34) };
            btnConvert.Click += (s, e) => Recalculate();

            var btnFav = new Button { Text = "إضافة للمفضلة", Location = new Point(320, 215), Size = new Size(130, 34) };
            btnFav.Click += (s, e) =>
            {
                var from = _cmbFrom.SelectedItem?.ToString();
                var to = _cmbTo.SelectedItem?.ToString();
                if (!string.IsNullOrWhiteSpace(from) && !string.IsNullOrWhiteSpace(to))
                    _onAddFavorite?.Invoke(from, to);
            };

            _lblUnitRate.Location = new Point(25, 275);
            _lblUnitRate.AutoSize = true;
            _lblUnitRate.Font = new System.Drawing.Font("Tahoma", 11, System.Drawing.FontStyle.Bold);

            _cmbFrom.SelectedIndexChanged += (s, e) => Recalculate();
            _cmbTo.SelectedIndexChanged += (s, e) => Recalculate();
            _txtAmount.TextChanged += (s, e) => Recalculate();

            Controls.AddRange(new Control[]
            {
                _lblLatestDate, lblFrom, _cmbFrom, lblTo, _cmbTo, btnSwap,
                lblAmount, _txtAmount, lblResult, _txtResult, btnConvert, btnFav, _lblUnitRate
            });

            PopulateCurrencies();
            Recalculate();
        }

        public void SetPair(string fromCurrency, string toCurrency)
        {
            if (_cmbFrom.Items.Contains(fromCurrency)) _cmbFrom.SelectedItem = fromCurrency;
            if (_cmbTo.Items.Contains(toCurrency)) _cmbTo.SelectedItem = toCurrency;
            Recalculate();
        }

        private void PopulateCurrencies()
        {
            if (!_service.LatestDate.HasValue || !_service.TryGetSnapshot(_service.LatestDate.Value, out var snap))
                return;

            var codes = snap.Rates.Keys.OrderBy(k => k).ToArray();
            _cmbFrom.Items.AddRange(codes);
            _cmbTo.Items.AddRange(codes);

            if (codes.Contains("USD")) _cmbFrom.SelectedItem = "USD";
            if (codes.Contains("ILS")) _cmbTo.SelectedItem = "ILS";
        }

        private void Recalculate()
        {
            var from = _cmbFrom.SelectedItem?.ToString();
            var to = _cmbTo.SelectedItem?.ToString();
            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to)) return;

            if (!decimal.TryParse(_txtAmount.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) &&
                !decimal.TryParse(_txtAmount.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out amount))
            {
                _txtResult.Text = string.Empty;
                return;
            }

            if (amount < 0m)
            {
                _txtResult.Text = "قيمة غير صالحة";
                return;
            }

            try
            {
                var result = _service.Convert(amount, from, to, out var unitRate);
                _txtResult.Text = result.ToString("N4", CultureInfo.InvariantCulture);
                _lblUnitRate.Text = $"1 {from} = {unitRate.ToString("N6", CultureInfo.InvariantCulture)} {to}";
            }
            catch (Exception ex)
            {
                _txtResult.Text = ex.Message;
            }
        }
    }
}
