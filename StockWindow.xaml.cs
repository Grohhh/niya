using System;
using System.Data;
using System.Windows;
using Npgsql;

namespace WarehouseApp
{
    public partial class StockWindow : Window
    {
        private readonly DatabaseConnection db = new();

        public StockWindow()
        {
            InitializeComponent();
            LoadData(fifo: true);
        }

        private void ShowButton_Click(object sender, RoutedEventArgs e)
        {
            LoadData(FifoRadio.IsChecked == true);
        }

        private void LoadData(bool fifo)
        {
            // FIFO — сортировка по дате поступления ASC
            // FEFO — сортировка по сроку годности ASC (NULL последние)
            string order = fifo
                ? "b.received_date ASC, b.id ASC"
                : "b.expiry_date ASC NULLS LAST, b.received_date ASC";

            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                $"SELECT b.id, p.name AS \"Товар\", p.barcode AS \"Штрихкод\", " +
                $"c.code AS \"Ячейка\", b.batch_number AS \"Партия\", " +
                $"b.quantity AS \"Остаток\", b.received_date AS \"Дата поступления\", " +
                $"b.expiry_date AS \"Срок годности\", b.is_active AS \"Активна\" " +
                $"FROM batches b " +
                $"JOIN products p ON b.product_id = p.id " +
                $"JOIN cells c ON b.cell_id = c.id " +
                $"WHERE b.is_active = TRUE " +
                $"ORDER BY {order}", conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var table = new DataTable();
            adapter.Fill(table);
            StockGrid.ItemsSource = table.DefaultView;
        }

        private void AddBatchButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(ProductIdBox.Text, out int pid)) { MessageBox.Show("Введите корректный ID товара."); return; }
            if (!int.TryParse(CellIdBox.Text,   out int cid)) { MessageBox.Show("Введите корректный ID ячейки."); return; }
            if (!int.TryParse(QtyBox.Text,       out int qty)) { MessageBox.Show("Введите корректное количество."); return; }

            using var conn = db.GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                var cmd = new NpgsqlCommand(
                    "INSERT INTO batches (product_id, cell_id, batch_number, quantity, expiry_date) " +
                    "VALUES (@p, @c, @bn, @q, @e) RETURNING id", conn, tx);
                cmd.Parameters.AddWithValue("@p",  pid);
                cmd.Parameters.AddWithValue("@c",  cid);
                cmd.Parameters.AddWithValue("@bn", string.IsNullOrWhiteSpace(BatchNumBox.Text) ? DBNull.Value : (object)BatchNumBox.Text.Trim());
                cmd.Parameters.AddWithValue("@q",  qty);
                cmd.Parameters.AddWithValue("@e",  ExpiryPicker.SelectedDate.HasValue ? (object)ExpiryPicker.SelectedDate.Value : DBNull.Value);
                int batchId = (int)cmd.ExecuteScalar()!;

                // Фиксируем движение прихода
                var mv = new NpgsqlCommand(
                    "INSERT INTO movements (batch_id, movement_type, quantity, operator) VALUES (@b, 'receipt', @q, 'Оператор')", conn, tx);
                mv.Parameters.AddWithValue("@b", batchId);
                mv.Parameters.AddWithValue("@q", qty);
                mv.ExecuteNonQuery();

                tx.Commit();
                LoadData(FifoRadio.IsChecked == true);
            }
            catch (Exception ex)
            {
                tx.Rollback();
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void DeleteBatchButton_Click(object sender, RoutedEventArgs e)
        {
            if (StockGrid.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите партию для удаления."); return; }
            int id = Convert.ToInt32(row["id"]);
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand("UPDATE batches SET is_active=FALSE WHERE id=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            LoadData(FifoRadio.IsChecked == true);
        }
    }
}
