using System;
using System.Windows.Forms;
using MoneyTrack.Forms;
using MoneyTrack.Data;
using MoneyTrack.Models;
using Microsoft.Data.Sqlite;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        string connectionString = DatabaseConfig.GetConnectionString();

        // --- 1. ブック選択画面を表示 ---
        using (var bookForm = new BooksForm(connectionString))
        {
            if (bookForm.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            // 選択されたブックを設定
            AppData.Instance.CurrentBook = bookForm.SelectedBook;
        }

        // --- 2. トランザクションと予算データをハンドラ経由で読み込む ---
        var dataManager = new DataManager(connectionString);
        dataManager.AddHandler(new TransactionDataHandler(AppData.Instance));
        dataManager.AddHandler(new BudgetDataHandler(AppData.Instance));

        // BookID に紐づく全データを読み込む
        dataManager.LoadAll();
        AppData.Instance.SetCategories();

        // --- 3. 総括画面を起動 ---
        Application.Run(new SokatsuForm());
    }
}
