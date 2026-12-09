using SortingAggregator.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace GoodsLogistics
{
    public partial class MainWindow : Window
    {
        private bool _canClose;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateHelpForSelectedTab();
        }

        /// <summary>
        /// Запрещает закрытие окна крестиком: для выхода используется кнопка «Выход».
        /// </summary>
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_canClose)
            {
                e.Cancel = true;
                MessageBox.Show(
                    "Используйте кнопку 'Выход' для корректного закрытия приложения!",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            _canClose = true;
            Application.Current.Shutdown();
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            // Перед открытием справки обновляем инструкцию для текущей верхней вкладки.
            UpdateHelpForSelectedTab();

            if (DataContext is MainViewModel vm)
            {
                var helpWindow = new HelpWindow
                {
                    Owner = this,
                    DataContext = vm
                };

                helpWindow.ShowDialog();
            }
        }

        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Внутри вкладок «Логические функции» и других представлений есть свои TabControl.
            // Их переключение не должно менять справку главной вкладки.
            if (!ReferenceEquals(e.OriginalSource, sender))
                return;

            UpdateHelpForSelectedTab();
        }

        private void UpdateHelpForSelectedTab()
        {
            if (DataContext is MainViewModel vm && MainTabs.SelectedItem is TabItem selectedTab)
            {
                vm.UpdateHelpText(selectedTab.Header?.ToString() ?? string.Empty);
            }
        }
    }
}
