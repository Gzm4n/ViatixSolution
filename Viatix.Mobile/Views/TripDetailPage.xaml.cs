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
        private Trip? _trip;
        private decimal _totalUsdAmount;
        private decimal _shareUsdAmount;
        private System.Collections.Generic.List<MobileDebtTransferDto> _rawTransfers = new();

        private readonly System.Collections.Generic.Dictionary<string, decimal> _currencyRates = new()
        {
            { "USD", 1.0m },
            { "EUR", 0.92m },
            { "VES", 36.4m },
            { "COP", 4000.0m },
            { "BRL", 5.4m }
        };

        private readonly System.Collections.Generic.Dictionary<string, string> _currencySymbols = new()
        {
            { "USD", "$" },
            { "EUR", "€" },
            { "VES", "Bs " },
            { "COP", "$" },
            { "BRL", "R$" }
        };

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
            try
            {
            // 1. Obtener detalles del viaje
            var trips = await App.ApiService.GetListAsync<Trip>("trips");
            _trip = trips.FirstOrDefault(t => t.Id == _tripId);
            if (_trip != null)
            {
                DestinationLabel.Text = $"📍 {_trip.Destination}";
                DatesLabel.Text = $"📅 {_trip.StartDate:dd/MM/yyyy} - {_trip.EndDate:dd/MM/yyyy}";
                InviteCodeLabel.Text = string.IsNullOrEmpty(_trip.InviteCode) ? "N/A" : _trip.InviteCode;
            }

            // 2. Cargar Alojamientos, Transportes y Gastos
            var accommodations = await App.ApiService.GetListAsync<Accommodation>("accommodations");
            var tripLodgings = accommodations.Where(a => a.TripId == _tripId).ToList();
            LodgingCollectionView.ItemsSource = tripLodgings;

            var transports = await App.ApiService.GetListAsync<Transport>("transports");
            var tripTransports = transports.Where(t => t.TripId == _tripId).ToList();
            TransportCollectionView.ItemsSource = tripTransports;

            var expenses = await App.ApiService.GetListAsync<Expense>("expenses");
            var tripExpenses = expenses.Where(e => e.TripId == _tripId).ToList();

            // Filtrar gastos reales para finanzas (excluir logs y liquidaciones)
            var realExpenses = tripExpenses.Where(e => !e.Description.StartsWith("Log:") && !e.Description.StartsWith("Liquidación:")).ToList();
            ExpensesCollectionView.ItemsSource = realExpenses;

            // Filtrar Historial (logs)
            var tripLogs = tripExpenses
                .Where(e => e.Description.StartsWith("Log:"))
                .OrderByDescending(e => e.Date)
                .Select(e => new { CleanText = e.Description.Replace("Log:", "").Trim(), Date = e.Date })
                .ToList();
            HistoryCollectionView.ItemsSource = tripLogs;

            // Filtrar Actividades para su pestaña
            var tripActivities = tripExpenses.Where(e => e.Description.StartsWith("Visita:") || e.Description.StartsWith("Actividad:")).ToList();
            ActivitiesCollectionView.ItemsSource = tripActivities;

            // Construir Itinerario (Timeline)
            var timelineList = new System.Collections.Generic.List<MobileTimelineItem>();
            foreach (var acc in tripLodgings)
            {
                timelineList.Add(new MobileTimelineItem 
                { 
                    DisplayTitle = $"Hotel: {acc.Name}", 
                    Detail = $"📍 {acc.Location} - ${acc.PricePerNight:N2} / noche", 
                    Date = _trip?.StartDate ?? DateTime.Today, 
                    Icon = "🏨" 
                });
            }
            foreach (var trans in tripTransports)
            {
                timelineList.Add(new MobileTimelineItem 
                { 
                    DisplayTitle = $"Transporte: {trans.Type}", 
                    Detail = $"🚌 {trans.Provider} - Costo: ${trans.Price:N2}", 
                    Date = trans.DepartureTime, 
                    Icon = "✈️" 
                });
            }
            foreach (var act in tripActivities)
            {
                var cleanName = act.Description.Replace("Visita:", "").Replace("Actividad:", "").Trim();
                timelineList.Add(new MobileTimelineItem 
                { 
                    DisplayTitle = $"Actividad: {cleanName}", 
                    Detail = $"🎡 Creado por {act.PaidBy} - Costo: ${act.Amount:N2}", 
                    Date = act.Date, 
                    Icon = "🎡" 
                });
            }
            TimelineCollectionView.ItemsSource = timelineList.OrderBy(t => t.Date).ToList();

            // Cargar Mapa en WebView con iframe (para corregir advertencia de Google Embed API)
            if (_trip != null && MapWebView.Source == null)
            {
                string mapUrl = $"https://maps.google.com/maps?q={Uri.EscapeDataString(_trip.Destination)}&t=&z=13&ie=UTF8&iwloc=&output=embed";
                string html = $"<html><body style='margin:0;padding:0;'><iframe src='{mapUrl}' width='100%' height='100%' style='border:0;' allowfullscreen></iframe></body></html>";
                MapWebView.Source = new HtmlWebViewSource { Html = html };
            }

            // 5. Cargar Liquidación Financiera
            var settlement = await App.ApiService.GetSettlementAsync(_tripId);
            _totalUsdAmount = settlement.TotalAmount;
            _shareUsdAmount = settlement.SharePerPerson;
            _rawTransfers = settlement.Transfers ?? new System.Collections.Generic.List<MobileDebtTransferDto>();

            if (CurrencyPicker.SelectedIndex == -1)
            {
                CurrencyPicker.SelectedIndex = 0; // Esto dispara OnCurrencyChanged() y actualiza la UI
            }
            else
            {
                UpdateCurrencyDisplays();
            }

            // 6. Cargar Colaboradores del viaje
            var members = await App.ApiService.GetTripMembersAsync(_tripId);
            MembersContainer.Children.Clear();
            if (members == null || !members.Any())
            {
                MembersContainer.Children.Add(new Label
                {
                    Text = "Solo tú estás en este viaje.",
                    TextColor = Colors.Gray,
                    FontSize = 12,
                    Margin = new Thickness(0, 5, 0, 0)
                });
            }
            else
            {
                var currentUserId = App.ApiService.LoggedInUserId;
                var currentUserMember = members.FirstOrDefault(m => m.UserId == currentUserId);
                var currentUserRole = currentUserMember?.Role ?? "ReadOnly";

                foreach (var member in members)
                {
                    var grid = new Grid
                    {
                        Padding = new Thickness(10, 8),
                        ColumnDefinitions = new ColumnDefinitionCollection
                        {
                            new ColumnDefinition { Width = GridLength.Star },
                            new ColumnDefinition { Width = GridLength.Auto }
                        },
                        BackgroundColor = Color.FromArgb("#F8FAFC"),
                        Margin = new Thickness(0, 2)
                    };

                    var detailsLayout = new VerticalStackLayout { Spacing = 2 };
                    detailsLayout.Children.Add(new Label { Text = member.UserName, FontAttributes = FontAttributes.Bold, FontSize = 13, TextColor = Color.FromArgb("#0F172A") });
                    detailsLayout.Children.Add(new Label { Text = member.UserEmail, FontSize = 11, TextColor = Color.FromArgb("#64748B") });

                    grid.Children.Add(detailsLayout);
                    Grid.SetColumn(detailsLayout, 0);

                    if (currentUserRole == "Admin" && member.UserId != currentUserId)
                    {
                        var actionsLayout = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center };

                        var rolePicker = new Picker
                        {
                            FontSize = 11,
                            HeightRequest = 34,
                            WidthRequest = 90,
                            TextColor = Color.FromArgb("#0D6EFD"),
                            TitleColor = Color.FromArgb("#64748B"),
                            BackgroundColor = Colors.White
                        };
                        rolePicker.ItemsSource = new string[] { "Admin", "Editor", "ReadOnly" };
                        rolePicker.SelectedItem = member.Role;
                        rolePicker.SelectedIndexChanged += async (s, ev) =>
                        {
                            string newRole = rolePicker.SelectedItem as string ?? "ReadOnly";
                            if (newRole != member.Role)
                            {
                                bool confirm = await DisplayAlert("Cambiar Rol", $"¿Quieres cambiar el rol de {member.UserName} a {newRole}?", "Sí", "Cancelar");
                                if (confirm)
                                {
                                    bool ok = await App.ApiService.UpdateMemberRoleAsync(member.Id, newRole);
                                    if (ok)
                                    {
                                        await DisplayAlert("Éxito", "Permisos actualizados con éxito.", "Aceptar");
                                        LoadTripDetailsAsync();
                                    }
                                    else
                                    {
                                        await DisplayAlert("Error", $"No se pudo actualizar el rol: {App.ApiService.LastErrorMessage}", "Aceptar");
                                        rolePicker.SelectedItem = member.Role;
                                    }
                                }
                                else
                                {
                                    rolePicker.SelectedItem = member.Role;
                                }
                            }
                        };

                        var removeBtn = new Button
                        {
                            Text = "❌",
                            FontSize = 11,
                            HeightRequest = 34,
                            WidthRequest = 34,
                            Padding = new Thickness(0),
                            BackgroundColor = Colors.Transparent,
                            TextColor = Colors.Red,
                            BorderColor = Colors.Transparent
                        };
                        removeBtn.Clicked += async (s, ev) =>
                        {
                            bool confirm = await DisplayAlert("Confirmar", $"¿Estás seguro de eliminar a {member.UserName} de este viaje?", "Sí, Eliminar", "Cancelar");
                            if (confirm)
                            {
                                bool ok = await App.ApiService.RemoveMemberAsync(member.Id);
                                if (ok)
                                {
                                    await DisplayAlert("Éxito", "Participante eliminado del viaje.", "Aceptar");
                                    LoadTripDetailsAsync();
                                }
                                else
                                {
                                    await DisplayAlert("Error", $"No se pudo eliminar al participante: {App.ApiService.LastErrorMessage}", "Aceptar");
                                }
                            }
                        };

                        actionsLayout.Children.Add(rolePicker);
                        actionsLayout.Children.Add(removeBtn);

                        grid.Children.Add(actionsLayout);
                        Grid.SetColumn(actionsLayout, 1);
                    }
                    else
                    {
                        var badge = new Border
                        {
                            Padding = new Thickness(8, 4),
                            BackgroundColor = Color.FromArgb("#E0F2FE"),
                            Stroke = Colors.Transparent,
                            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(6) },
                            VerticalOptions = LayoutOptions.Center,
                            HorizontalOptions = LayoutOptions.End
                        };
                        badge.Content = new Label { Text = member.Role, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#0369A1") };

                        grid.Children.Add(badge);
                        Grid.SetColumn(badge, 1);
                    }

                }
            }

            // Cargar pagadores en el Picker de actividades
            if (members != null && members.Any())
            {
                ActivityPayerPicker.ItemsSource = members.Select(m => m.UserName).ToList();
            }
            else
            {
                ActivityPayerPicker.ItemsSource = new System.Collections.Generic.List<string> { App.ApiService.LoggedInUserName ?? "Grupo" };
            }
            ActivityPayerPicker.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando detalles del viaje: {ex.Message}");
                await DisplayAlert("Error de Conexión", "No se pudieron cargar los datos del viaje. Verifica tu conexión a internet e inténtalo de nuevo.", "Aceptar");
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
            BtnActivities.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnActivities.TextColor = Color.FromArgb("#495057");
            BtnTimeline.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnTimeline.TextColor = Color.FromArgb("#495057");
            BtnMap.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnMap.TextColor = Color.FromArgb("#495057");
            BtnFinance.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnFinance.TextColor = Color.FromArgb("#495057");
            BtnHistory.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnHistory.TextColor = Color.FromArgb("#495057");
            BtnChat.BackgroundColor = Color.FromArgb("#E9ECEF");
            BtnChat.TextColor = Color.FromArgb("#495057");

            // Ocultar todas las secciones
            LodgingSection.IsVisible = false;
            TransportSection.IsVisible = false;
            ActivitiesSection.IsVisible = false;
            TimelineSection.IsVisible = false;
            MapSection.IsVisible = false;
            FinanceSection.IsVisible = false;
            HistorySection.IsVisible = false;
            ChatSection.IsVisible = false;

            // Activar la pestaña elegida
            if (tab == "Lodging")
            {
                BtnLodging.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnLodging.TextColor = Colors.White;
                LodgingSection.IsVisible = true;
            }
            else if (tab == "Transport")
            {
                BtnTransport.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnTransport.TextColor = Colors.White;
                TransportSection.IsVisible = true;
            }
            else if (tab == "Activities")
            {
                BtnActivities.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnActivities.TextColor = Colors.White;
                ActivitiesSection.IsVisible = true;
            }
            else if (tab == "Timeline")
            {
                BtnTimeline.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnTimeline.TextColor = Colors.White;
                TimelineSection.IsVisible = true;
            }
            else if (tab == "Map")
            {
                BtnMap.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnMap.TextColor = Colors.White;
                MapSection.IsVisible = true;
            }
            else if (tab == "Finance")
            {
                BtnFinance.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnFinance.TextColor = Colors.White;
                FinanceSection.IsVisible = true;
            }
            else if (tab == "History")
            {
                BtnHistory.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnHistory.TextColor = Colors.White;
                HistorySection.IsVisible = true;
            }
            else if (tab == "Chat")
            {
                BtnChat.BackgroundColor = Color.FromArgb("#00B4D8");
                BtnChat.TextColor = Colors.White;
                ChatSection.IsVisible = true;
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

        private void OnCurrencyChanged(object sender, EventArgs e)
        {
            UpdateCurrencyDisplays();
        }

        private void UpdateCurrencyDisplays()
        {
            string currency = CurrencyPicker.SelectedItem as string ?? "USD";
            decimal rate = _currencyRates.ContainsKey(currency) ? _currencyRates[currency] : 1.0m;
            string symbol = _currencySymbols.ContainsKey(currency) ? _currencySymbols[currency] : "$";

            TotalFinanceLabel.Text = $"{symbol}{(_totalUsdAmount * rate):N2}";
            ShareFinanceLabel.Text = $"{symbol}{(_shareUsdAmount * rate):N2}";

            // Alerta de presupuesto (detecta desviación mayor al 80% de 1000 USD de presupuesto objetivo)
            if (_totalUsdAmount >= 800m)
            {
                FinanceHeaderBorder.BackgroundColor = Color.FromArgb("#991B1B"); // Rojo de alerta
            }
            else
            {
                FinanceHeaderBorder.BackgroundColor = Color.FromArgb("#1E293B"); // Color normal oscuro
            }

            // Poblar deudas convertidas
            TransfersContainer.Children.Clear();
            if (_rawTransfers == null || !_rawTransfers.Any())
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
                foreach (var transfer in _rawTransfers)
                {
                    var convertedAmount = transfer.Amount * rate;
                    var frame = new Frame 
                    { 
                        Padding = new Thickness(12, 8), 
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
                            new ColumnDefinition { Width = GridLength.Auto }, 
                            new ColumnDefinition { Width = GridLength.Auto } 
                        } 
                    };
                    
                    var lblFromTo = new Label 
                    { 
                        Text = $"{transfer.From} ➡️ {transfer.To}", 
                        FontAttributes = FontAttributes.Bold, 
                        VerticalOptions = LayoutOptions.Center,
                        TextColor = Colors.DarkSlateGray,
                        FontSize = 13
                    };
                    var lblAmount = new Label 
                    { 
                        Text = $"{symbol}{convertedAmount:N2}", 
                        FontAttributes = FontAttributes.Bold, 
                        TextColor = Color.FromArgb("#0D6EFD"), 
                        VerticalOptions = LayoutOptions.Center,
                        FontSize = 13
                    };
                    
                    var btnSettle = new Button
                    {
                        Text = "💸 Liquidar",
                        FontSize = 10,
                        Padding = new Thickness(6, 2),
                        HeightRequest = 32,
                        BackgroundColor = Color.FromArgb("#16A34A"),
                        TextColor = Colors.White,
                        CornerRadius = 6,
                        Margin = new Thickness(8, 0, 0, 0),
                        FontAttributes = FontAttributes.Bold,
                        VerticalOptions = LayoutOptions.Center
                    };
                    btnSettle.Clicked += async (s, ev) =>
                    {
                        bool confirm = await DisplayAlert("Liquidar Cuenta", $"¿Confirmas que {transfer.From} saldó su deuda de ${transfer.Amount:N2} a {transfer.To}?", "Sí, Liquidar", "Cancelar");
                        if (confirm)
                        {
                            var settleExpense = new Expense
                            {
                                TripId = _tripId,
                                Description = $"Liquidación: {transfer.From} -> {transfer.To}",
                                Amount = transfer.Amount,
                                Date = DateTime.Today,
                                PaidBy = transfer.From
                            };
                            bool ok = await App.ApiService.CreateAsync("expenses", settleExpense);
                            if (ok)
                            {
                                await DisplayAlert("Éxito", $"La cuenta entre {transfer.From} y {transfer.To} ha sido liquidada con éxito. 🎉", "Aceptar");
                                LoadTripDetailsAsync();
                            }
                            else
                            {
                                await DisplayAlert("Error", "No se pudo registrar la liquidación en el servidor.", "Aceptar");
                            }
                        }
                    };

                    layout.Children.Add(lblFromTo);
                    Grid.SetColumn(lblFromTo, 0);
                    
                    layout.Children.Add(lblAmount);
                    Grid.SetColumn(lblAmount, 1);

                    layout.Children.Add(btnSettle);
                    Grid.SetColumn(btnSettle, 2);
                    
                    frame.Content = layout;
                    TransfersContainer.Children.Add(frame);
                }
            }
        }

        // Enviar mensaje de chat a la IA
        private async void OnSendChatClicked(object sender, EventArgs e)
        {
            var text = ChatInput.Text?.Trim();
            if (string.IsNullOrEmpty(text)) return;

            ChatInput.Text = "";
            ChatInput.IsEnabled = false;
            BtnSendChat.IsEnabled = false;

            // 1. Agregar mensaje del usuario en la UI
            var userBorder = new Border
            {
                Padding = new Thickness(12),
                BackgroundColor = Color.FromArgb("#00B4D8"),
                Stroke = Colors.Transparent,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(12) },
                HorizontalOptions = LayoutOptions.End,
                Margin = new Thickness(50, 0, 0, 0)
            };
            userBorder.Content = new Label { Text = text, TextColor = Colors.White, FontSize = 13 };
            ChatMessagesContainer.Children.Add(userBorder);
            await ChatScrollView.ScrollToAsync(0, ChatMessagesContainer.Height, true);

            // 2. Agregar burbuja de carga temporal
            var typingBorder = new Border
            {
                Padding = new Thickness(12),
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#E2E8F0"),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(12) },
                HorizontalOptions = LayoutOptions.Start,
                Margin = new Thickness(0, 0, 50, 0)
            };
            typingBorder.Content = new Label { Text = "Pensando...", TextColor = Colors.Gray, FontSize = 13 };
            ChatMessagesContainer.Children.Add(typingBorder);
            await ChatScrollView.ScrollToAsync(0, ChatMessagesContainer.Height, true);

            // 3. Llamar API
            var reply = await App.ApiService.SendChatMessageAsync(_tripId, text);

            // Remover burbuja de carga
            ChatMessagesContainer.Children.Remove(typingBorder);

            // 4. Agregar mensaje de respuesta en la UI
            var aiBorder = new Border
            {
                Padding = new Thickness(12),
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#E2E8F0"),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(12) },
                HorizontalOptions = LayoutOptions.Start,
                Margin = new Thickness(0, 0, 50, 0)
            };
            aiBorder.Content = new Label { Text = reply, TextColor = Color.FromArgb("#334155"), FontSize = 13 };
            ChatMessagesContainer.Children.Add(aiBorder);
            
            ChatInput.IsEnabled = true;
            BtnSendChat.IsEnabled = true;
            await ChatScrollView.ScrollToAsync(0, ChatMessagesContainer.Height, true);
        }

        private async void OnExploreDestinationClicked(object sender, EventArgs e)
        {
            if (_trip != null)
            {
                await Shell.Current.GoToAsync($"///SearchExplorerPage?TripId={_trip.Id}&Destination={Uri.EscapeDataString(_trip.Destination)}");
            }
        }

        private async void OnExploreChipClicked(object sender, EventArgs e)
        {
            if (_trip != null)
            {
                await Shell.Current.GoToAsync($"///SearchExplorerPage?TripId={_trip.Id}&Destination={Uri.EscapeDataString(_trip.Destination)}");
            }
        }

        private async void OnAddActivityClicked(object sender, EventArgs e)
        {
            string name = ActivityNameEntry.Text?.Trim() ?? "";
            string costStr = ActivityCostEntry.Text?.Trim() ?? "";
            DateTime date = ActivityDatePicker.Date ?? DateTime.Today;
            string paidBy = ActivityPayerPicker.SelectedItem as string ?? "Grupo";

            if (string.IsNullOrEmpty(name))
            {
                await DisplayAlert("Campo Requerido", "Por favor ingresa el nombre de la actividad.", "Aceptar");
                return;
            }

            if (!decimal.TryParse(costStr, out decimal cost) || cost <= 0)
            {
                await DisplayAlert("Monto Inválido", "Por favor ingresa un costo numérico válido mayor a cero.", "Aceptar");
                return;
            }

            var exp = new Expense
            {
                Description = $"Visita: {name}",
                Amount = cost,
                Date = date,
                PaidBy = paidBy,
                TripId = _tripId
            };

            bool success = await App.ApiService.CreateAsync("expenses", exp);
            if (success)
            {
                await DisplayAlert("Éxito", $"Actividad '{name}' agregada correctamente.", "Aceptar");
                ActivityNameEntry.Text = "";
                ActivityCostEntry.Text = "";
                LoadTripDetailsAsync(); // Recargar la UI
            }
            else
            {
                await DisplayAlert("Error", "No se pudo agregar la actividad. Revisa la conexión con el servidor.", "Aceptar");
            }
        }

        // ==================== HANDLERS DE ELIMINAR ====================

        private async void OnDeleteAccommodationClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is int id)
            {
                bool confirm = await DisplayAlert("Confirmar", "¿Eliminar este alojamiento del viaje?", "Sí, Eliminar", "Cancelar");
                if (!confirm) return;

                bool ok = await App.ApiService.DeleteAsync("accommodations", id);
                if (ok)
                {
                    await DisplayAlert("Éxito", "Alojamiento eliminado.", "Aceptar");
                    LoadTripDetailsAsync();
                }
                else
                {
                    await DisplayAlert("Error", "No se pudo eliminar el alojamiento.", "Aceptar");
                }
            }
        }

        private async void OnDeleteTransportClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is int id)
            {
                bool confirm = await DisplayAlert("Confirmar", "¿Eliminar este transporte del viaje?", "Sí, Eliminar", "Cancelar");
                if (!confirm) return;

                bool ok = await App.ApiService.DeleteAsync("transports", id);
                if (ok)
                {
                    await DisplayAlert("Éxito", "Transporte eliminado.", "Aceptar");
                    LoadTripDetailsAsync();
                }
                else
                {
                    await DisplayAlert("Error", "No se pudo eliminar el transporte.", "Aceptar");
                }
            }
        }

        private async void OnDeleteActivityClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is int id)
            {
                bool confirm = await DisplayAlert("Confirmar", "¿Eliminar esta actividad?", "Sí, Eliminar", "Cancelar");
                if (!confirm) return;

                bool ok = await App.ApiService.DeleteAsync("expenses", id);
                if (ok)
                {
                    await DisplayAlert("Éxito", "Actividad eliminada.", "Aceptar");
                    LoadTripDetailsAsync();
                }
                else
                {
                    await DisplayAlert("Error", "No se pudo eliminar la actividad.", "Aceptar");
                }
            }
        }

        private async void OnDeleteExpenseClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is int id)
            {
                bool confirm = await DisplayAlert("Confirmar", "¿Eliminar este gasto del viaje?", "Sí, Eliminar", "Cancelar");
                if (!confirm) return;

                bool ok = await App.ApiService.DeleteAsync("expenses", id);
                if (ok)
                {
                    await DisplayAlert("Éxito", "Gasto eliminado.", "Aceptar");
                    LoadTripDetailsAsync();
                }
                else
                {
                    await DisplayAlert("Error", "No se pudo eliminar el gasto.", "Aceptar");
                }
            }
        }
    }

    public class MobileTimelineItem
    {
        public string DisplayTitle { get; set; }
        public string Detail { get; set; }
        public DateTime Date { get; set; }
        public string Icon { get; set; }
    }
}
