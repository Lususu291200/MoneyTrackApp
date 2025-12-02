using System;
using System.Collections.Generic;

namespace MoneyTrack.Models
{
    /// <summary>
    /// アプリ全体のデータを保持・管理するシングルトン。
    /// ブック・カテゴリ・現在選択中のブックなどをメモリ上にキャッシュする。
    /// </summary>
    public sealed class AppData
    {
        #region シングルトン実装

        /// <summary>
        /// AppData シングルトンのインスタンスを遅延初期化するためのフィールド。
        /// </summary>
        private static readonly Lazy<AppData> _instance = new Lazy<AppData>(() => new AppData());

        /// <summary>
        /// AppData シングルトンインスタンスを取得する。
        /// </summary>
        /// <returns>AppData の唯一のインスタンス。</returns>
        public static AppData Instance
        {
            get { return _instance.Value; }
        }

        /// <summary>
        /// 外部からのインスタンス生成を禁止するためのプライベートコンストラクタ。
        /// ブック一覧・カテゴリ一覧を初期化する。
        /// </summary>
        private AppData()
        {
            this.Books = new List<BookRec>();
            this.Categories = new Dictionary<int, CategoryRec>();
        }

        #endregion

        #region プロパティ

        /// <summary>
        /// 登録されているブック一覧。
        /// 各ブックはそれぞれ独立した家計簿を表す。
        /// </summary>
        public List<BookRec> Books { get; private set; }

        /// <summary>
        /// カテゴリ一覧。
        /// キーはカテゴリID、値はカテゴリ情報。
        /// </summary>
        public Dictionary<int, CategoryRec> Categories { get; private set; }

        /// <summary>
        /// 現在アクティブなブック。
        /// 画面表示や各種処理の対象となるブックを指す。
        /// </summary>
        public BookRec CurrentBook { get; set; }

        #endregion

        #region 公開メソッド

        /// <summary>
        /// ブック一覧を指定されたリストで置き換える。
        /// </summary>
        /// <param name="books">新しく設定するブック一覧。</param>
        public void SetBooks(List<BookRec> books)
        {
            this.Books = books;
        }

        #endregion
    }
}