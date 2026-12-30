using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CurrencyConverter.Services;

namespace CurrencyConverter.Forms
{
    public sealed class FavoritesForm : Form
    {
        private readonly IExchangeRateService _service;
        private readonly Action<string, string> _onUsePair;
        private readonly DataGridView _grid = new DataGridView();

        public FavoritesForm(IExchangeRateService service, Action<string, string> onUsePair)
        {
            _service = service;
            _onUsePair = onUsePair;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            var lblTitle = new Label
            {
                Text = "التحويلات المفضلة (مؤقتة خلال الجلسة)",
                Font = new Font("Tahoma", 15, FontStyle.Bold),
                Location = new Point(25, 20),
                AutoSize = true
            };

            var btnUse = new Button { Text = "استخدام الزوج", Location = new Point(25, 65), Size = new Size(135, 34) };
            btnUse.Click += (s, e) => UseSelectedPair();

            var btnDelete = new Button { Text = "حذف المحدد", Location = new Point(175, 65), Size = new Size(135, 34) };
            btnDelete.Click += (s, e) => DeleteSelectedPair();

            _grid.Location = new Point(25, 115);
            _grid.Size = new Size(520, 400);
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoGenerateColumns = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "من عملة", DataPropertyName = "FromCurrency", Width = 220 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "إلى عملة", DataPropertyName = "ToCurrency", Width = 220 });
            _grid.CellDoubleClick += Grid_CellDoubleClick;

            Controls.AddRange(new Control[] { lblTitle, btnUse, btnDelete, _grid });
            BindGrid();
        }

        private void BindGrid()
        {
            _grid.DataSource = null;
            _grid.DataSource = _service.Favorites
                .Select(f => new { f.FromCurrency, f.ToCurrency })
                .ToList();
        }

        private void UseSelectedPair()
        {
            if (_grid.CurrentRow == null) return;
            var from = _grid.CurrentRow.Cells[0].Value?.ToString();
            var to = _grid.CurrentRow.Cells[1].Value?.ToString();
            if (!string.IsNullOrWhiteSpace(from) && !string.IsNullOrWhiteSpace(to))
                _onUsePair?.Invoke(from, to);
        }

        private void DeleteSelectedPair()
        {
            if (_grid.CurrentRow == null) return;
            _service.RemoveFavoriteAt(_grid.CurrentRow.Index);
            BindGrid();
        }

        private void Grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            UseSelectedPair();
        }
    }
}