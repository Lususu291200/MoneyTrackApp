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

        using (BooksForm bookForm = new BooksForm(connectionString))
        {
            if (bookForm.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            BookDataHandler bookLoader = new BookDataHandler(AppData.Instance, connectionString);
            var books = bookLoader.LoadAllBooksForUi();
            AppData.Instance.SetBooks(books);

            AppData.Instance.CurrentBook =
                books.First(b => b.BookID == bookForm.SelectedBook.BookID);
        }

        DataManager manager = new DataManager(connectionString);
        manager.AddHandler(new TransactionDataHandler(AppData.Instance));
        manager.AddHandler(new BudgetDataHandler(AppData.Instance));
        manager.AddHandler(new RecurringBudgetDataHandler(AppData.Instance));
        manager.AddHandler(new CategoryDataHandler(AppData.Instance));
        manager.AddHandler(new FixedAmountDataHandler(AppData.Instance));

        manager.LoadAll();

        Application.Run(new SokatsuForm());
    }
}