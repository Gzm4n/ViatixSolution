using System;
using System.Linq;
using Microsoft.Maui.Controls;
using Viatix.Core.Entities;

namespace Viatix.Mobile.Views
{
    [QueryProperty(nameof(TripIdStr), "TripId")]
    public partial class EditTripPage : ContentPage
    {
        private int _tripId;
        private Trip? _trip;

        public string TripIdStr
        {
            set
            {
                if (int.TryParse(value, out int id))
                {
                    _tripId = id;
                    LoadTripDataAsync();
                }
            }
        }

        public EditTripPage()
        {
            InitializeComponent();
        }

        private async void LoadTripDataAsync()
        {
            try
            {
                var trips = await App.ApiService.GetListAsync<Trip>("trips");
                _trip = trips.FirstOrDefault(t => t.Id == _tripId);
                
                if (_trip != null)
                {
                    DestinationEntry.Text = _trip.Destination;
                    StartDatePicker.Date = _trip.StartDate;
                    EndDatePicker.Date = _trip.EndDate;

                    // Mapear estado al Picker
                    string status = _trip.Status ?? "Planificado";
                    if (status.Contains("Planificado") || status.Contains("IA"))
                    {
                        StatusPicker.SelectedIndex = 0;
                    }
                    else if (status.Contains("Curso"))
                    {
                        StatusPicker.SelectedIndex = 1;
                    }
                    else if (status.Contains("Completado") || status.Contains("Finalizado") || status.Contains("Pasado"))
                    {
                        StatusPicker.SelectedIndex = 2;
                    }
                    else
                    {
                        StatusPicker.SelectedItem = status;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar datos del viaje para editar: {ex.Message}");
            }
        }

        private async void OnSaveChangesClicked(object sender, EventArgs e)
        {
            if (_trip == null) return;

            string dest = DestinationEntry.Text?.Trim() ?? "";
            DateTime start = StartDatePicker.Date ?? DateTime.Today;
            DateTime end = EndDatePicker.Date ?? DateTime.Today.AddDays(7);
            string status = StatusPicker.SelectedItem as string ?? "Planificado";

            if (string.IsNullOrEmpty(dest))
            {
                await DisplayAlert("Campo Requerido", "Por favor ingresa un destino.", "Aceptar");
                return;
            }

            if (end < start)
            {
                await DisplayAlert("Fechas Inválidas", "La fecha de fin no puede ser anterior a la de inicio.", "Aceptar");
                return;
            }

            _trip.Destination = dest;
            _trip.StartDate = start;
            _trip.EndDate = end;
            _trip.Status = status;

            var saveBtn = (Button)sender;
            saveBtn.IsEnabled = false;

            bool success = await App.ApiService.UpdateAsync("trips", _trip.Id, _trip);
            
            saveBtn.IsEnabled = true;

            if (success)
            {
                await DisplayAlert("Éxito", "Viaje actualizado correctamente.", "Aceptar");
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                await DisplayAlert("Error", $"No se pudo guardar los cambios: {App.ApiService.LastErrorMessage}", "Aceptar");
            }
        }

        private async void OnCancelClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
