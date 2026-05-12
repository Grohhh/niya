using System.Windows;

namespace WarehouseApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void ProductsButton_Click(object sender, RoutedEventArgs e)
        {
            new ProductsWindow().Show();
        }

        private void ZonesButton_Click(object sender, RoutedEventArgs e)
        {
            new ZonesWindow().Show();
        }

        private void CellsButton_Click(object sender, RoutedEventArgs e)
        {
            new CellsWindow().Show();
        }

        private void StockButton_Click(object sender, RoutedEventArgs e)
        {
            new StockWindow().Show();
        }

        private void MovementsButton_Click(object sender, RoutedEventArgs e)
        {
            new MovementsWindow().Show();
        }

        private void InventoryButton_Click(object sender, RoutedEventArgs e)
        {
            new InventoryWindow().Show();
        }
    }
}
