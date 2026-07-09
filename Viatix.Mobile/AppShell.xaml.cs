using Viatix.Mobile.Views;

namespace Viatix.Mobile
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(nameof(TripDetailPage), typeof(TripDetailPage));
            Routing.RegisterRoute(nameof(AddTripPage), typeof(AddTripPage));
            Routing.RegisterRoute(nameof(EditTripPage), typeof(EditTripPage));
        }
    }
}
