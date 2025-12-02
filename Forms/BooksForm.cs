using System;
using System.Windows.Forms;
using MoneyTrack.Models;
using MoneyTrack.Data;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// ブック一覧画面。
    /// 全てのブックを表示し、ユーザーに選択させる役割を持つ。
    /// この画面では取引データや予算データの読込は行わない。
    /// </summary>
    public partial class BooksForm : Form
    {
        #region Fields

        /// <summary>ブックデータの入出力を扱うハンドラ。</summary>
        private readonly BookDataHandler _bookHandler;

        #endregion

        #region Properties

        /// <summary>
        /// ユーザーが選択したブック。
        /// ダイアログ結果が OK の場合に設定される。
        /// </summary>
        public BookRec SelectedBook { get; private set; }

        #endregion

        #region Constructor

        /// <summary>
        /// コンストラクタ。
        /// ブック一覧を初期化して読み込む。
        /// </summary>
        /// <param name="connectionString">DB 接続文字列</param>
        public BooksForm(string connectionString)
        {
            InitializeComponent();

            _bookHandler = new BookDataHandler(AppData.Instance, connectionString);

            InitializeListView();
            LoadBooks();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// ブック一覧用 ListView を初期化する。
        /// 列設定や選択モードを構築する。
        /// </summary>
        private void InitializeListView()
        {
            LvBooks.View = View.Details;
            LvBooks.FullRowSelect = true;
            LvBooks.GridLines = true;
            LvBooks.HideSelection = false;

            LvBooks.Columns.Clear();
            LvBooks.Columns.Add("No", 40);
            LvBooks.Columns.Add("ブック名", 300);
        }

        #endregion

        #region Load Methods

        /// <summary>
        /// DB から全てのブックを読み込み、ListView に表示する。
        /// </summary>
        private void LoadBooks()
        {
            LvBooks.Items.Clear();

            var books = _bookHandler.LoadAllBooksForUi();
            int index = 1;

            foreach (var b in books)
            {
                // ListViewItem の Tag に BookRec を保持し、後で直接取得できるようにする
                var item = new ListViewItem(index.ToString());
                item.SubItems.Add(b.Name);
                item.Tag = b;

                LvBooks.Items.Add(item);
                index++;
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// 新規ブック作成ボタン押下時の処理。
        /// 入力されたブック名で Book を作成し、一覧を再読み込みする。
        /// </summary>
        private void btnCreate_Click(object sender, EventArgs e)
        {
            using (var dlg = new NewBookNameForm())
            {
                if (dlg.ShowDialog() != DialogResult.OK)
                    return;

                if (string.IsNullOrWhiteSpace(dlg.BookName))
                {
                    MessageBox.Show("ブック名を入力してください。", "確認",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                _bookHandler.CreateBook(dlg.BookName);
                LoadBooks();
            }
        }

        /// <summary>
        /// 削除ボタン押下時の処理。
        /// 選択中のブックと関連データを全て削除する。
        /// </summary>
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (LvBooks.SelectedItems.Count == 0) return;

            var book = LvBooks.SelectedItems[0].Tag as BookRec;
            if (book == null) return;

            var result = MessageBox.Show(
                "このブックと関連する全データを削除します。よろしいですか？",
                "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            _bookHandler.DeleteBook(book.BookID);
            LoadBooks();
        }

        /// <summary>
        /// 開くボタン押下時の処理。
        /// 選択されたブックを呼び出し元へ返し、画面を閉じる。
        /// </summary>
        private void btnOpen_Click(object sender, EventArgs e)
        {
            if (LvBooks.SelectedItems.Count == 0) return;

            var book = LvBooks.SelectedItems[0].Tag as BookRec;
            if (book == null) return;

            SelectedBook = book;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        /// <summary>
        /// キャンセルボタン押下時の処理。
        /// 何も選択せず画面を閉じる。
        /// </summary>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        #endregion
    }
}