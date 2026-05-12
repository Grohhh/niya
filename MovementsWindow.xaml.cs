using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Npgsql;

namespace WarehouseApp
{
    public partial class MovementsWindow : Window
    {
        private readonly DatabaseConnection db = new();

        public MovementsWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "SELECT m.id, p.name AS \"Товар\", c.code AS \"Ячейка\", " +
                "m.movement_type AS \"Тип движения\", m.quantity AS \"Кол-во\", " +
                "m.movement_date AS \"Дата\", m.operator AS \"Оператор\", m.notes AS \"Примечание\" " +
                "FROM movements m " +
                "JOIN batches b ON m.batch_id = b.id " +
                "JOIN products p ON b.product_id = p.id " +
                "JOIN cells c ON b.cell_id = c.id " +
                "ORDER BY m.movement_date DESC", conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var table = new DataTable();
            adapter.Fill(table);
            MovGrid.ItemsSource = table.DefaultView;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(BatchIdBox.Text, out int batchId)) { MessageBox.Show("Введите корректный ID партии."); return; }
            if (!int.TryParse(QtyBox.Text,     out int qty))     { MessageBox.Show("Введите корректное количество."); return; }
            string movType = (TypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "receipt";

            using var conn = db.GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                var cmd = new NpgsqlCommand(
                    "INSERT INTO movements (batch_id, movement_type, quantity, operator) VALUES (@b, @t, @q, @o)", conn, tx);
                cmd.Parameters.AddWithValue("@b", batchId);
                cmd.Parameters.AddWithValue("@t", movType);
                cmd.Parameters.AddWithValue("@q", qty);
                cmd.Parameters.AddWithValue("@o", string.IsNullOrWhiteSpace(OperatorBox.Text) ? "Оператор" : OperatorBox.Text.Trim());
                cmd.ExecuteNonQuery();

                // Корректируем остаток партии
                int delta = movType == "shipment" ? -qty : qty;
                var upd = new NpgsqlCommand("UPDATE batches SET quantity = quantity + @d WHERE id = @b", conn, tx);
                upd.Parameters.AddWithValue("@d", delta);
                upd.Parameters.AddWithValue("@b", batchId);
                upd.ExecuteNonQuery();

                tx.Commit();
                LoadData();
            }
            catch (Exception ex)
            {
                tx.Rollback();
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }
    }
}
