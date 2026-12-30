using System;
using System.Drawing;
using System.Windows.Forms;

namespace CurrencyConverter.Forms
{
    public sealed class LoginForm : Form
    {
        private readonly TextBox _txtUsername = new TextBox();
        private readonly TextBox _txtPassword = new TextBox();
        private readonly Button _btnLogin = new Button();

        public bool IsAuthenticated { get; private set; }

        public LoginForm()
        {
            Text = "Currency Converter Application - تسجيل الدخول";
            Size = new Size(420, 260);
            StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var lblTitle = new Label
            {
                Text = "نظام تحويل العملات",
                Font = new Font("Tahoma", 14, FontStyle.Bold),
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 50,
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblUser = new Label { Text = "اسم المستخدم", Location = new Point(260, 75), AutoSize = true };
            _txtUsername.Location = new Point(50, 72);
            _txtUsername.Size = new Size(195, 28);
            _txtUsername.Text = "Admin";

            var lblPass = new Label { Text = "كلمة المرور", Location = new Point(260, 118), AutoSize = true };
            _txtPassword.Location = new Point(50, 115);
            _txtPassword.Size = new Size(195, 28);
            _txtPassword.UseSystemPasswordChar = true;

            _btnLogin.Text = "تسجيل الدخول";
            _btnLogin.Location = new Point(50, 165);
            _btnLogin.Size = new Size(295, 38);
            _btnLogin.BackColor = Color.FromArgb(30, 111, 168);
            _btnLogin.ForeColor = Color.White;
            _btnLogin.FlatStyle = FlatStyle.Flat;
            _btnLogin.Click += BtnLogin_Click;

            AcceptButton = _btnLogin;
            Controls.AddRange(new Control[] { lblTitle, lblUser, _txtUsername, lblPass, _txtPassword, _btnLogin });
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            if (_txtUsername.Text.Trim() == "Admin" && _txtPassword.Text == "123")
            {
                IsAuthenticated = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show("اسم المستخدم أو كلمة المرور غير صحيحة.", "فشل الدخول",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtPassword.Clear();
                _txtPassword.Focus();
            }
        }
    }
}
