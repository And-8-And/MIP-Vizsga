using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Windows.Forms;

// Varianta 1

namespace MIP_Vizsga
{
    public partial class Form1 : Form
    {
        private string jsonFile = "data_bookstore.json";
        private string jsonUrl = "https://cdn.shopify.com/s/files/1/0883/3282/8936/files/data_bookstore_final.json?v=1762418524";

        public Form1()
        {
            InitializeComponent();

            InitializeTabs();
        }

        // Json Class
        public class JsonAuthor { public string id { get; set; } public string name { get; set; } }
        public class JsonBook { public string isbn { get; set; } public string title { get; set; } public string authorId { get; set; } public int stock { get; set; } public double price { get; set; } }
        public class JsonCustomer { public string id { get; set; } public string name { get; set; } public string email { get; set; } }
        public class JsonOrderItem { public string isbn { get; set; } public int qty { get; set; } public double unitPrice { get; set; } public double discount { get; set; } }
        public class JsonOrder { public string id { get; set; } public string date { get; set; } public JsonCustomer customer { get; set; } public List<JsonOrderItem> items { get; set; } public string status { get; set; } }
        public class JsonPayment { public string id { get; set; } public string orderId { get; set; } public double amount { get; set; } public string method { get; set; } public bool captured { get; set; } }
        public class JsonData { public List<JsonAuthor> authors { get; set; } public List<JsonBook> books { get; set; } public List<JsonOrder> orders { get; set; } public List<JsonPayment> payments { get; set; } }

        // Database Class

        public class Author { public int Id { get; set; } public string Name { get; set; } }
        public class Book { public string Isbn { get; set; } public string Title { get; set; } public int AuthorId { get; set; } public int Stock { get; set; } }
        public class Customer { public int Id { get; set; } public string Name { get; set; } }
        public class Order { public int Id { get; set; } public int CustomerId { get; set; } public bool Paid { get; set; } }
        public class OrderItem { public int OrderId { get; set; } public string BookId { get; set; } public int Quantity { get; set; } public double UnitPrice { get; set; } public double Discount { get; set; } }
        public class Payment { public int Id { get; set; } public int OrderId { get; set; } public double Amount { get; set; } public string Method { get; set; } }


        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                DownloadJson();
                InitializeDatabase();
                ImportJsonData();

                LoadAllDataIntoDataGridView();

                MessageBox.Show("Adatok sikeresen importalva", "Siker", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hiba tortentt: " + ex.Message, "Hiba", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DownloadJson()
        {
            using (WebClient client = new WebClient())
            {
                client.DownloadFile(jsonUrl, jsonFile);
            }
        }

        private void LoadAllDataIntoDataGridView()
        {
            string connectionString = "Data Source=bookstore.db;Version=3;";
            DataTable combinedTable = new DataTable();
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string[] tables = { "Authors", "Books", "Customers", "Orders", "OrderItems", "Payments" };
                foreach (var table in tables)
                {
                    string query = $"SELECT * FROM {table}";
                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        SQLiteDataAdapter adapter = new SQLiteDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        foreach (DataColumn col in dt.Columns)
                        {
                            col.ColumnName = table + "_" + col.ColumnName;
                        }
                        combinedTable.Merge(dt, true, MissingSchemaAction.Add);
                    }
                }
                conn.Close();
            }
            dataGridViewBooks.DataSource = combinedTable;
        }

        private void InitializeDatabase()
        {
            string dbFile = "bookstore.db";
            if (!File.Exists(dbFile))
            {
                SQLiteConnection.CreateFile(dbFile);
            }
            string connectionString = "Data Source=" + dbFile + ";Version=3;";
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string[] createTableQueries = {
                    "CREATE TABLE IF NOT EXISTS Authors (Id TEXT PRIMARY KEY, Name TEXT, Country TEXT)",
                    "CREATE TABLE IF NOT EXISTS Books (Isbn TEXT PRIMARY KEY, Title TEXT, AuthorId TEXT, Price REAL, Stock INTEGER)",
                    "CREATE TABLE IF NOT EXISTS Customers (Id TEXT PRIMARY KEY, Name TEXT, Email TEXT)",
                    "CREATE TABLE IF NOT EXISTS Orders (Id TEXT PRIMARY KEY, CustomerId TEXT, Date TEXT, Status TEXT, Paid INTEGER)",
                    "CREATE TABLE IF NOT EXISTS OrderItems (Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderId TEXT, BookId TEXT, Quantity INTEGER, UnitPrice REAL, Discount REAL)",
                    "CREATE TABLE IF NOT EXISTS Payments (Id TEXT PRIMARY KEY, OrderId TEXT, Amount REAL, Method TEXT, Captured INTEGER)"
                };
                foreach (var query in createTableQueries)
                {
                    new SQLiteCommand(query, conn).ExecuteNonQuery();
                }
                conn.Close();
            }
        }

        private int TryParseId(string input, string prefixToRemove)
        {
            string cleanedInput = input.Replace(prefixToRemove, "");
            int result;
            if (int.TryParse(cleanedInput, out result))
            {
                return result;
            }
            return -1;
        }

        private bool IsCustomerExists(List<Customer> customers, int customerId)
        {
            foreach (var customer in customers)
            {
                if (customer.Id == customerId)
                {
                    return true;
                }
            }
            return false;
        }

        private void ImportJsonData()
        {
            if (!File.Exists(jsonFile)) return;
            string json = File.ReadAllText(jsonFile);
            JsonData jsonData;

            try
            {
                jsonData = JsonSerializer.Deserialize<JsonData>(json);
            }
            catch (Exception ex)
            {
                LogInvalidData("JSON parse error: " + ex.Message);
                return;
            }

            string connectionString = "Data Source=bookstore.db;Version=3;";

            var authors = new List<Author>();
            var books = new List<Book>();
            var customers = new List<Customer>();
            var orders = new List<Order>();
            var orderItems = new List<OrderItem>();
            var payments = new List<Payment>();

            // AUTHORS
            foreach (var a in jsonData.authors)
            {
                try
                {
                    int authorId = TryParseId(a.id, "A");
                    if (authorId != -1 && !string.IsNullOrEmpty(a.name))
                    {
                        authors.Add(new Author { Id = authorId, Name = a.name });
                    }
                    else
                    {
                        LogInvalidData($"Invalid author: {JsonSerializer.Serialize(a)}");
                    }
                }
                catch (Exception ex)
                {
                    LogInvalidData("Author parse error: " + ex.Message);
                }
            }

            // BOOKS
            foreach (var b in jsonData.books)
            {
                try
                {
                    int authorId = TryParseId(b.authorId, "A");
                    if (!string.IsNullOrEmpty(b.isbn) && authorId != -1 && b.price >= 0)
                    {
                        books.Add(new Book
                        {
                            Isbn = b.isbn,
                            Title = b.title,
                            AuthorId = authorId,
                            Stock = b.stock
                        });
                    }
                    else
                    {
                        LogInvalidData($"Invalid book: {JsonSerializer.Serialize(b)}");
                    }
                }
                catch (Exception ex)
                {
                    LogInvalidData("Book parse error: " + ex.Message);
                }
            }

            // CUSTOMERS
            foreach (var o in jsonData.orders)
            {
                try
                {
                    if (o.customer == null) continue;
                    int customerId = TryParseId(o.customer.id, "C-");
                    if (customerId != -1 && !IsCustomerExists(customers, customerId))
                    {
                        customers.Add(new Customer
                        {
                            Id = customerId,
                            Name = o.customer.name
                        });
                    }
                    else
                    {
                        LogInvalidData($"Invalid customer: {JsonSerializer.Serialize(o.customer)}");
                    }
                }
                catch (Exception ex)
                {
                    LogInvalidData("Customer parse error: " + ex.Message);
                }
            }

            // ORDERS
            foreach (var o in jsonData.orders)
            {
                try
                {
                    int orderId = TryParseId(o.id, "O");
                    int customerId = TryParseId(o.customer.id, "C-");
                    if (orderId != -1 && customerId != -1)
                    {
                        orders.Add(new Order
                        {
                            Id = orderId,
                            CustomerId = customerId,
                            Paid = o.status == "PAID"
                        });
                    }
                    else
                    {
                        LogInvalidData($"Invalid order: {JsonSerializer.Serialize(o)}");
                    }
                }
                catch (Exception ex)
                {
                    LogInvalidData("Order parse error: " + ex.Message);
                }
            }

            // ORDER ITEMS
            foreach (var o in jsonData.orders)
            {
                try
                {
                    int orderId = TryParseId(o.id, "O");
                    if (orderId != -1)
                    {
                        foreach (var i in o.items)
                        {
                            try
                            {
                                if (!string.IsNullOrEmpty(i.isbn))
                                {
                                    orderItems.Add(new OrderItem
                                    {
                                        OrderId = orderId,
                                        BookId = i.isbn,
                                        Quantity = i.qty,
                                        UnitPrice = i.unitPrice,
                                        Discount = i.discount
                                    });
                                }
                                else
                                {
                                    LogInvalidData($"Invalid order item: {JsonSerializer.Serialize(i)}");
                                }
                            }
                            catch (Exception exInner)
                            {
                                LogInvalidData("Order item parse error: " + exInner.Message);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogInvalidData("Order loop error: " + ex.Message);
                }
            }

            // PAYMENTS
            foreach (var p in jsonData.payments)
            {
                try
                {
                    int paymentId = TryParseId(p.id, "P-");
                    int paymentOrderId = TryParseId(p.orderId, "O");
                    if (paymentId != -1 && paymentOrderId != -1)
                    {
                        payments.Add(new Payment
                        {
                            Id = paymentId,
                            OrderId = paymentOrderId,
                            Amount = p.amount,
                            Method = p.method
                        });
                    }
                    else
                    {
                        LogInvalidData($"Invalid payment: {JsonSerializer.Serialize(p)}");
                    }
                }
                catch (Exception ex)
                {
                    LogInvalidData("Payment parse error: " + ex.Message);
                }
            }

            // DATABASE INSERT
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                using (SQLiteTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // Authors
                        foreach (var author in authors)
                        {
                            var cmd = new SQLiteCommand(
                                "INSERT OR IGNORE INTO Authors (Id, Name) VALUES (@Id, @Name)",
                                conn, transaction);
                            cmd.Parameters.AddWithValue("@Id", "A" + author.Id);
                            cmd.Parameters.AddWithValue("@Name", author.Name);
                            cmd.ExecuteNonQuery();
                        }

                        // Books
                        foreach (var book in books)
                        {
                            var cmd = new SQLiteCommand(
                                "INSERT OR IGNORE INTO Books (Isbn, Title, AuthorId, Stock) VALUES (@Isbn, @Title, @AuthorId, @Stock)",
                                conn, transaction);
                            cmd.Parameters.AddWithValue("@Isbn", book.Isbn);
                            cmd.Parameters.AddWithValue("@Title", book.Title);
                            cmd.Parameters.AddWithValue("@AuthorId", "A" + book.AuthorId);
                            cmd.Parameters.AddWithValue("@Stock", book.Stock);
                            cmd.ExecuteNonQuery();
                        }

                        // Customers
                        foreach (var customer in customers)
                        {
                            var cmd = new SQLiteCommand(
                                "INSERT OR IGNORE INTO Customers (Id, Name) VALUES (@Id, @Name)",
                                conn, transaction);
                            cmd.Parameters.AddWithValue("@Id", "C-" + customer.Id);
                            cmd.Parameters.AddWithValue("@Name", customer.Name);
                            cmd.ExecuteNonQuery();
                        }

                        // Orders
                        foreach (var order in orders)
                        {
                            var cmd = new SQLiteCommand(
                                "INSERT OR IGNORE INTO Orders (Id, CustomerId, Paid) VALUES (@Id, @CustomerId, @Paid)",
                                conn, transaction);
                            cmd.Parameters.AddWithValue("@Id", "O" + order.Id);
                            cmd.Parameters.AddWithValue("@CustomerId", "C-" + order.CustomerId);
                            cmd.Parameters.AddWithValue("@Paid", order.Paid ? 1 : 0);
                            cmd.ExecuteNonQuery();
                        }

                        // Order Items
                        foreach (var item in orderItems)
                        {
                            var cmd = new SQLiteCommand(
                                "INSERT INTO OrderItems (OrderId, BookId, Quantity, UnitPrice, Discount) VALUES (@OrderId, @BookId, @Qty, @UnitPrice, @Discount)",
                                conn, transaction);
                            cmd.Parameters.AddWithValue("@OrderId", "O" + item.OrderId);
                            cmd.Parameters.AddWithValue("@BookId", item.BookId);
                            cmd.Parameters.AddWithValue("@Qty", item.Quantity);
                            cmd.Parameters.AddWithValue("@UnitPrice", item.UnitPrice);
                            cmd.Parameters.AddWithValue("@Discount", item.Discount);
                            cmd.ExecuteNonQuery();
                        }

                        // Payments
                        foreach (var payment in payments)
                        {
                            var cmd = new SQLiteCommand(
                                "INSERT OR IGNORE INTO Payments (Id, OrderId, Amount, Method) VALUES (@Id, @OrderId, @Amount, @Method)",
                                conn, transaction);
                            cmd.Parameters.AddWithValue("@Id", "P-" + payment.Id);
                            cmd.Parameters.AddWithValue("@OrderId", "O" + payment.OrderId);
                            cmd.Parameters.AddWithValue("@Amount", payment.Amount);
                            cmd.Parameters.AddWithValue("@Method", payment.Method);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show("Hiba az adatok importálása közben: " + ex.Message, "Hiba",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            GenerateSalesReport();
        }

        private void GenerateSalesReport()
        {
            string connectionString = "Data Source=bookstore.db;Version=3;";
            double totalSales = 0;
            string bestSellingBook = "";
            int bestSellingQty = 0;
            List<(string Title, int Stock)> lowStockBooks = new List<(string, int)>();

            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();

                string salesQuery = "SELECT SUM(Quantity * UnitPrice) FROM OrderItems";
                using (SQLiteCommand cmd = new SQLiteCommand(salesQuery, conn))
                {
                    object result = cmd.ExecuteScalar();
                    if (result != DBNull.Value && result != null)
                        totalSales = Convert.ToDouble(result);
                }

                string bestSellerQuery = @"SELECT B.Title, SUM(OI.Quantity) AS SoldQty
                                   FROM OrderItems OI
                                   JOIN Books B ON OI.BookId = B.Isbn
                                   GROUP BY B.Title
                                   ORDER BY SoldQty DESC LIMIT 1";
                using (SQLiteCommand cmd = new SQLiteCommand(bestSellerQuery, conn))
                using (SQLiteDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        bestSellingBook = reader["Title"].ToString();
                        bestSellingQty = Convert.ToInt32(reader["SoldQty"]);
                    }
                }

                string lowStockQuery = "SELECT Title, Stock FROM Books WHERE Stock < 5";
                using (SQLiteCommand cmd = new SQLiteCommand(lowStockQuery, conn))
                using (SQLiteDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lowStockBooks.Add((reader["Title"].ToString(), Convert.ToInt32(reader["Stock"])));
                    }
                }

                conn.Close();
            }

            string reportText = $"BOOKVERSE REPORT ({DateTime.Now.Year})\n";
            reportText += "=======================\n";
            reportText += $"Total sales: {totalSales:F2} EUR\n";
            reportText += "Books below stock threshold (5):\n";
            foreach (var (title, stock) in lowStockBooks)
            {
                reportText += $"- {title} ({stock} left)\n";
            }
            reportText += $"Best-selling: {bestSellingBook} ({bestSellingQty} units sold)\n";

            File.WriteAllText("sales_report.txt", reportText);

            if (richTextBox1 != null)
            {
                richTextBox1.Text = reportText;
                tabControl1.SelectedTab = tabPage2;
            }
        }


        private void dataGridViewBooks_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void comboBoxTables_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void buttonSearch_Click(object sender, EventArgs e)
        {
            string searchText = textBoxSearch.Text.Trim();
            string connectionString = "Data Source=bookstore.db;Version=3;";

            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT * FROM Books WHERE Title LIKE @Search OR Isbn LIKE @Search";
                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Search", "%" + searchText + "%");
                    SQLiteDataAdapter adapter = new SQLiteDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    dataGridViewBooks.DataSource = dt;
                }
                conn.Close();
            }
        }

        private void buttonRestock_Click(object sender, EventArgs e)
        {
            if (dataGridViewBooks.CurrentRow == null)
            {
                MessageBox.Show("Valassz ki egy konyvet", "Figyelmeztetes", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string isbn = dataGridViewBooks.CurrentRow.Cells["Isbn"].Value.ToString();
            string connectionString = "Data Source=bookstore.db;Version=3;";

            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string updateQuery = "UPDATE Books SET Stock = Stock + 10 WHERE Isbn = @Isbn";
                using (SQLiteCommand cmd = new SQLiteCommand(updateQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Isbn", isbn);
                    cmd.ExecuteNonQuery();
                }
                conn.Close();
            }

            MessageBox.Show("Keszlet novelve +10-el", "Siker", MessageBoxButtons.OK, MessageBoxIcon.Information);

            buttonSearch_Click(null, null);
        }

        private void LogInvalidData(string message)
        {
            File.AppendAllText("invalid_bookstore.txt", DateTime.Now + " - " + message + Environment.NewLine);
        }

        private void InitializeTabs()
        {
            TabControl tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;

            TabPage tabView = new TabPage("View");
            DataGridView dgv = new DataGridView();
            dgv.Dock = DockStyle.Fill;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            tabView.Controls.Add(dgv);

            TabPage tabReport = new TabPage("Sales Report");
            RichTextBox rtb = new RichTextBox();
            rtb.Dock = DockStyle.Fill;
            rtb.ReadOnly = true;
            rtb.BackColor = Color.WhiteSmoke;
            tabReport.Controls.Add(rtb);

            tabControl.TabPages.Add(tabView);
            tabControl.TabPages.Add(tabReport);

            this.Controls.Add(tabControl);
        }

        private void richTextBox1_TextChanged(object sender, EventArgs e)
        {

        }
    }
}