using System;
using System.Data;
using System.Windows;
using Npgsql;

namespace WarehouseApp
{
    public partial class InventoryWindow : Window
    {
        private readonly DatabaseConnection db = new();
        private int currentSessionId = -1;

        public InventoryWindow()
        {
            InitializeComponent();
        }

        private void LoadSessionButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(SessionIdBox.Text, out int sid)) { MessageBox.Show("Введите корректный ID сессии."); return; }
            currentSessionId = sid;
            LoadSessionData(sid);
        }

        private void LoadSessionData(int sid)
        {
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "SELECT ii.id, c.code AS \"Ячейка\", p.name AS \"Товар\", " +
                "ii.expected_qty AS \"Ожидаемое\", ii.actual_qty AS \"Фактическое\", " +
                "ii.discrepancy AS \"Расхождение\" " +
                "FROM inventory_items ii " +
                "JOIN cells c ON ii.cell_id = c.id " +
                "JOIN products p ON ii.product_id = p.id " +
                "WHERE ii.session_id = @s ORDER BY ii.id", conn);
            cmd.Parameters.AddWithValue("@s", sid);
            var adapter = new NpgsqlDataAdapter(cmd);
            var table = new DataTable();
            adapter.Fill(table);
            InvGrid.ItemsSource = table.DefaultView;

            // Статус сессии
            var sc = new NpgsqlCommand("SELECT status FROM inventory_sessions WHERE id=@s", conn);
            sc.Parameters.AddWithValue("@s", sid);
            var status = sc.ExecuteScalar()?.ToString() ?? "—";
            StatusLabel.Content = $"Статус: {status}";
        }

        private void NewSessionButton_Click(object sender, RoutedEventArgs e)
        {
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "INSERT INTO inventory_sessions (session_date, operator) VALUES (CURRENT_DATE, 'Оператор') RETURNING id", conn);
            currentSessionId = (int)cmd.ExecuteScalar()!;
            SessionIdBox.Text = currentSessionId.ToString();
            LoadSessionData(currentSessionId);
            MessageBox.Show($"Создана новая сессия ID={currentSessionId}");
        }

        private void CloseSessionButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentSessionId < 0) { MessageBox.Show("Нет активной сессии."); return; }
            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand("UPDATE inventory_sessions SET status='closed' WHERE id=@s", conn);
            cmd.Parameters.AddWithValue("@s", currentSessionId);
            cmd.ExecuteNonQuery();
            StatusLabel.Content = "Статус: closed";
            MessageBox.Show("Сессия закрыта.");
        }

        private void AddItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentSessionId < 0) { MessageBox.Show("Сначала создайте или загрузите сессию."); return; }
            if (!int.TryParse(CellIdBox.Text,    out int cellId))     { MessageBox.Show("Введите корректный ID ячейки."); return; }
            if (!int.TryParse(ProductIdBox.Text, out int productId))  { MessageBox.Show("Введите корректный ID товара."); return; }
            if (!int.TryParse(ExpectedBox.Text,  out int expected))   { MessageBox.Show("Введите ожидаемое количество."); return; }
            if (!int.TryParse(ActualBox.Text,    out int actual))     { MessageBox.Show("Введите фактическое количество."); return; }

            using var conn = db.GetConnection();
            conn.Open();
            var cmd = new NpgsqlCommand(
                "INSERT INTO inventory_items (session_id, cell_id, product_id, expected_qty, actual_qty) " +
                "VALUES (@s, @c, @p, @e, @a)", conn);
            cmd.Parameters.AddWithValue("@s", currentSessionId);
            cmd.Parameters.AddWithValue("@c", cellId);
            cmd.Parameters.AddWithValue("@p", productId);
            cmd.Parameters.AddWithValue("@e", expected);
            cmd.Parameters.AddWithValue("@a", actual);
            cmd.ExecuteNonQuery();
            LoadSessionData(currentSessionId);
        }
    }
}
