using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Game.UI.ViewModels;

namespace Game.UI.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel viewModel = new();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            viewModel.Render();
            Dispatcher.UIThread.Post(InvalidateVisual, DispatcherPriority.Render);
        }
    }
}