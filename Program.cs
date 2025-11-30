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

        string cs = DatabaseConfig.GetConnectionString();

        while (true)
        {
            // 1. Hiện BooksForm
            using (BooksForm bookForm = new BooksForm(cs))
            {
                if (bookForm.ShowDialog() != DialogResult.OK)
                {
                    // Người dùng ấn Cancel tại màn sách → thoát ứng dụng
                    return;
                }

                // Load book được chọn
                BookDataHandler bookLoader = new BookDataHandler(AppData.Instance, cs);
                var books = bookLoader.LoadAllBooksForUi();
                AppData.Instance.SetBooks(books);

                AppData.Instance.CurrentBook =
                    books.First(b => b.BookID == bookForm.SelectedBook.BookID);
            }

            // 2. Load AppData
            DataManager manager = new DataManager(cs);
            manager.AddHandler(new TransactionDataHandler(AppData.Instance));
            manager.AddHandler(new BudgetDataHandler(AppData.Instance));
            manager.AddHandler(new RecurringBudgetDataHandler(AppData.Instance));
            manager.AddHandler(new CategoryDataHandler(AppData.Instance));
            manager.AddHandler(new FixedAmountDataHandler(AppData.Instance));
            manager.LoadAll();

            // 3. Mở SokatsuForm
            using (var sokatsu = new SokatsuForm())
            {
                var dialogResult = sokatsu.ShowDialog();

                // Nếu SokatsuForm muốn thoát app → break
                if (dialogResult == DialogResult.Abort)
                {
                    return;
                }

                // Nếu SokatsuForm chỉ đóng bình thường → quay lại vòng lặp → hiện lại BooksForm
                // Không cần làm gì thêm
            }
        }
    }
}