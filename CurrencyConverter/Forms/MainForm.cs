using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CurrencyConverter.Services;

namespace CurrencyConverter.Forms
{
    public sealed class MainForm : Form
    {
        private readonly IExchangeRateService _service;
        private readonly Panel _sidebar = new Panel();
        private readonly Panel _contentPanel = new Panel();
        private bool _sidebarExpanded = true;

        public MainForm(IExchangeRateService service)
        {
            _service = service;

            Text = "Currency Converter Application";
            Size = new Size(1100, 680);
            StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            BuildLayout();
            LoadInitialData();
            ShowHomeView();
        }

        private void BuildLayout()
        {
            _sidebar.Dock = DockStyle.Right;
            _sidebar.Width = 230;
            _sidebar.BackColor = Color.FromArgb(24, 39, 58);

            _contentPanel.Dock = DockStyle.Fill;
            _contentPanel.BackColor = Color.FromArgb(245, 247, 250);

            var btnToggle = CreateNavButton("القائمة", (s, e) => ToggleSidebar());
            btnToggle.BackColor = Color.FromArgb(16, 26, 40);

            var btnHome = CreateNavButton("الرئيسية", (s, e) => ShowHomeView());
            var btnRates = CreateNavButton("أسعار العملات", (s, e) => OpenChildForm(new RatesForm(_service)));
            var btnConvert = CreateNavButton("تحويل العملات", (s, e) => OpenConverter(null, null));
            var btnFavorites = CreateNavButton("المفضلة", (s, e) => OpenFavorites());
            var btnHistory = CreateNavButton("التحليل التاريخي", (s, e) => OpenChildForm(new HistoryForm(_service)));
            var btnLogout = CreateNavButton("تسجيل الخروج", (s, e) => Logout());

            var navStack = new Panel { Dock = DockStyle.Fill };
            btnLogout.Dock = DockStyle.Bottom;
            btnHistory.Dock = DockStyle.Top;
            btnFavorites.Dock = DockStyle.Top;
            btnConvert.Dock = DockStyle.Top;
            btnRates.Dock = DockStyle.Top;
            btnHome.Dock = DockStyle.Top;

            navStack.Controls.AddRange(new Control[] { btnHistory, btnFavorites, btnConvert, btnRates, btnHome, btnLogout });
            btnToggle.Dock = DockStyle.Top;

            _sidebar.Controls.Add(navStack);
            _sidebar.Controls.Add(btnToggle);

            Controls.Add(_contentPanel);
            Controls.Add(_sidebar);
        }

        private Button CreateNavButton(string text, EventHandler onClick)
        {
            var btn = new Button
            {
                Text = text,
                Height = 50,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(24, 39, 58),
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 18, 0),
                Font = new Font("Tahoma", 10, FontStyle.Bold)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += onClick;
            return btn;
        }

        private void ToggleSidebar()
        {
            _sidebarExpanded = !_sidebarExpanded;
            _sidebar.Width = _sidebarExpanded ? 230 : 65;
        }

        private void LoadInitialData()
        {
            var dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            _service.LoadDirectory(dataDir, out List<string> errors);
            if (errors.Count > 0)
            {
                MessageBox.Show(string.Join(Environment.NewLine, errors), "تنبيه تحميل البيانات",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenChildForm(Form child)
        {
            _contentPanel.Controls.Clear();
            child.TopLevel = false;
            child.FormBorderStyle = FormBorderStyle.None;
            child.Dock = DockStyle.Fill;
            child.RightToLeft = RightToLeft.Yes;
            _contentPanel.Controls.Add(child);
            child.Show();
        }

        private void ShowHomeView()
        {
            _contentPanel.Controls.Clear();
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(40) };

            var lblTitle = new Label
            {
                Text = "مرحباً بك في نظام تحويل العملات",
                Font = new Font("Tahoma", 20, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(40, 40)
            };

            var lblDesc = new Label
            {
                Text = "إدارة أسعار الصرف وتحويل العملات وحفظ المفضلة مؤقتاً وتحليلها تاريخياً مقابل الدولار الأمريكي.",
                Font = new Font("Tahoma", 12),
                ForeColor = Color.DimGray,
                AutoSize = true,
                Location = new Point(40, 95)
            };

            panel.Controls.AddRange(new Control[] { lblTitle, lblDesc });
            _contentPanel.Controls.Add(panel);
        }

        private void OpenConverter(string fromCurrency, string toCurrency)
        {
            var form = new ConverterForm(_service, (from, to) =>
            {
                _service.AddFavorite(from, to);
                MessageBox.Show("تمت إضافة الزوج إلى المفضلة.", "المفضلة", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });

            if (!string.IsNullOrWhiteSpace(fromCurrency) && !string.IsNullOrWhiteSpace(toCurrency))
                form.SetPair(fromCurrency, toCurrency);

            OpenChildForm(form);
        }

        private void OpenFavorites()
        {
            var form = new FavoritesForm(_service, (from, to) => OpenConverter(from, to));
            OpenChildForm(form);
        }

        private void Logout()
        {
            _service.ClearFavorites();
            Hide();
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() == DialogResult.OK && login.IsAuthenticated)
                {
                    ShowHomeView();
                    Show();
                }
                else
                {
                    Close();
                }
            }
        }
    }
}