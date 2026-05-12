using System;
using System.Data;
using System.Windows;
using Npgsql;

namespace WarehouseApp
{
    public partial class ZonesWindow : Window
    {
        private readonly DatabaseConnection db = new();

        public ZonesWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "SELECT id, name AS \"Название\", description AS \"Описание\" FROM zones ORDER BY id", conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var table = new DataTable();
            adapter.Fill(table);
            ZonesGrid.ItemsSource = table.DefaultView;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { MessageBox.Show("Введите название зоны."); return; }
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand("INSERT INTO zones (name, description) VALUES (@n, @d)", conn);
            cmd.Parameters.AddWithValue("@n", NameBox.Text.Trim());
            cmd.Parameters.AddWithValue("@d", string.IsNullOrWhiteSpace(DescBox.Text) ? DBNull.Value : (object)DescBox.Text.Trim());
            cmd.ExecuteNonQuery();
            LoadData();
        }

        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            if (ZonesGrid.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите строку для изменения."); return; }
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { MessageBox.Show("Введите название зоны."); return; }
            int id = Convert.ToInt32(row["id"]);
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand("UPDATE zones SET name=@n, description=@d WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("@n",  NameBox.Text.Trim());
            cmd.Parameters.AddWithValue("@d",  string.IsNullOrWhiteSpace(DescBox.Text) ? DBNull.Value : (object)DescBox.Text.Trim());
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            LoadData();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (ZonesGrid.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите строку для удаления."); return; }
            int id = Convert.ToInt32(row["id"]);
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand("DELETE FROM zones WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            LoadData();
        }
    }
}
