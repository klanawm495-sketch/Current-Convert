using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CurrencyConverter.Models;
using CurrencyConverter.Services;

namespace CurrencyConverter.Forms
{
    public sealed class HistoryForm : Form
    {
        private readonly IExchangeRateService _service;
        private readonly ComboBox _cmbCurrency = new();
        private readonly DateTimePicker _dtFrom = new();
        private readonly DateTimePicker _dtTo = new();
        private readonly Panel _chartPanel = new();
        private readonly Label _lblStats = new();
        private List<HistoryPoint> _points = new();

        public HistoryForm(IExchangeRateService service)
        {
            _service = service;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            var lblCurrency = new Label { Text = "العملة", Location = new Point(25, 25), AutoSize = true };
            _cmbCurrency.Location = new Point(85, 21);
            _cmbCurrency.Width = 110;
            _cmbCurrency.DropDownStyle = ComboBoxStyle.DropDownList;

            var lblFrom = new Label { Text = "من تاريخ", Location = new Point(215, 25), AutoSize = true };
            _dtFrom.Location = new Point(285, 21);
            _dtFrom.Width = 135;
            _dtFrom.Format = DateTimePickerFormat.Custom;
            _dtFrom.CustomFormat = "dd-MM-yyyy";

            var lblTo = new Label { Text = "إلى تاريخ", Location = new Point(440, 25), AutoSize = true };
            _dtTo.Location = new Point(510, 21);
            _dtTo.Width = 135;
            _dtTo.Format = DateTimePickerFormat.Custom;
            _dtTo.CustomFormat = "dd-MM-yyyy";

            var btnPlot = new Button { Text = "عرض الرسم", Location = new Point(665, 19), Size = new Size(120, 32) };
            btnPlot.Click += (s, e) => PlotHistory();

            _chartPanel.Location = new Point(25, 70);
            _chartPanel.Size = new Size(760, 410);
            _chartPanel.BackColor = Color.White;
            _chartPanel.BorderStyle = BorderStyle.FixedSingle;
            _chartPanel.Paint += ChartPanel_Paint;

            _lblStats.Location = new Point(25, 500);
            _lblStats.AutoSize = true;
            _lblStats.Font = new Font("Tahoma", 11, FontStyle.Bold);

            Controls.AddRange(new Control[] { lblCurrency, _cmbCurrency, lblFrom, _dtFrom, lblTo, _dtTo, btnPlot, _chartPanel, _lblStats });

            InitDefaults();
            PlotHistory();
        }

        private void InitDefaults()
        {
            if (_service.LatestDate.HasValue && _service.TryGetSnapshot(_service.LatestDate.Value, out var snap))
            {
                var codes = snap.Rates.Keys.Where(k => k != "USD").OrderBy(k => k).ToArray();
                _cmbCurrency.Items.AddRange(codes);
                if (codes.Contains("ILS")) _cmbCurrency.SelectedItem = "ILS";
                else if (codes.Length > 0) _cmbCurrency.SelectedIndex = 0;
            }

            var dates = _service.AvailableDates;
            if (dates.Count > 0)
            {
                _dtFrom.Value = dates.Min();
                _dtTo.Value = dates.Max();
            }
        }

        private void PlotHistory()
        {
            var code = _cmbCurrency.SelectedItem?.ToString();
            if (string.IsNullOrWhiteSpace(code)) return;

            try
            {
                var result = _service.AnalyzeHistory(code, _dtFrom.Value, _dtTo.Value);
                _points = result.Points;
                _lblStats.Text =
                    $"عدد الأيام: {result.DaysCount} | أدنى: {result.MinRate:N4} | أعلى: {result.MaxRate:N4} | المتوسط: {result.AverageRate:N4}";
            }
            catch (Exception ex)
            {
                _points = new List<HistoryPoint>();
                _lblStats.Text = ex.Message;
            }

            _chartPanel.Invalidate();
        }

        private void ChartPanel_Paint(object? sender, PaintEventArgs e)
        {
            if (_points.Count == 0) return;

            var g = e.Graphics;
            int padLeft = 65, padRight = 30, padTop = 30, padBottom = 50;
            int w = Math.Max(10, _chartPanel.Width - padLeft - padRight);
            int h = Math.Max(10, _chartPanel.Height - padTop - padBottom);

            decimal min = _points.Min(p => p.Rate);
            decimal max = _points.Max(p => p.Rate);
            if (min == max) { min -= 0.01m; max += 0.01m; }

            using (var axisPen = new Pen(Color.Gray, 1))
            {
                g.DrawLine(axisPen, padLeft, padTop, padLeft, padTop + h);
                g.DrawLine(axisPen, padLeft, padTop + h, padLeft + w, padTop + h);
            }

            var coords = new List<PointF>();
            for (int i = 0; i < _points.Count; i++)
            {
                float x = _points.Count == 1
                    ? padLeft + w / 2f
                    : padLeft + (i * (w / (float)(_points.Count - 1)));
                float ratio = (float)((_points[i].Rate - min) / (max - min));
                float y = padTop + h - (ratio * h);
                coords.Add(new PointF(x, y));

                var label = _points[i].Date.ToString("dd-MM", CultureInfo.InvariantCulture);
                g.DrawString(label, Font, Brushes.Black, x - 18, padTop + h + 8);
            }

            var accent = Color.FromArgb(30, 111, 168);
            using (var linePen = new Pen(accent, 3))
            using (var dotBrush = new SolidBrush(accent))
            {
                if (coords.Count > 1)
                    g.DrawLines(linePen, coords.ToArray());

                foreach (var pt in coords)
                    g.FillEllipse(dotBrush, pt.X - 4, pt.Y - 4, 8, 8);
            }

            g.DrawString(max.ToString("N4"), Font, Brushes.DimGray, 5, padTop - 6);
            g.DrawString(min.ToString("N4"), Font, Brushes.DimGray, 5, padTop + h - 10);
        }
    }
}