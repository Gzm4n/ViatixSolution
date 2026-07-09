using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Viatix.Core.Entities;

namespace Viatix.Mobile.Views
{
    public partial class TripsPage : ContentPage
    {
        public ObservableCollection<Trip> Trips { get; } = new ObservableCollection<Trip>();

        public TripsPage()
        {
            InitializeComponent();
            TripsCollectionView.ItemsSource = Trips;

            // Escuchar alertas en tiempo real de SignalR
            App.ApiService.OnNotificationReceived += ShowRealtimeNotification;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadTripsAsync();
        }

        private List<Trip> _allTrips = new();
        private bool _showActive = true;

        private async Task LoadTripsAsync()
        {
            TripsRefreshView.IsRefreshing = true;
            _allTrips = await App.ApiService.GetListAsync<Trip>("trips") ?? new List<Trip>();
            
            ApplyFilter();
            TripsRefreshView.IsRefreshing = false;
        }

        private void ApplyFilter()
        {
            Trips.Clear();
            var today = DateTime.Today;
            var filtered = _allTrips.Where(t => _showActive ? t.EndDate >= today : t.EndDate < today);
            foreach (var trip in filtered)
            {
                Trips.Add(trip);
            }

            // Actualizar apariencia de los botones de filtro
            if (_showActive)
            {
                BtnActiveFilter.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnActiveFilter.TextColor = Colors.White;
                BtnPastFilter.BackgroundColor = Color.FromArgb("#F1F5F9");
                BtnPastFilter.TextColor = Color.FromArgb("#475569");
            }
            else
            {
                BtnActiveFilter.BackgroundColor = Color.FromArgb("#F1F5F9");
                BtnActiveFilter.TextColor = Color.FromArgb("#475569");
                BtnPastFilter.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnPastFilter.TextColor = Colors.White;
            }
        }

        private void OnFilterActiveClicked(object sender, EventArgs e)
        {
            _showActive = true;
            ApplyFilter();
        }

        private void OnFilterPastClicked(object sender, EventArgs e)
        {
            _showActive = false;
            ApplyFilter();
        }

        private async void OnRefreshTrips(object sender, EventArgs e)
        {
            await LoadTripsAsync();
        }

        private async void OnViewDetailsClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            var trip = btn.CommandParameter as Trip;
            if (trip != null)
            {
                await Shell.Current.GoToAsync($"{nameof(TripDetailPage)}?TripId={trip.Id}");
            }
        }

        private async void OnEditTripClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            var trip = btn.CommandParameter as Trip;
            if (trip != null)
            {
                await Shell.Current.GoToAsync($"{nameof(EditTripPage)}?TripId={trip.Id}");
            }
        }

        private async void OnDeleteTripClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            var trip = btn.CommandParameter as Trip;
            if (trip == null) return;

            bool confirm = await DisplayAlert("Confirmar", $"¿Estás seguro de eliminar el viaje a '{trip.Destination}'?", "Sí, Eliminar", "Cancelar");
            if (!confirm) return;

            bool success = await App.ApiService.DeleteAsync("trips", trip.Id);
            if (success)
            {
                await DisplayAlert("Éxito", "Viaje eliminado correctamente.", "Aceptar");
                await LoadTripsAsync();
            }
            else
            {
                await DisplayAlert("Error", $"No se pudo eliminar el viaje. Detalles: {App.ApiService.LastErrorMessage}", "Aceptar");
            }
        }

        private async void OnAddTripClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(AddTripPage));
        }

        private async void OnJoinTripClicked(object sender, EventArgs e)
        {
            string code = await DisplayPromptAsync("🔑 Unirse a Viaje", "Introduce el código de invitación de 6 caracteres:", "Unirse", "Cancelar", "Ej. MIA123", 6);
            if (string.IsNullOrWhiteSpace(code)) return;

            var success = await App.ApiService.JoinTripWithCodeAsync(code.Trim().ToUpper());
            if (success)
            {
                await DisplayAlert("🎉 Éxito", "Te has unido al viaje con éxito.", "Excelente");
                await LoadTripsAsync();
            }
            else
            {
                await DisplayAlert("⚠️ Error", "No se pudo unir. Verifica que el código sea correcto y no seas miembro ya.", "Entendido");
            }
        }

        // Mostrar banner flotante de notificación SignalR y esconderlo tras 5 segundos
        private void ShowRealtimeNotification(string message)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                NotificationLabel.Text = message;
                NotificationBanner.IsVisible = true;
                
                // Esperar 6 segundos y esconder el banner
                await Task.Delay(6000);
                NotificationBanner.IsVisible = false;
            });
        }
    }
}
