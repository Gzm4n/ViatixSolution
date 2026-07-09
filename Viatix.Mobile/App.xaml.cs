using Microsoft.Extensions.DependencyInjection;
using Viatix.Mobile.Services;

namespace Viatix.Mobile
{
    public partial class App : Application
    {
        public static MobileApiService ApiService { get; } = new MobileApiService();

        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}