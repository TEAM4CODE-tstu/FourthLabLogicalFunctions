
using SortingAggregator.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace GoodsLogistics
{
    public partial class MainWindow : Window
    {

        public MainWindow() => InitializeComponent();


        private bool _canClose = false;

        /// <summary>
        ///  Метод и предупреждение для выхода из приложения чтобы не по крестику
        /// </summary>
        /// <param name = "sender" ></ param >
        //< param name="e"></param>
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_canClose)
            {
                e.Cancel = true;
                MessageBox.Show("Используйте кнопку 'Выход' для корректного закрытия приложения!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            _canClose = true;
            Application.Current.Shutdown();
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            if (this.DataContext is MainViewModel vm)
            {
                // Перед открытием справки обновляем инструкцию для активной основной вкладки.
                if (MainTabs.SelectedItem is TabItem selectedTab)
                {
                    vm.UpdateHelpText(selectedTab.Header?.ToString() ?? string.Empty);
                }

                var helpWindow = new HelpWindow
                {
                    DataContext = vm,
                    Owner = this
                };

                helpWindow.ShowDialog();
            }
        }
        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Игнорируем события вложенных TabControl (например, внутри вкладки логических функций).
            if (!ReferenceEquals(e.OriginalSource, sender))
                return;

            if (DataContext is MainViewModel vm)
            {
                var tabControl = sender as TabControl;
                if (tabControl != null && tabControl.SelectedItem is TabItem selectedTab)
                {
                    // Передаем заголовок вкладки в ViewModel
                    vm.UpdateHelpText(selectedTab.Header.ToString());
                }
            }
        }
    }
}