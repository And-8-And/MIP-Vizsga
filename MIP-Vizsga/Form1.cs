using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SQLite;
using System.IO;
using System.Net;

//Varianta 1

namespace MIP_Vizsga
{
    public partial class Form1 : Form
    {
        private string jsonFile = "data_bookstore.json";
        private string jsonUrl = "https://cdn.shopify.com/s/files/1/0883/3282/8936/files/data_bookstore_final.json?v=1762418524";

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                DownloadJson();

                MessageBox.Show("JSON file downloaded successfully", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error downloading JSON: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DownloadJson()
        {
            using (WebClient client = new WebClient())
            {
                client.DownloadFile(jsonUrl, jsonFile);
            }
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

                string createAuthors = "CREATE TABLE IF NOT EXISTS Authors (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT)";
                string createBooks = "CREATE TABLE IF NOT EXISTS Books (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title TEXT, AuthorId INTEGER, Stock INTEGER)";
                string createCustomers = "CREATE TABLE IF NOT EXISTS Customers (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT)";
                string createOrders = "CREATE TABLE IF NOT EXISTS Orders (Id INTEGER PRIMARY KEY AUTOINCREMENT, CustomerId INTEGER, Paid INTEGER)";
                string createOrderItems = "CREATE TABLE IF NOT EXISTS OrderItems (Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderId INTEGER, BookId INTEGER, Quantity INTEGER, UnitPrice REAL, Discount REAL)";
                string createPayments = "CREATE TABLE IF NOT EXISTS Payments (Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderId INTEGER, Amount REAL, Method TEXT)";

                SQLiteCommand cmd = new SQLiteCommand(createAuthors, conn);
                cmd.ExecuteNonQuery();

                cmd = new SQLiteCommand(createBooks, conn);
                cmd.ExecuteNonQuery();

                cmd = new SQLiteCommand(createCustomers, conn);
                cmd.ExecuteNonQuery();

                cmd = new SQLiteCommand(createOrders, conn);
                cmd.ExecuteNonQuery();

                cmd = new SQLiteCommand(createOrderItems, conn);
                cmd.ExecuteNonQuery();

                cmd = new SQLiteCommand(createPayments, conn);
                cmd.ExecuteNonQuery();

                conn.Close();
            }
        }
    }
}
