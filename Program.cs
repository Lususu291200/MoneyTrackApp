using System;
using System.Linq;
using System.Windows.Forms;
using MoneyTrack.Data;
using MoneyTrack.Forms;
using MoneyTrack.Models;

internal static class Program
{
    #region エントリポイント

    /// <summary>
    /// アプリケーションのエントリポイント。
    /// ブック選択 → データ読み込み → 集計画面表示を繰り返す。
    /// </summary>
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // DB接続文字列を取得
        string connectionString = DatabaseConfig.GetConnectionString();

        // ブック選択とメイン画面表示をループさせる
        while (true)
        {
            // 1. ブック選択画面を表示
            using (BooksForm bookForm = new BooksForm(connectionString))
            {
                if (bookForm.ShowDialog() != DialogResult.OK)
                {
                    // キャンセルまたは閉じた場合はアプリを終了
                    return;
                }

                // 選択されたブックを AppData に反映
                BookDataHandler bookLoader = new BookDataHandler(AppData.Instance, connectionString);
                var books = bookLoader.LoadAllBooksForUi();
                AppData.Instance.SetBooks(books);

                AppData.Instance.CurrentBook =
                    books.First(b => b.BookID == bookForm.SelectedBook.BookID);
            }

            // 2. 選択されたブックの各種データを一括読み込み
            DataManager manager = new DataManager(connectionString);
            manager.AddHandler(new TransactionDataHandler(AppData.Instance));
            manager.AddHandler(new BudgetDataHandler(AppData.Instance));
            manager.AddHandler(new RecurringBudgetDataHandler(AppData.Instance));
            manager.AddHandler(new CategoryDataHandler(AppData.Instance));
            manager.AddHandler(new FixedAmountDataHandler(AppData.Instance));
            manager.LoadAll();

            // 3. 集計・入力用のメイン画面を表示
            using (var sokatsu = new SokatsuForm())
            {
                var dialogResult = sokatsu.ShowDialog();

                // メイン画面からアプリ終了指示があった場合は終了
                if (dialogResult == DialogResult.Abort)
                {
                    return;
                }

                // それ以外（OK / Cancel など）の場合は
                // ループ先頭に戻り、再度ブック選択画面を表示する
            }
        }
    }

    #endregion
}