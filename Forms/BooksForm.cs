using System;
using System.Windows.Forms;
using MoneyTrack.Models;
using MoneyTrack.Data;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// ブック一覧画面。全Bookを表示してユーザーに選ばせる。
    /// 取引や予算データの読込はここでは行わない。
    /// </summary>
    public partial class BooksForm : Form
    {
        private readonly BookDataHandler _bookHandler;

        public BookRec SelectedBook { get; private set; }

        public BooksForm(string connectionString)
        {
            InitializeComponent();

            _bookHandler = new BookDataHandler(AppData.Instance, connectionString);

            InitializeListView();
            LoadBooks();
        }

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

        private void LoadBooks()
        {
            LvBooks.Items.Clear();

            var books = _bookHandler.LoadAllBooksForUi();

            int index = 1;

            foreach (var b in books)
            {
                var item = new ListViewItem(index.ToString());
                item.SubItems.Add(b.Name);
                item.Tag = b;
                LvBooks.Items.Add(item);
                index++;
            }
        }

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

        private void btnOpen_Click(object sender, EventArgs e)
        {
            if (LvBooks.SelectedItems.Count == 0) return;

            var book = LvBooks.SelectedItems[0].Tag as BookRec;
            if (book == null) return;

            // BookForm chỉ trả về Book đã chọn
            SelectedBook = book;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
