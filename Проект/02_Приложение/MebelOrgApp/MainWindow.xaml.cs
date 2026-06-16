using System.Windows;
using MebelOrgApp.Pages;
using MebelOrgApp.Session;

namespace MebelOrgApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            MainFrame.Navigated += (s, e) => UpdateHeader();
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new LoginPage());
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
                MainFrame.GoBack();
        }

        public void NavigateTo(System.Windows.Controls.Page page)
        {
            MainFrame.Navigate(page);
        }

        private void UpdateHeader()
        {
            BackButton.IsEnabled = MainFrame.CanGoBack;
            UserInfoText.Text = AppSession.IsGuest
                ? "Гость"
                : $"{AppSession.CurrentUser.FullName} ({AppSession.CurrentUser.RoleName})";
        }
    }
}
