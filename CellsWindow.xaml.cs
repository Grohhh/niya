using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace WarehouseApp
{
    public partial class CellsWindow : Window
    {
        private readonly DatabaseConnection db = new();

        public CellsWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "SELECT c.id, z.name AS \"Зона\", c.code AS \"Код\", " +
                "c.max_capacity AS \"Ёмкость\", c.cell_type AS \"Тип\" " +
                "FROM cells c JOIN zones z ON c.zone_id = z.id ORDER BY c.id", conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var table = new DataTable();
            adapter.Fill(table);
            CellsGrid.ItemsSource = table.DefaultView;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(ZoneIdBox.Text, out int zoneId)) { MessageBox.Show("Введите корректный ID зоны."); return; }
            if (string.IsNullOrWhiteSpace(CodeBox.Text)) { MessageBox.Show("Введите код ячейки."); return; }
            if (!int.TryParse(CapacityBox.Text, out int cap)) { MessageBox.Show("Введите корректную ёмкость."); return; }
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "INSERT INTO cells (zone_id, code, max_capacity, cell_type) VALUES (@z, @c, @m, @t)", conn);
            cmd.Parameters.AddWithValue("@z", zoneId);
            cmd.Parameters.AddWithValue("@c", CodeBox.Text.Trim());
            cmd.Parameters.AddWithValue("@m", cap);
            cmd.Parameters.AddWithValue("@t", (TypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "standard");
            cmd.ExecuteNonQuery();
            LoadData();
        }

        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            if (CellsGrid.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите строку для изменения."); return; }
            if (!int.TryParse(ZoneIdBox.Text, out int zoneId)) { MessageBox.Show("Введите корректный ID зоны."); return; }
            if (!int.TryParse(CapacityBox.Text, out int cap))  { MessageBox.Show("Введите корректную ёмкость."); return; }
            int id = Convert.ToInt32(row["id"]);
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "UPDATE cells SET zone_id=@z, code=@c, max_capacity=@m, cell_type=@t WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("@z",  zoneId);
            cmd.Parameters.AddWithValue("@c",  CodeBox.Text.Trim());
            cmd.Parameters.AddWithValue("@m",  cap);
            cmd.Parameters.AddWithValue("@t",  (TypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "standard");
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            LoadData();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (CellsGrid.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите строку для удаления."); return; }
            int id = Convert.ToInt32(row["id"]);
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand("DELETE FROM cells WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            LoadData();
        }
    }
}
