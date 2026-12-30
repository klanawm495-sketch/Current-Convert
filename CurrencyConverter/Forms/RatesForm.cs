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
    public sealed class RatesForm : Form
    {
        private readonly IExchangeRateService _service;
        private readonly ComboBox _cmbDates = new ComboBox();
        private readonly DataGridView _grid = new DataGridView();
        private readonly Label _lblCount = new Label();
        private readonly Button _btnImport = new Button();

        public RatesForm(IExchangeRateService service)
        {
            _service = service;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            var lblTitle = new Label
            {
                Text = "أسعار العملات اليومية",
                Font = new Font("Tahoma", 16, FontStyle.Bold),
                Location = new Point(25, 20),
                AutoSize = true
            };

            var lblDate = new Label { Text = "التاريخ", Location = new Point(25, 72), AutoSize = true };
            _cmbDates.Location = new Point(95, 68);
            _cmbDates.Width = 170;
            _cmbDates.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbDates.Format += (s, e) =>
            {
                if (e.ListItem is DateTime dt)
                    e.Value = dt.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
            };
            _cmbDates.SelectedIndexChanged += (s, e) => BindSelectedDate();

            _btnImport.Text = "استيراد JSON";
            _btnImport.Location = new Point(285, 65);
            _btnImport.Size = new Size(130, 34);
            _btnImport.Click += BtnImport_Click;

            _lblCount.Location = new Point(435, 72);
            _lblCount.AutoSize = true;
            _lblCount.Font = new Font("Tahoma", 10, FontStyle.Bold);

            _grid.Location = new Point(25, 118);
            _grid.Size = new Size(760, 440);
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoGenerateColumns = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "الرمز", DataPropertyName = "Code", Width = 140 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "العملة", DataPropertyName = "Name", Width = 320 });
            var rateCol = new DataGridViewTextBoxColumn
            {
                HeaderText = "لكل دولار",
                DataPropertyName = "RatePerUsd",
                Width = 220,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N4" }
            };
            _grid.Columns.Add(rateCol);

            Controls.AddRange(new Control[] { lblTitle, lblDate, _cmbDates, _btnImport, _lblCount, _grid });
            RefreshDates(null);
        }

        private void RefreshDates(DateTime? selectDate)
        {
            var dates = _service.AvailableDates.ToList();
            _cmbDates.DataSource = null;
            _cmbDates.DataSource = dates;

            if (dates.Count == 0)
            {
                _grid.DataSource = null;
                _lblCount.Text = "عدد العملات: 0";
                return;
            }

            if (selectDate.HasValue && dates.Contains(selectDate.Value.Date))
                _cmbDates.SelectedItem = selectDate.Value.Date;
            else
                _cmbDates.SelectedIndex = 0;

            BindSelectedDate();
        }

        private void BindSelectedDate()
        {
            if (!(_cmbDates.SelectedItem is DateTime selectedDate)) return;

            if (!_service.TryGetSnapshot(selectedDate, out var snapshot))
            {
                _grid.DataSource = null;
                _lblCount.Text = "لا توجد أسعار لهذا التاريخ.";
                return;
            }

            var rows = snapshot.Rates
                .OrderBy(r => r.Key == "USD" ? 0 : 1)
                .ThenBy(r => r.Key)
                .Select(r => new CurrencyRowView
                {
                    Code = r.Key,
                    Name = CurrencyCatalog.GetArabicName(r.Key),
                    RatePerUsd = r.Value
                })
                .ToList();

            _grid.DataSource = rows;
            _lblCount.Text = $"عدد العملات: {rows.Count}";
        }

        private void BtnImport_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = "JSON files (*.json)|*.json";
                dialog.Multiselect = true;

                if (dialog.ShowDialog() != DialogResult.OK) return;

                _service.ImportFiles(dialog.FileNames, out int imported, out List<string> errors);
                RefreshDates(_service.LatestDate);

                string msg = $"تم استيراد {imported} ملف بنجاح.";
                if (errors.Count > 0)
                    msg += Environment.NewLine + string.Join(Environment.NewLine, errors);

                MessageBox.Show(msg, "نتيجة الاستيراد", MessageBoxButtons.OK,
                    errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
        }
    }
}