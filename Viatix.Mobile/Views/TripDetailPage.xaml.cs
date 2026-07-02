using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Viatix.Core.Entities;
using Viatix.Mobile.Services;

namespace Viatix.Mobile.Views
{
    [QueryProperty(nameof(TripIdStr), "TripId")]
    public partial class TripDetailPage : ContentPage
    {
        private int _tripId;

        public string TripIdStr
        {
            set
            {
                if (int.TryParse(value, out int id))
                {
                    _tripId = id;
                    LoadTripDetailsAsync();
                }
            }
        }

        public TripDetailPage()
        {
            InitializeComponent();
        }

        private async void LoadTripDetailsAsync()
        {
            // 1. Obtener detalles del viaje
            var trips = await App.ApiService.GetListAsync<Trip>("trips");
            var trip = trips.FirstOrDefault(t => t.Id == _tripId);
            if (trip != null)
            {
                DestinationLabel.Text = $"📍 {trip.Destination}";
                DatesLabel.Text = $"📅 {trip.StartDate:dd/MM/yyyy} - {trip.EndDate:dd/MM/yyyy}";
            }

            // 2. Cargar Alojamientos
            var accommodations = await App.ApiService.GetListAsync<Accommodation>("accommodations");
            var tripLodgings = accommodations.Where(a => a.TripId == _tripId).ToList();
            LodgingCollectionView.ItemsSource = tripLodgings;

            // 3. Cargar Transportes
            var transports = await App.ApiService.GetListAsync<Transport>("transports");
            var tripTransports = transports.Where(t => t.TripId == _tripId).ToList();
            TransportCollectionView.ItemsSource = tripTransports;

            // 4. Cargar Gastos
            var expenses = await App.ApiService.GetListAsync<Expense>("expenses");
            var tripExpenses = expenses.Where(e => e.TripId == _tripId).ToList();
            ExpensesCollectionView.ItemsSource = tripExpenses;

            // 5. Cargar Liquidación Financiera
            var settlement = await App.ApiService.GetSettlementAsync(_tripId);
            TotalFinanceLabel.Text = $"${settlement.TotalAmount:N2}";
            ShareFinanceLabel.Text = $"${settlement.SharePerPerson:N2}";

            // Poblar las deudas (Splitwise)
            TransfersContainer.Children.Clear();
            if (settlement.Transfers == null || !settlement.Transfers.Any())
            {
                TransfersContainer.Children.Add(new Label 
                { 
                    Text = "No hay deudas pendientes.", 
                    TextColor = Colors.Gray, 
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0, 10, 0, 0)
                });
            }
            else
            {
                foreach (var transfer in settlement.Transfers)
                {
                    var frame = new Frame 
                    { 
                        Padding = new Thickness(12, 10), 
                        BorderColor = Color.FromArgb("#DEE2E6"),
                        CornerRadius = 8,
                        BackgroundColor = Color.FromArgb("#F8F9FA"),
                        HasShadow = false 
                    };
                    var layout = new Grid 
                    { 
                        ColumnDefinitions = new ColumnDefinitionCollection 
                        { 
                            new ColumnDefinition { Width = GridLength.Star }, 
                            new ColumnDefinition { Width = GridLength.Auto } 
                        } 
                    };
                    
                    var lblFromTo = new Label 
                    { 
                        Text = $"{transfer.From} ➡️ {transfer.To}", 
                        FontAttributes = FontAttributes.Bold, 
                        VerticalOptions = LayoutOptions.Center,
                        TextColor = Colors.DarkSlateGray
                    };
                    var lblAmount = new Label 
                    { 
                        Text = $"${transfer.Amount:N2}", 
                        FontAttributes = FontAttributes.Bold, 
                        TextColor = Color.FromArgb("#0D6EFD"), 
                        VerticalOptions = LayoutOptions.Center 
                    };
                    
                    layout.Children.Add(lblFromTo);
                    Grid.SetColumn(lblFromTo, 0);
                    
                    layout.Children.Add(lblAmount);
                    Grid.SetColumn(lblAmount, 1);
                    
                    frame.Content = layout;
                    TransfersContainer.Children.Add(frame);
                }
            }
        }

        // Navegación de pestañas (Tabs)
        private void OnTabClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            string tab = btn.CommandParameter as string ?? "Lodging";

            // Restablecer estilos de botones
            BtnLodging.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnLodging.TextColor = Color.FromArgb("#495057");
            BtnTransport.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnTransport.TextColor = Color.FromArgb("#495057");
            BtnFinance.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnFinance.TextColor = Color.FromArgb("#495057");

            // Ocultar todas las secciones
            LodgingSection.IsVisible = false;
            TransportSection.IsVisible = false;
            FinanceSection.IsVisible = false;

            // Activar la pestaña elegida
            if (tab == "Lodging")
            {
                BtnLodging.BackgroundColor = Color.FromArgb("#0D6EFD");
                BtnLodging.TextColor = Colors.White;
                LodgingSection.IsVisible = true;
            }
            else if (tab == "Transport")
            {
                BtnTransport.BackgroundColor = Color.FromArgb("#0D6EFD");
                BtnTransport.TextColor = Colors.White;
                TransportSection.IsVisible = true;
            }
            else if (tab == "Finance")
            {
                BtnFinance.BackgroundColor = Color.FromArgb("#0D6EFD");
                BtnFinance.TextColor = Colors.White;
                FinanceSection.IsVisible = true;
            }
        }

        // Abrir enlaces (Airbnb/Booking/Check-in) en el navegador del dispositivo
        private async void OnOpenUrlClicked(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            string url = btn.CommandParameter as string ?? "";
            
            if (!string.IsNullOrEmpty(url) && (url.StartsWith("http://") || url.StartsWith("https://")))
            {
                try
                {
                    await Launcher.Default.OpenAsync(new Uri(url));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error al abrir URL: {ex.Message}");
                }
            }
        }
    }
}
