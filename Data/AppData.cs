using MoneyTrack.Forms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MoneyTrack.Models
{
    /// <summary>
    /// アプリ全体のデータを保持・管理するシングルトン。
    /// 各ブック、月、カテゴリなどの情報をメモリ上にキャッシュする。
    /// </summary>
    public sealed class AppData
    {
        // --- Singleton本体 ---
        private static readonly Lazy<AppData> _instance =
            new Lazy<AppData>(() => new AppData());

        /// <summary>
        /// インスタンスを取得します。
        /// </summary>
        public static AppData Instance
        {
            get { return _instance.Value; }
        }

        // --- コンストラクタ（外部からの生成禁止）---
        private AppData()
        {
            this.Books = new List<BookRec>{ new BookRec { BookID = 1, Name = "" } };
            CurrentBook = Books[0];
            this.Categories = new Dictionary<int, CategoryRec>();
        }

        // --- プロパティ ---

        /// <summary>
        /// ブック一覧。
        /// </summary>
        public List<BookRec> Books { get; private set; }

        /// <summary>
        /// カテゴリ一覧。
        /// </summary>
        public Dictionary<int, CategoryRec> Categories { get; private set; }

        /// <summary>
        /// Test, need delete
        /// </summary>
        public void SetCategories()
        {
            // --- テスト用カテゴリデータ（ダミー） ---
            this.Categories[0] = new CategoryRec { Id = 0, Name = "(未選択)", Type = TransactionRec.TransactionType.Expense };
            this.Categories[1] = new CategoryRec { Id = 1, Name = "食費", Type = TransactionRec.TransactionType.Expense };
            this.Categories[2] = new CategoryRec { Id = 2, Name = "交通費", Type = TransactionRec.TransactionType.Expense };
            this.Categories[3] = new CategoryRec { Id = 3, Name = "光熱費", Type = TransactionRec.TransactionType.Expense };
            this.Categories[4] = new CategoryRec { Id = 4, Name = "給料", Type = TransactionRec.TransactionType.Income };
            this.Categories[5] = new CategoryRec { Id = 5, Name = "副収入", Type = TransactionRec.TransactionType.Income };
        }

        /// <summary>
        /// 現在アクティブなブック。
        /// </summary>
        public BookRec CurrentBook { get; set; }

        /// <summary>
        /// すべてのデータをクリア。
        /// （ログアウトや再読み込み時に使用）
        /// </summary>
        public void ClearAll()
        {
            this.Books.Clear();
            this.Categories.Clear();
            this.CurrentBook = null;
        }
    }
}
