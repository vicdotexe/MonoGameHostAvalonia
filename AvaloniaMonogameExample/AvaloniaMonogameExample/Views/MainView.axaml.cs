using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.MonoGame;

using AvaloniaMonogameExample.ViewModels;

using GameImpl;

using MonoGame.Host;

namespace AvaloniaMonogameExample.Views
{
    public partial class MainView : UserControl
    {
        // This constructor is used when the view is created by the XAML Previewer
        public MainView()
        {
            InitializeComponent();
        }

        private Func<MainViewModel>? ViewModelAccessor { get; }

        // This constructor is used when the view is created via dependency injection
        public MainView(Func<MainViewModel> viewModelAccessor)
            : this()
        {
            ViewModelAccessor = viewModelAccessor;

            PyramidGameControl.Loaded += (sender, _) =>
            {
                if (sender is MonoGameControl mgControl)
                {
                    mgControl.Game = new BasicPyramidExample(mgControl.GameContext);
                }
            };

            BikeGameControl.Loaded += (sender, _) =>
            {
                if (sender is MonoGameControl mgControl)
                {
                    mgControl.Game = ModelExampleGame.Build(mgControl.GameContext);
                }
            };
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            // NB: This intentionally defers creating the view model until after the main view is loaded.
            // This is needed when the view model takes a dependency that requires the application lifetime to initialized.
            // Such as the IStorageProvider.
            DataContext = ViewModelAccessor?.Invoke();
        }
    }
}
