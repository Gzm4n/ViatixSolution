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

        private async Task LoadTripsAsync()
        {
            TripsRefreshView.IsRefreshing = true;
            var list = await App.ApiService.GetListAsync<Trip>("trips");
            
            Trips.Clear();
            foreach (var trip in list)
            {
                Trips.Add(trip);
            }
            TripsRefreshView.IsRefreshing = false;
        }

        private async void OnRefreshTrips(object sender, EventArgs e)
        {
            await LoadTripsAsync();
        }

        private async void OnTripSelected(object sender, SelectionChangedEventArgs e)
        {
            var selectedTrip = e.CurrentSelection.FirstOrDefault() as Trip;
            if (selectedTrip == null) return;

            // Deseleccionar
            TripsCollectionView.SelectedItem = null;

            // Navegar al detalle pasando el TripId
            await Shell.Current.GoToAsync($"{nameof(TripDetailPage)}?TripId={selectedTrip.Id}");
        }

        private async void OnAddTripClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(AddTripPage));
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
