using At_the_Bottom.ViewModels;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace At_the_Bottom
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private bool isFullscreen = false;

        private WindowState previousWindowState;
        private WindowStyle previousWindowStyle;
        private ResizeMode previousResizeMode;

        public MainWindow()
        {
            InitializeComponent();

            DataContext = new GameViewModel();

            Loaded += (_, _) => ToggleFullscreen();
        }

        private void RestartGame_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GameViewModel vm && vm.IsGameOver)
            {
                DataContext = new GameViewModel();
                // После скрытия кнопки возвращаем клавиатурный фокус игровому полю.
                Dispatcher.InvokeAsync(() =>
                {
                    if (IsActive)
                        Keyboard.Focus(GameRoot);
                }, DispatcherPriority.Input);
            }
        }

        private void ToggleFullscreen()
        {
            if (!isFullscreen)
            {
                previousWindowState = WindowState;
                previousWindowStyle = WindowStyle;
                previousResizeMode = ResizeMode;

                WindowState = WindowState.Normal;
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                WindowState = WindowState.Maximized;
            }
            else
            {
                WindowState = WindowState.Normal;
                WindowStyle = previousWindowStyle;
                ResizeMode = previousResizeMode;
                WindowState = previousWindowState;
            }

            isFullscreen = !isFullscreen;
        }
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat)
            {
                return;
            }

            if (DataContext is not GameViewModel vm)
                return;

            if (e.Key == Key.F11)
            {
                ToggleFullscreen();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.H)
            {
                System.Windows.Input.ICommand command =
                    vm.UsePotionOnMapCommand;

                if (command.CanExecute(null))
                    command.Execute(null);

                e.Handled = true;
                return;
            }

            int dx = 0;
            int dy = 0;

            switch (e.Key)
            {
                case Key.W:
                case Key.Up:
                    dy = -1;
                    break;

                case Key.S:
                case Key.Down:
                    dy = 1;
                    break;

                case Key.A:
                case Key.Left:
                    dx = -1;
                    break;

                case Key.D:
                case Key.Right:
                    dx = 1;
                    break;

                default:
                    return;
            }

            vm.MovePlayer(dx, dy);
            e.Handled = true;
        }
    }
}