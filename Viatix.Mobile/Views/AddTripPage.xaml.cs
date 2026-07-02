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

            var newTrip = new Trip
            {
                Destination = destination,
                StartDate = startDate,
                EndDate = endDate,
                Status = "Planificado"
            };

            bool success = await App.ApiService.CreateAsync("trips", newTrip);

            if (success)
            {
                await DisplayAlert("Éxito", "Viaje planificado correctamente.", "Aceptar");
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                await DisplayAlert("Error", "No se pudo guardar el viaje en la API.", "Aceptar");
            }
        }

        private async void OnCancelClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
