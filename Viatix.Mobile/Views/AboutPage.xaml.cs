using System;
using Microsoft.Maui.Controls;

namespace Viatix.Mobile.Views
{
    public partial class AboutPage : ContentPage
    {
        public AboutPage()
        {
            InitializeComponent();
        }

        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            await App.ApiService.LogoutAsync();

            // Deshabilitar menú lateral y regresar a login
            Shell.Current.FlyoutBehavior = FlyoutBehavior.Disabled;
            await Shell.Current.GoToAsync("//LoginPage");
        }
    }
}
