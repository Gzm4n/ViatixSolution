using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Viatix.Core.Entities;
using Viatix.Mobile.Services;

namespace Viatix.Mobile.Views
{
    [QueryProperty(nameof(TripIdStr), "TripId")]
    [QueryProperty(nameof(DestinationStr), "Destination")]
    public partial class SearchExplorerPage : ContentPage
    {
        private readonly HttpClient _httpClient;
        private string _currentTab = "Lodging";
        private int? _targetTripId;

        public string TripIdStr
        {
            set
            {
                if (int.TryParse(value, out int id))
                {
                    _targetTripId = id;
                }
            }
        }

        public string DestinationStr
        {
            set
            {
                if (!string.IsNullOrEmpty(value))
                {
                    SearchEntry.Text = Uri.UnescapeDataString(value);
                    OnSearchClicked(this, EventArgs.Empty);
                }
            }
        }

        public SearchExplorerPage()
        {
            InitializeComponent();
            _httpClient = new HttpClient { BaseAddress = new Uri(MobileApiService.BaseUrl + "api/") };
        }

        private async void OnSearchClicked(object sender, EventArgs e)
        {
            string destination = SearchEntry.Text?.Trim() ?? "";
            if (string.IsNullOrEmpty(destination))
            {
                await DisplayAlert("Destino Requerido", "Por favor ingresa un destino para buscar.", "Aceptar");
                return;
            }

            try
            {
                // 1. Buscar Hospedajes
                var lodgings = await _httpClient.GetFromJsonAsync<List<MobileSearchResultItem>>($"search/lodging?query={Uri.EscapeDataString(destination)}");
                LodgingCollectionView.ItemsSource = lodgings;

                // 2. Buscar Transportes
                var transports = await _httpClient.GetFromJsonAsync<List<MobileSearchResultItem>>($"search/transport?from=Quito&to={Uri.EscapeDataString(destination)}&date=2026-07-02");
                TransportCollectionView.ItemsSource = transports;

                // 3. Buscar Ocio
                var leisures = await _httpClient.GetFromJsonAsync<List<MobileSearchResultItem>>($"search/leisure?query={Uri.EscapeDataString(destination)}");
                LeisureCollectionView.ItemsSource = leisures;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudo realizar la búsqueda: {ex.Message}", "Aceptar");
            }
        }

        private void OnTabClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            _currentTab = btn.CommandParameter as string ?? "Lodging";

            // Resetear estilos
            BtnLodging.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnLodging.TextColor = Color.FromArgb("#495057");
            BtnTransport.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnTransport.TextColor = Color.FromArgb("#495057");
            BtnLeisure.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnLeisure.TextColor = Color.FromArgb("#495057");

            // Ocultar todas las secciones
            LodgingSection.IsVisible = false;
            TransportSection.IsVisible = false;
            LeisureSection.IsVisible = false;

            if (_currentTab == "Lodging")
            {
                BtnLodging.BackgroundColor = Color.FromArgb("#0D6EFD");
                BtnLodging.TextColor = Colors.White;
                LodgingSection.IsVisible = true;
            }
            else if (_currentTab == "Transport")
            {
                BtnTransport.BackgroundColor = Color.FromArgb("#0D6EFD");
                BtnTransport.TextColor = Colors.White;
                TransportSection.IsVisible = true;
            }
            else if (_currentTab == "Leisure")
            {
                BtnLeisure.BackgroundColor = Color.FromArgb("#0D6EFD");
                BtnLeisure.TextColor = Colors.White;
                LeisureSection.IsVisible = true;
            }
        }

        private async void OnOpenUrlClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            string url = btn.CommandParameter as string ?? "";
            if (!string.IsNullOrEmpty(url))
            {
                await Launcher.Default.OpenAsync(new Uri(url));
            }
        }

        private async void OnImportLodgingClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            var item = btn.CommandParameter as MobileSearchResultItem;
            if (item == null) return;

            var trips = await App.ApiService.GetListAsync<Trip>("trips");
            int resolvedTripId = _targetTripId ?? (trips.FirstOrDefault()?.Id ?? 1);

            var acc = new Accommodation
            {
                Name = item.Name,
                Location = item.Location,
                PricePerNight = item.Price,
                ImageUrl = item.ImageUrl,
                DeepLinkUrl = item.DeepLinkUrl,
                IsSelected = false,
                TripId = resolvedTripId
            };

            bool success = await App.ApiService.CreateAsync("accommodations", acc);
            if (success)
            {
                await DisplayAlert("Éxito", $"'{item.Name}' importado con éxito a tu itinerario.", "Aceptar");
            }
            else
            {
                await DisplayAlert("Error", "No se pudo importar a la base de datos.", "Aceptar");
            }
        }

        private async void OnImportTransportClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            var item = btn.CommandParameter as MobileSearchResultItem;
            if (item == null) return;

            var trips = await App.ApiService.GetListAsync<Trip>("trips");
            int resolvedTripId = _targetTripId ?? (trips.FirstOrDefault()?.Id ?? 1);

            var trans = new Transport
            {
                Type = item.Name,
                Provider = "Aerolínea Importada",
                Price = item.Price,
                DepartureTime = DateTime.Today.AddDays(7).AddHours(10),
                TripId = resolvedTripId
            };

            bool success = await App.ApiService.CreateAsync("transports", trans);
            if (success)
            {
                await DisplayAlert("Éxito", $"Transporte '{item.Name}' importado al itinerario.", "Aceptar");
            }
            else
            {
                await DisplayAlert("Error", "No se pudo importar a la base de datos.", "Aceptar");
            }
        }

        private async void OnImportLeisureClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            var item = btn.CommandParameter as MobileSearchResultItem;
            if (item == null) return;

            var trips = await App.ApiService.GetListAsync<Trip>("trips");
            int resolvedTripId = _targetTripId ?? (trips.FirstOrDefault()?.Id ?? 1);

            var exp = new Expense
            {
                Description = $"Visita: {item.Name}",
                Amount = item.Price,
                Date = DateTime.Today.AddDays(8),
                PaidBy = "Grupo",
                TripId = resolvedTripId
            };

            bool success = await App.ApiService.CreateAsync("expenses", exp);
            if (success)
            {
                await DisplayAlert("Éxito", $"Actividad '{item.Name}' importada como gasto de viaje.", "Aceptar");
            }
            else
            {
                await DisplayAlert("Error", "No se pudo importar a la base de datos.", "Aceptar");
            }
        }
    }

    public class MobileSearchResultItem
    {
        public string Name { get; set; }
        public string Location { get; set; }
        public decimal Price { get; set; }
        public double Rating { get; set; }
        public string ImageUrl { get; set; }
        public string DeepLinkUrl { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
    }
}
