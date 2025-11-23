using System;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using MoneyTrack.Data;
using MoneyTrackApp.Controls;
using MoneyTrack.Models;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// 各種設定（カテゴリ・予算など）を行うフォーム。
    /// </summary>
    public partial class SettingForm : Form
    {
        /// <summary>
        /// SQLite 接続文字列。
        /// </summary>
        private readonly string _connectionString;

        /// <summary>
        /// データ保存用マネージャ。
        /// </summary>
        private readonly DataManager _dataManager;

        /// <summary>
        /// カテゴリ設定グリッド。
        /// </summary>
        private readonly CategoryGrid _categoryGrid;

        /// <summary>
        /// 繰り返し予算設定グリッド。
        /// </summary>
        private readonly YosanGrid _yosanGrid;

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        /// <param name="connectionString">SQLite 接続文字列</param>
        public SettingForm(string connectionString)
        {
            InitializeComponent();

            _connectionString = connectionString;
            _dataManager = new DataManager(connectionString);
            _dataManager.AddHandler(new TransactionDataHandler(AppData.Instance));
            _dataManager.AddHandler(new CategoryDataHandler(AppData.Instance));
            _dataManager.AddHandler(new RecurringBudgetDataHandler(AppData.Instance));
            _dataManager.AddHandler(new BudgetDataHandler(AppData.Instance));

            // 通常月予算を保存する場合は BudgetDataHandler を追加する

            // カテゴリタブ
            _categoryGrid = new CategoryGrid();
            _categoryGrid.Dock = DockStyle.Fill;
            tpCategories.Controls.Add(_categoryGrid);

            // 繰返予算タブ
            _yosanGrid = new YosanGrid();
            _yosanGrid.Dock = DockStyle.Fill;
            tpYosan.Controls.Add(_yosanGrid);

            // 相互参照を設定（カテゴリ → 予算 / 予算 → カテゴリ）
            _yosanGrid.AttachCategoryGrid(_categoryGrid);
            _categoryGrid.AttachYosanGrid(_yosanGrid);
        }

        /// <summary>
        /// フォームロード時の初期処理。
        /// AppData からカテゴリ・予算を読み込んで表示する。
        /// </summary>
        /// <param name="e">イベント引数</param>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // 1. カテゴリを AppData から編集用リストへコピー
            _categoryGrid.LoadFromAppData();

            // 2. 繰返予算を AppData.CurrentBook.RecurringBudgets から読み込み
            _yosanGrid.LoadFromAppData();
        }

        /// <summary>
        /// 「追加」ボタン押下時の処理。
        /// 現在選択中のタブに応じて処理を振り分ける。
        /// </summary>
        /// <param name="sender">イベント送信元</param>
        /// <param name="e">イベント引数</param>
        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (SettingTab.SelectedTab == tpCategories)
            {
                _categoryGrid.AddCategory();
            }
            else if (SettingTab.SelectedTab == tpYosan)
            {
                _yosanGrid.AddBudgetRow();
            }
        }

        /// <summary>
        /// 「削除」ボタン押下時の処理。
        /// </summary>
        /// <param name="sender">イベント送信元</param>
        /// <param name="e">イベント引数</param>
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (SettingTab.SelectedTab == tpCategories)
            {
                _categoryGrid.DeleteSelected();
            }
            else if (SettingTab.SelectedTab == tpYosan)
            {
                _yosanGrid.DeleteSelected();
            }
        }

        /// <summary>
        /// 「OK」ボタン押下時の処理。
        /// 入力チェック → 変更有無チェック → 保存確認 → AppData & DB 反映。
        /// </summary>
        /// <param name="sender">イベント送信元</param>
        /// <param name="e">イベント引数</param>
        private void btnOK_Click(object sender, EventArgs e)
        {
            // 入力チェック（カテゴリ）
            if (!ValidateCategoryTab())
            {
                return;
            }

            // 入力チェック（予算）
            if (!ValidateYosanTab())
            {
                return;
            }

            // 変更有無の判定
            bool categoryChanged = _categoryGrid.HasChanged();
            bool yosanChanged = _yosanGrid.HasChanged();

            if (!categoryChanged && !yosanChanged)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
                return;
            }

            // 保存確認
            DialogResult result = MessageBox.Show(
                "カテゴリおよび予算の変更内容を保存すると、\n" +
                "関連する取引データや予算データもあわせて保存されます。\n\n" +
                "よろしいですか？",
                "保存確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                return;
            }

            // AppData への反映
            _categoryGrid.ApplyToAppData();
            _yosanGrid.ApplyToAppData();

            // カテゴリ種別変更による取引の不整合を補正
            FixInvalidTransactionCategoriesBeforeSave();

            // DB 保存
            _dataManager.SaveAll();

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        /// <summary>
        /// カテゴリタブの入力内容を検証する。
        /// </summary>
        /// <returns>true: 問題なし / false: エラーあり</returns>
        private bool ValidateCategoryTab()
        {
            string msg;
            if (!_categoryGrid.ValidateAllRows(out msg))
            {
                MessageBox.Show(msg, "入力エラー",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 予算タブの入力内容を検証する。
        /// </summary>
        /// <returns>true: 問題なし / false: エラーあり</returns>
        private bool ValidateYosanTab()
        {
            string message;
            if (!_yosanGrid.ValidateAllRows(out message))
            {
                MessageBox.Show(message, "入力エラー",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Category が Expense から Income に変更された場合など、
        /// 取引レコード側の CategoryId を補正する。
        /// </summary>
        private void FixInvalidTransactionCategoriesBeforeSave()
        {
            var categories = AppData.Instance.Categories;
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null) return;

            foreach (MonthRec month in book.GetAllMonths())
            {
                foreach (TransactionRec t in month.Transactions)
                {
                    if (t.IsDeleted) continue;

                    int catId = t.CategoryId.HasValue ? t.CategoryId.Value : 0;

                    // 0 = 未設定 → 常にOK
                    if (catId == 0) continue;

                    // カテゴリが存在しない → 削除された → 未設定へ
                    if (!categories.ContainsKey(catId))
                    {
                        t.CategoryId = 0;
                        t.IsEdited = true;
                        t.UpdatedAt = DateTime.Now;
                        continue;
                    }

                    // カテゴリは存在するが、種別が Income になった → 未設定へ
                    CategoryRec cat = categories[catId];
                    if (cat.Type != TransactionRec.TransactionType.Expense)
                    {
                        t.CategoryId = 0;
                        t.IsEdited = true;
                        t.UpdatedAt = DateTime.Now;
                    }
                }
            }
        }

        /// <summary>
        /// 「キャンセル」ボタン押下時の処理。
        /// 編集内容を破棄して閉じる。
        /// </summary>
        /// <param name="sender">イベント送信元</param>
        /// <param name="e">イベント引数</param>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}