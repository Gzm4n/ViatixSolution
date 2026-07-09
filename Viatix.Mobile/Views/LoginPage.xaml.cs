using System;
using Microsoft.Maui.Controls;

namespace Viatix.Mobile.Views
{
    public partial class LoginPage : ContentPage
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            string email = EmailEntry.Text?.Trim() ?? "";
            string password = PasswordEntry.Text ?? "";

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                await DisplayAlert("Datos incompletos", "Por favor ingresa tu correo y contraseña.", "Aceptar");
                return;
            }

            LoadingIndicator.IsRunning = true;

            bool success = await App.ApiService.LoginAsync(email, password);

            LoadingIndicator.IsRunning = false;

            if (success)
            {
                // Habilitar menú lateral y navegar a la lista de viajes
                Shell.Current.FlyoutBehavior = FlyoutBehavior.Flyout;
                await Shell.Current.GoToAsync("//TripsPage");
            }
            else
            {
                await DisplayAlert("Error", $"No se pudo ingresar. Detalles: {App.ApiService.LastErrorMessage}", "Aceptar");
            }
        }

        private async void OnRegisterClicked(object sender, EventArgs e)
        {
            string name = await DisplayPromptAsync("Registro", "Ingresa tu nombre completo:", "Registrar", "Cancelar", "Ej. Sarah Miller");
            if (string.IsNullOrEmpty(name)) return;

            string email = await DisplayPromptAsync("Registro", "Ingresa tu correo electrónico:", "Registrar", "Cancelar", "Ej. sarah@example.com", keyboard: Keyboard.Email);
            if (string.IsNullOrEmpty(email)) return;

            string password = await DisplayPromptAsync("Registro", "Ingresa una contraseña:", "Registrar", "Cancelar");
            if (string.IsNullOrEmpty(password)) return;

            LoadingIndicator.IsRunning = true;
            bool success = await App.ApiService.RegisterAsync(name, email, password);
            LoadingIndicator.IsRunning = false;

            if (success)
            {
                await DisplayAlert("Éxito", "Usuario registrado. Ya puedes iniciar sesión.", "Aceptar");
            }
            else
            {
                await DisplayAlert("Error", $"No se pudo registrar el usuario. Detalles: {App.ApiService.LastErrorMessage}", "Aceptar");
            }
        }
    }
}
