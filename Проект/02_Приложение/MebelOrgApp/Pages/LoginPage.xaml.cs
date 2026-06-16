using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using MebelOrgApp.Data;
using MebelOrgApp.Models;
using MebelOrgApp.Session;

namespace MebelOrgApp.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Заполните логин и пароль.", "Проверка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                const string sql = @"
                    SELECT u.UserId, u.FullName, u.Login, u.Password, u.RoleId, r.RoleName
                    FROM Users u
                    JOIN Roles r ON r.RoleId = u.RoleId
                    WHERE u.Login = @login AND u.Password = @password";

                var parameters = new Dictionary<string, object>
                {
                    { "@login", login },
                    { "@password", password }
                };

                DataTable result = DbHelper.ExecuteQuery(sql, parameters);

                if (result.Rows.Count == 0)
                {
                    MessageBox.Show("Неверный логин или пароль.", "Ошибка входа",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DataRow row = result.Rows[0];
                var user = new User
                {
                    UserId = (int)row["UserId"],
                    FullName = (string)row["FullName"],
                    Login = (string)row["Login"],
                    Password = (string)row["Password"],
                    RoleId = (int)row["RoleId"],
                    RoleName = (string)row["RoleName"]
                };

                AppSession.CurrentUser = user;
                NavigationService.Navigate(new HomePage());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось подключиться к базе данных. Проверьте параметры подключения в App.config.\n\n" + ex.Message,
                    "Ошибка подключения",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            AppSession.LogOut();
            NavigationService.Navigate(new HomePage());
        }
    }
}
