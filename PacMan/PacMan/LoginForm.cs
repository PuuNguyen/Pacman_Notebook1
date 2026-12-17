using System;
using System.Drawing;
using System.Windows.Forms;
using LiteDB;
using PacMan.Core;

namespace WinFormsApp1
{
    internal sealed class LoginForm : Form
    {
        private readonly TextBox usernameTextBox = new();
        private readonly TextBox passwordTextBox = new();
        private readonly Label messageLabel = new();
        private bool creatingAccount;

        public LoginForm()
        {
            Text = "PAC-MAN ARCADE | TÀI KHOẢN";
            ClientSize = new Size(440, 380);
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
                Location = new Point(50, 30)
            };
            var subtitle = new Label
            {
                Text = "DEVELOPMENT MODE",
                Font = new Font("Consolas", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(170, 190, 220),
                AutoSize = true,
                Location = new Point(54, 72)
            };
            Controls.Add(title);
            Controls.Add(subtitle);
            AddField("TÊN TÀI KHOẢN", usernameTextBox, 120);
            AddField("MẬT KHẨU", passwordTextBox, 190);
            passwordTextBox.UseSystemPasswordChar = true;

            messageLabel.Location = new Point(54, 255);
            messageLabel.Size = new Size(332, 42);
            messageLabel.ForeColor = Color.FromArgb(255, 170, 110);
            messageLabel.Font = new Font("Consolas", 8, FontStyle.Bold);
            Controls.Add(messageLabel);

            var submitButton = MakeButton("ĐĂNG NHẬP", 54, 310, 156);
            submitButton.Click += (sender, args) =>
            {
                SoundManager.PlayClick();
                Submit();
            };
            var modeButton = MakeButton("TẠO TÀI KHOẢN", 220, 310, 166);
            modeButton.Click += (sender, args) =>
            {
                SoundManager.PlayClick();
                creatingAccount = !creatingAccount;
                submitButton.Text = creatingAccount ? "TẠO TÀI KHOẢN" : "ĐĂNG NHẬP";
                modeButton.Text = creatingAccount ? "ĐĂNG NHẬP" : "TẠO TÀI KHOẢN";
                subtitle.Text = creatingAccount ? "TẠO TÀI KHOẢN CỤC BỘ MỚI" : "ĐĂNG NHẬP TÀI KHOẢN CỤC BỘ";
                messageLabel.Text = creatingAccount ? "Mật khẩu tối thiểu 8 ký tự." : string.Empty;
            };
            Controls.Add(submitButton);
            Controls.Add(modeButton);
            AcceptButton = submitButton;
        }

        private void AddField(string labelText, TextBox textBox, int top)
        {
            Controls.Add(new Label
            {
                Text = labelText,
                Location = new Point(54, top),
                AutoSize = true,
                ForeColor = Color.FromArgb(119, 181, 255),
                Font = new Font("Consolas", 8, FontStyle.Bold)
            });
            textBox.Location = new Point(54, top + 22);
            textBox.Size = new Size(332, 30);
            textBox.Font = new Font("Consolas", 11, FontStyle.Regular);
            Controls.Add(textBox);
        }

        private Button MakeButton(string text, int left, int top, int width) => new()
        {
            Text = text,
            Location = new Point(left, top),
            Size = new Size(width, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(39, 97, 219),
            ForeColor = Color.White,
            Font = new Font("Consolas", 8, FontStyle.Bold),
            Cursor = Cursors.Hand
        };

        private void Submit()
        {
            try
            {
                string username = usernameTextBox.Text.Trim();
                if (creatingAccount)
                    AccountStore.Register(username, passwordTextBox.Text);
                else if (!AccountStore.Authenticate(username, passwordTextBox.Text))
                {
                    messageLabel.Text = "Tên tài khoản hoặc mật khẩu không đúng.";
                    return;
                }

                SoundManager.PlayConfirm();
                using (var browser = new MapBrowserForm(username))
                {
                    Hide();
                    browser.ShowDialog(this);
                    Show();
                }
                passwordTextBox.Clear();
                messageLabel.Text = string.Empty;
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
