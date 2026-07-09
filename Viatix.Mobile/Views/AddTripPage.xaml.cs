using System;
using Microsoft.Maui.Controls;
using Viatix.Core.Entities;

namespace Viatix.Mobile.Views
{
    public partial class AddTripPage : ContentPage
    {
        public AddTripPage()
        {
            InitializeComponent();
            StartDatePicker.Date = DateTime.Now;
            EndDatePicker.Date = DateTime.Now.AddDays(7);
        }

        private async void OnSaveTripClicked(object sender, EventArgs e)
        {
            string destination = DestinationEntry.Text?.Trim() ?? "";
            DateTime startDate = StartDatePicker.Date ?? DateTime.Today;
            DateTime endDate = EndDatePicker.Date ?? DateTime.Today.AddDays(7);

            if (string.IsNullOrEmpty(destination))
            {
                await DisplayAlert("Campo Requerido", "Por favor ingresa un destino.", "Aceptar");
                return;
            }

            if (endDate < startDate)
            {
                await DisplayAlert("Fechas Inválidas", "La fecha de fin no puede ser anterior a la de inicio.", "Aceptar");
                return;
            }

            bool success;

            // Deshabilitar botón para evitar clicks duplicados durante la llamada (especialmente con la IA)
            var saveBtn = (Button)sender;
            saveBtn.IsEnabled = false;

            if (IaPlanSwitch.IsToggled)
            {
                // Leer datos específicos de IA
                int.TryParse(PeopleCountEntry.Text, out int peopleCount);
                if (peopleCount <= 0) peopleCount = 2;

                decimal.TryParse(BudgetEntry.Text, out decimal budget);
                if (budget <= 50) budget = 1000m;

                string travelStyle = TravelStylePicker.SelectedItem as string ?? "Estándar";

                // Mostrar alerta de carga
                var loadingAlertTask = DisplayAlert("Planificando con IA", "El Agente de IA está generando tu itinerario, vuelos, alojamientos y dividiendo el presupuesto. Por favor, espera unos segundos...", "Entendido");

                success = await App.ApiService.PlanWithIaAsync(destination, peopleCount, startDate, endDate, budget, travelStyle);
            }
            else
            {
                var newTrip = new Trip
                {
                    Destination = destination,
                    StartDate = startDate,
                    EndDate = endDate,
                    Status = "Planificado"
                };

                success = await App.ApiService.CreateAsync("trips", newTrip);
            }

            saveBtn.IsEnabled = true;

            if (success)
            {
                await DisplayAlert("Éxito", IaPlanSwitch.IsToggled ? "¡Viaje inteligente creado e itinerario estructurado por la IA!" : "Viaje planificado correctamente.", "Aceptar");
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                await DisplayAlert("Error", $"No se pudo crear el viaje. Detalles: {App.ApiService.LastErrorMessage}", "Aceptar");
            }
        }

        private async void OnCancelClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
