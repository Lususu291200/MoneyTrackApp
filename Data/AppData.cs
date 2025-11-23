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
            this.Books = new List<BookRec>();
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
        public void SetBooks(List<BookRec> books)
        {
            this.Books = books;
        }
    }
}
