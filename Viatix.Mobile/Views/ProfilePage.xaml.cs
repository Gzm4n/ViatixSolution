using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Viatix.Core.Entities;

namespace Viatix.Mobile.Views
{
    public partial class ProfilePage : ContentPage
    {
        private bool _isInitialized = false;

        public ProfilePage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            
            // Cargar datos del perfil del servicio API
            var name = App.ApiService.LoggedInUserName ?? "Usuario";
            NameLabel.Text = name;
            EmailLabel.Text = App.ApiService.LoggedInUserEmail ?? "sin-correo@example.com";
            RoleLabel.Text = name.ToLower() == "eduardo" ? "ADMIN" : "TRAVELER";
            AvatarLabel.Text = name.Length > 0 ? name.Substring(0, 1).ToUpper() : "U";

            // Cargar divisa de preferencia guardada
            string prefCurrency = Preferences.Default.Get("selectedCurrency", "USD");
            _isInitialized = false;
            PrefCurrencyPicker.SelectedItem = prefCurrency;
            _isInitialized = true;

            await LoadActivityStatsAsync();
        }

        private async Task LoadActivityStatsAsync()
        {
            try
            {
                // Cargar estadísticas
                var trips = await App.ApiService.GetListAsync<Trip>("trips") ?? new System.Collections.Generic.List<Trip>();
                TripCountLabel.Text = trips.Count.ToString();

                var expenses = await App.ApiService.GetListAsync<Expense>("expenses") ?? new System.Collections.Generic.List<Expense>();
                
                var userName = App.ApiService.LoggedInUserName;
                var userExpenses = expenses.Where(e => e.PaidBy == userName).ToList();
                
                ExpenseCountLabel.Text = userExpenses.Count.ToString();
                
                // Mostrar total gastado en USD (puedes añadir tasa de cambio aquí si lo deseas, o mantener en USD como la web)
                decimal total = userExpenses.Sum(e => e.Amount);
                TotalSpentLabel.Text = $"${total:N2}";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar estadísticas de perfil: {ex.Message}");
            }
        }

        private void OnPrefCurrencyChanged(object sender, EventArgs e)
        {
            if (!_isInitialized) return;

            string selected = PrefCurrencyPicker.SelectedItem as string ?? "USD";
            Preferences.Default.Set("selectedCurrency", selected);
            
            // Notificar al usuario que se guardó
            DisplayAlert("Preferencias", $"Divisa de preferencia guardada: {selected}", "Aceptar");
        }
    }
}
