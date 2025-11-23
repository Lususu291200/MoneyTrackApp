using System;
using System.Linq;
using System.Windows.Forms;
using MoneyTrack.Data;
using MoneyTrack.Forms;
using MoneyTrack.Models;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        string connectionString = DatabaseConfig.GetConnectionString();

        // 1. Chọn Book
        using (var bookForm = new BooksForm(connectionString))
        {
            if (bookForm.ShowDialog() != DialogResult.OK)
                return;

            // 2. Load toàn bộ books vào AppData
            var bookLoader = new BookDataHandler(AppData.Instance, connectionString);
            var books = bookLoader.LoadAllBooksForUi();
            AppData.Instance.SetBooks(books);

            // 3. Set CurrentBook đúng bản từ list (không dùng bản clone trong booksForm)
            AppData.Instance.CurrentBook = books.First(b => b.BookID == bookForm.SelectedBook.BookID);
        }

        // 4. Load Transaction + Budget + RecurringBudget + Categories
        var manager = new DataManager(connectionString);
        manager.AddHandler(new TransactionDataHandler(AppData.Instance));
        manager.AddHandler(new BudgetDataHandler(AppData.Instance));
        manager.AddHandler(new RecurringBudgetDataHandler(AppData.Instance));
        manager.AddHandler(new CategoryDataHandler(AppData.Instance));

        manager.LoadAll();

        // 5. Start main app
        Application.Run(new SokatsuForm());
    }
}