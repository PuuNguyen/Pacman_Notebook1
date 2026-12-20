using System;
using System.Drawing;
using System.Windows.Forms;
using LiteDB;
using PacMan.Core;

namespace WinFormsApp1
{
    internal sealed class LoginForm : Form
    {
        private enum AuthMode
        {
            Login,
            Register,
            ResetPassword
        }

        private static readonly Color WarningColor = Color.FromArgb(255, 170, 110);

        private readonly TextBox usernameTextBox = new();
        private readonly TextBox passwordTextBox = new();
        private readonly TextBox confirmPasswordTextBox = new();
        private readonly Label subtitle;
        private readonly Label passwordLabel;
        private readonly Label confirmPasswordLabel;
        private readonly Label messageLabel = new();
        private readonly Button submitButton;
        private readonly Button modeButton;
        private readonly Button forgotButton;
        private AuthMode authMode = AuthMode.Login;

        public LoginForm()
        {
            Text = "PAC-MAN ARCADE | TÀI KHOẢN";
            ClientSize = new Size(440, 420);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(5, 7, 16);
            ForeColor = Color.White;

            var title = new Label
            {
                Text = "PAC-MAN ARCADE",
                Font = new Font("Consolas", 20, FontStyle.Bold),
                ForeColor = Color.FromArgb(91, 151, 255),
                AutoSize = true,
                Location = new Point(50, 24)
            };
            subtitle = new Label
            {
                Text = "DEVELOPMENT MODE",
                Font = new Font("Consolas", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(170, 190, 220),
                AutoSize = true,
                Location = new Point(54, 66)
            };
            Controls.Add(title);
            Controls.Add(subtitle);
            AddField("TÊN TÀI KHOẢN", usernameTextBox, 108);
            passwordLabel = AddField("MẬT KHẨU", passwordTextBox, 174);
            passwordTextBox.UseSystemPasswordChar = true;
            confirmPasswordLabel = AddField("XÁC NHẬN MẬT KHẨU", confirmPasswordTextBox, 240);
            confirmPasswordTextBox.UseSystemPasswordChar = true;

            messageLabel.Location = new Point(54, 238);
            messageLabel.Size = new Size(332, 42);
            messageLabel.ForeColor = WarningColor;
            messageLabel.Font = new Font("Consolas", 8, FontStyle.Bold);
            Controls.Add(messageLabel);

            submitButton = MakeButton("ĐĂNG NHẬP", 54, 288, 156);
            submitButton.Click += (sender, args) =>
            {
                SoundManager.PlayClick();
                Submit();
            };
            modeButton = MakeButton("TẠO TÀI KHOẢN", 220, 288, 166);
            modeButton.Click += (sender, args) =>
            {
                if (authMode == AuthMode.ResetPassword)
                {
                    SoundManager.PlayBack();
                    ApplyMode(AuthMode.Login);
                }
                else
                {
                    SoundManager.PlayClick();
                    ApplyMode(authMode == AuthMode.Login ? AuthMode.Register : AuthMode.Login);
                }
            };
            forgotButton = MakeButton("QUÊN MẬT KHẨU?", 54, 344, 332);
            forgotButton.Height = 38;
            forgotButton.Click += (sender, args) =>
            {
                SoundManager.PlayClick();
                ApplyMode(AuthMode.ResetPassword, "Nhập tên tài khoản và mật khẩu mới (tối thiểu 8 ký tự).");
            };
            Controls.Add(submitButton);
            Controls.Add(modeButton);
            Controls.Add(forgotButton);
            AcceptButton = submitButton;
            ApplyMode(AuthMode.Login);
        }

        private Label AddField(string labelText, TextBox textBox, int top)
        {
            var label = new Label
            {
                Text = labelText,
                Location = new Point(54, top),
                AutoSize = true,
                ForeColor = Color.FromArgb(119, 181, 255),
                Font = new Font("Consolas", 8, FontStyle.Bold)
            };
            Controls.Add(label);
            textBox.Location = new Point(54, top + 22);
            textBox.Size = new Size(332, 30);
            textBox.Font = new Font("Consolas", 11, FontStyle.Regular);
            Controls.Add(textBox);
            return label;
        }

        private void ApplyMode(AuthMode mode, string? statusMessage = null, bool isSuccess = false)
        {
            authMode = mode;
            bool isReset = mode == AuthMode.ResetPassword;

            subtitle.Text = mode switch
            {
                AuthMode.Register => "TẠO TÀI KHOẢN CỤC BỘ MỚI",
                AuthMode.ResetPassword => "ĐẶT LẠI MẬT KHẨU CỤC BỘ",
                _ => "ĐĂNG NHẬP TÀI KHOẢN CỤC BỘ"
            };
            passwordLabel.Text = isReset ? "MẬT KHẨU MỚI" : "MẬT KHẨU";
            confirmPasswordLabel.Visible = isReset;
            confirmPasswordTextBox.Visible = isReset;

            submitButton.Text = mode switch
            {
                AuthMode.Register => "TẠO TÀI KHOẢN",
                AuthMode.ResetPassword => "ĐỔI MẬT KHẨU",
                _ => "ĐĂNG NHẬP"
            };
            modeButton.Text = mode switch
            {
                AuthMode.Register => "ĐĂNG NHẬP",
                AuthMode.ResetPassword => "QUAY LẠI",
                _ => "TẠO TÀI KHOẢN"
            };
            forgotButton.Visible = !isReset;

            int buttonY = isReset ? 352 : 288;
            submitButton.Top = buttonY;
            modeButton.Top = buttonY;
            messageLabel.Location = new Point(54, isReset ? 302 : 238);
            messageLabel.ForeColor = isSuccess ? Color.LightGreen : WarningColor;
            messageLabel.Text = statusMessage ?? (mode == AuthMode.Register ? "Mật khẩu tối thiểu 8 ký tự." : string.Empty);

            passwordTextBox.Clear();
            confirmPasswordTextBox.Clear();
        }

        private Button MakeButton(string text, int left, int top, int width)
        {
            var button = new Button
            {
                Text = text,
                Location = new Point(left, top),
                Size = new Size(width, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(18, 30, 68),
                ForeColor = Color.FromArgb(150, 195, 255),
                Font = new Font("Consolas", 8, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(55, 95, 190);
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(28, 46, 102);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(39, 68, 145);
            return button;
        }

        private void Submit()
        {
            try
            {
                messageLabel.ForeColor = WarningColor;
                string username = usernameTextBox.Text.Trim();

                if (authMode == AuthMode.ResetPassword)
                {
                    AccountStore.ResetPassword(username, passwordTextBox.Text, confirmPasswordTextBox.Text);
                    SoundManager.PlayConfirm();
                    ApplyMode(AuthMode.Login, "Đặt lại mật khẩu thành công! Hãy đăng nhập lại.", isSuccess: true);
                    return;
                }

                if (authMode == AuthMode.Register)
                    AccountStore.Register(username, passwordTextBox.Text);
                else if (!AccountStore.Authenticate(username, passwordTextBox.Text))
                {
                    messageLabel.Text = "Tên tài khoản hoặc mật khẩu không đúng.";
                    return;
                }

                SoundManager.PlayConfirm();
                var browser = new MapBrowserForm(username);
                browser.FormClosed += (s, e) =>
                {
                    browser.Dispose();
                    if (!IsDisposed)
                    {
                        passwordTextBox.Clear();
                        messageLabel.Text = string.Empty;
                        Show();
                        Activate();
                    }
                };
                Hide();
                browser.Show();
            }
            catch (LiteException exception)
            {
                messageLabel.Text = "Lỗi cơ sở dữ liệu LiteDB: " + exception.Message;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is IOException ||
                                             exception is UnauthorizedAccessException || exception is FormatException)
            {
                messageLabel.Text = exception.Message;
            }
        }
    }
}
