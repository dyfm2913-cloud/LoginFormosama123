using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using Common.Models;
using DatabaseManager;
using Security;
using Utilities;

namespace LoginForm
{
    public partial class LoginForm : Form
    {
        private DatabaseService _dbService;
        private TextBox _txtUsername;
        private TextBox _txtPassword;
        private Button _btnLogin;
        private Button _btnCancel;
        private LinkLabel _linkForgotPassword;
        private LinkLabel _linkRegister;
        private CheckBox _chkRememberMe;
        private Label _lblStatus;

        public LoginForm()
        {
            InitializeComponent();
            InitializeDatabase();
            ApplyModernStyling();
        }

        private void InitializeComponent()
        {
            // Form Settings
            this.Text = "نظام التسجيل - Login System";
            this.Size = new Size(400, 350);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            // Title Label
            var lblTitle = new Label
            {
                Text = "تسجيل الدخول",
                Font = new Font("Arial", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 123, 255),
                AutoSize = true,
                Location = new Point(150, 20)
            };

            // Username
            var lblUsername = new Label
            {
                Text = "اسم المستخدم:",
                Location = new Point(50, 80),
                AutoSize = true
            };

            _txtUsername = new TextBox
            {
                Location = new Point(150, 77),
                Size = new Size(200, 25),
                PlaceholderText = "أدخل اسم المستخدم"
            };

            // Password
            var lblPassword = new Label
            {
                Text = "كلمة المرور:",
                Location = new Point(50, 120),
                AutoSize = true
            };

            _txtPassword = new TextBox
            {
                Location = new Point(150, 117),
                Size = new Size(200, 25),
                UseSystemPasswordChar = true,
                PlaceholderText = "أدخل كلمة المرور"
            };

            // Remember Me
            _chkRememberMe = new CheckBox
            {
                Text = "تذكر بيانات الدخول",
                Location = new Point(150, 155),
                AutoSize = true
            };

            // Buttons
            _btnLogin = new Button
            {
                Text = "تسجيل الدخول",
                Location = new Point(150, 190),
                Size = new Size(100, 35),
                BackColor = Color.FromArgb(0, 123, 255),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            _btnCancel = new Button
            {
                Text = "إلغاء",
                Location = new Point(260, 190),
                Size = new Size(80, 35),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            // Links
            _linkForgotPassword = new LinkLabel
            {
                Text = "نسيت كلمة المرور؟",
                Location = new Point(150, 240),
                AutoSize = true
            };

            _linkRegister = new LinkLabel
            {
                Text = "إنشاء حساب جديد",
                Location = new Point(150, 265),
                AutoSize = true
            };

            // Status Label
            _lblStatus = new Label
            {
                Text = "",
                Location = new Point(50, 300),
                Size = new Size(300, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Red
            };

            // Add controls to form
            this.Controls.AddRange(new Control[]
            {
                lblTitle, lblUsername, _txtUsername, lblPassword, _txtPassword,
                _chkRememberMe, _btnLogin, _btnCancel, _linkForgotPassword,
                _linkRegister, _lblStatus
            });

            // Event handlers
            _btnLogin.Click += BtnLogin_Click;
            _btnCancel.Click += (s, e) => this.Close();
            _linkForgotPassword.LinkClicked += LinkForgotPassword_LinkClicked;
            _linkRegister.LinkClicked += LinkRegister_LinkClicked;
            _txtPassword.KeyPress += TxtPassword_KeyPress;

            this.AcceptButton = _btnLogin;
            this.CancelButton = _btnCancel;
        }

        private void ApplyModernStyling()
        {
            foreach (Control control in this.Controls)
            {
                if (control is Button button)
                {
                    button.FlatAppearance.BorderSize = 0;
                    button.Cursor = Cursors.Hand;
                    button.Font = new Font("Arial", 9, FontStyle.Regular);
                }
            }
        }

        private void InitializeDatabase()
        {
            try
            {
                var config = new DatabaseConfig();
                _dbService = new DatabaseService(config);
                _dbService.InitializeDatabase();
                UpdateStatus("تم الاتصال بقاعدة البيانات بنجاح", Color.Green);
            }
            catch (Exception ex)
            {
                UpdateStatus($"خطأ في الاتصال بقاعدة البيانات: {ex.Message}", Color.Red);
            }
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            PerformLogin();
        }

        private void PerformLogin()
        {
            string username = _txtUsername.Text.Trim();
            string password = _txtPassword.Text;

            // Validation
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                UpdateStatus("يرجى إدخال اسم المستخدم وكلمة المرور", Color.Red);
                return;
            }

            try
            {
                _btnLogin.Enabled = false;
                _btnLogin.Text = "جاري التسجيل...";
                UpdateStatus("جاري التحقق من البيانات...", Color.Blue);

                // Verify user credentials
                var user = VerifyUserCredentials(username, password);

                if (user != null)
                {
                    SessionManager.SaveSession(user.Username, user.Id);
                    UpdateStatus("تم تسجيل الدخول بنجاح!", Color.Green);

                    // Update last login date
                    UpdateLastLogin(user.Id);

                    // Open main form
                    OpenMainForm();
                }
                else
                {
                    UpdateStatus("اسم المستخدم أو كلمة المرور غير صحيحة", Color.Red);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"Login error for user {username}", ex);
                UpdateStatus($"خطأ في النظام: {ex.Message}", Color.Red);
            }
            finally
            {
                _btnLogin.Enabled = true;
                _btnLogin.Text = "تسجيل الدخول";
            }
        }

        private Common.Models.User VerifyUserCredentials(string username, string password)
        {
            string query = @"
                SELECT Id, Username, PasswordHash, Email, FirstName, LastName, IsActive 
                FROM Users 
                WHERE Username = @Username AND IsActive = 1";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@Username", username)
            };

            var dataTable = _dbService.ExecuteQuery(query, parameters);

            if (dataTable.Rows.Count > 0)
            {
                var row = dataTable.Rows[0];
                string storedHash = row["PasswordHash"].ToString();

                if (SecurityManager.VerifyPassword(password, storedHash))
                {
                    return new Common.Models.User
                    {
                        Id = Convert.ToInt32(row["Id"]),
                        Username = row["Username"].ToString(),
                        Email = row["Email"]?.ToString(),
                        FirstName = row["FirstName"]?.ToString(),
                        LastName = row["LastName"]?.ToString()
                    };
                }
            }

            return null;
        }

        private void UpdateLastLogin(int userId)
        {
            string query = "UPDATE Users SET LastLoginDate = GETDATE() WHERE Id = @UserId";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", userId)
            };

            _dbService.ExecuteNonQuery(query, parameters);
        }

        private void OpenMainForm()
        {
            this.Hide();
            var mainForm = new MainForm();
            mainForm.FormClosed += (s, e) => this.Close();
            mainForm.Show();
        }

        private void TxtPassword_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true;
                _btnLogin.PerformClick();
            }
        }

        private void LinkForgotPassword_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            MessageBox.Show("سيتم إرسال رابط إعادة تعيين كلمة المرور إلى بريدك الإلكتروني المسجل.", 
                          "استعادة كلمة المرور", 
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LinkRegister_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            var registerForm = new RegisterForm();
            registerForm.ShowDialog();
        }

        private void UpdateStatus(string message, Color color)
        {
            _lblStatus.Text = message;
            _lblStatus.ForeColor = color;
        }
    }

    public class MainForm : Form
    {
        public MainForm()
        {
            this.Text = "النظام الرئيسي - Main Application";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterScreen;

            var welcomeLabel = new Label
            {
                Text = $"مرحباً بك، {SessionManager.CurrentUser}!",
                Font = new Font("Arial", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 123, 255),
                AutoSize = true,
                Location = new Point(50, 50)
            };

            var logoutButton = new Button
            {
                Text = "تسجيل الخروج",
                Location = new Point(650, 20),
                Size = new Size(100, 30),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            logoutButton.Click += (s, e) =>
            {
                SessionManager.ClearSession();
                this.Close();
            };

            this.Controls.Add(welcomeLabel);
            this.Controls.Add(logoutButton);
        }
    }

    public class RegisterForm : Form
    {
        public RegisterForm()
        {
            this.Text = "إنشاء حساب جديد";
            this.Size = new Size(400, 400);
            this.StartPosition = FormStartPosition.CenterScreen;

            var lblTitle = new Label
            {
                Text = "إنشاء حساب جديد",
                Font = new Font("Arial", 14, FontStyle.Bold),
                Location = new Point(120, 20),
                AutoSize = true
            };

            this.Controls.Add(lblTitle);
        }
    }
}