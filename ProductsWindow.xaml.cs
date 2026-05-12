using System;
using System.Data;
using System.Windows;
using Npgsql;

namespace WarehouseApp
{
    public partial class ProductsWindow : Window
    {
        private readonly DatabaseConnection db = new();

        public ProductsWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "SELECT id, name AS \"Наименование\", barcode AS \"Штрихкод\", " +
                "unit AS \"Ед.изм.\", has_expiry AS \"Срок годн.\" " +
                "FROM products ORDER BY id", conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var table = new DataTable();
            adapter.Fill(table);
            ProductsGrid.ItemsSource = table.DefaultView;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { MessageBox.Show("Введите наименование товара."); return; }
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "INSERT INTO products (name, barcode, unit, has_expiry) VALUES (@n, @b, @u, @e)", conn);
            cmd.Parameters.AddWithValue("@n", NameBox.Text.Trim());
            cmd.Parameters.AddWithValue("@b", string.IsNullOrWhiteSpace(BarcodeBox.Text) ? DBNull.Value : (object)BarcodeBox.Text.Trim());
            cmd.Parameters.AddWithValue("@u", string.IsNullOrWhiteSpace(UnitBox.Text) ? "шт" : UnitBox.Text.Trim());
            cmd.Parameters.AddWithValue("@e", ExpiryCheck.IsChecked ?? false);
            cmd.ExecuteNonQuery();
            LoadData();
        }

        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsGrid.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите строку для изменения."); return; }
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { MessageBox.Show("Введите наименование товара."); return; }
            int id = Convert.ToInt32(row["id"]);
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "UPDATE products SET name=@n, barcode=@b, unit=@u, has_expiry=@e WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("@n",  NameBox.Text.Trim());
            cmd.Parameters.AddWithValue("@b",  string.IsNullOrWhiteSpace(BarcodeBox.Text) ? DBNull.Value : (object)BarcodeBox.Text.Trim());
            cmd.Parameters.AddWithValue("@u",  string.IsNullOrWhiteSpace(UnitBox.Text) ? "шт" : UnitBox.Text.Trim());
            cmd.Parameters.AddWithValue("@e",  ExpiryCheck.IsChecked ?? false);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            LoadData();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsGrid.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите строку для удаления."); return; }
            int id = Convert.ToInt32(row["id"]);
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand("DELETE FROM products WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            LoadData();
        }
    }
}
