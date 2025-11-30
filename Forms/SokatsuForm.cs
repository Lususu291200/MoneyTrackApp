using MoneyTrack.AppResources;
using MoneyTrack.Data;
using MoneyTrack.Models;
using MoneyTrackApp.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using static MoneyTrack.Models.TransactionRec;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// 家計データの集計・表示を行うメインフォーム
    /// </summary>
    public partial class SokatsuForm : Form
    {
        /// <summary>
        /// 取引一覧グリッド
        /// </summary>
        private TransactionGrid TransactionGrid;

        /// <summary>
        /// 年月コンボ変更中かどうか（RowEdited からは触らないためのフラグ）
        /// </summary>
        private bool _isChangingMonthByPicker = false;

        /// <summary>
        /// フォーム初期化
        /// </summary>
        public SokatsuForm()
        {
            InitializeComponent();
            dtpThisMonth.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            InitializeTransactionGrid();
            RegisterEvents();
            RefreshAll(true);
        }

        /// <summary>
        /// 取引グリッドをパネルに配置する
        /// </summary>
        private void InitializeTransactionGrid()
        {
            panelTransactionGrid.Controls.Clear();
            TransactionGrid = new TransactionGrid { Dock = DockStyle.Fill };
            panelTransactionGrid.Controls.Add(TransactionGrid);
        }

        /// <summary>
        /// フォーム内のイベントを登録する
        /// </summary>
        private void RegisterEvents()
        {
            dtpThisMonth.ValueChanged += (s, e) =>
            {
                if (AppState.Instance.IsDisplayAllMonth)
                {
                    return;
                }

                _isChangingMonthByPicker = true;
                try
                {
                    RefreshAll();
                }
                finally
                {
                    _isChangingMonthByPicker = false;
                }
            };

            TransactionGrid.RowEdited += OnTransactionRowEdited;
        }

        /// <summary>
        /// 行編集完了時の処理
        /// </summary>
        /// <summary>
        /// 行編集完了時の処理
        /// </summary>
        private void OnTransactionRowEdited(object sender, TransactionRowEventArgs e)
        {
            if (AppState.Instance.IsDisplayAllMonth)
            {
                BeginInvoke(new Action(UpdateMonthlySummary));
                return;
            }

            if (_isChangingMonthByPicker)
            {
                BeginInvoke(new Action(UpdateMonthlySummary));
                return;
            }

            var rec = e.Data;

            // 月が変わったときだけ、画面を移動
            int editedYm = rec.Date.Year * 100 + rec.Date.Month;
            int currentYm = AppState.Instance.CurrentMonth.Year * 100 + AppState.Instance.CurrentMonth.Month;

            if (editedYm != currentYm)
            {
                BeginInvoke(new Action(() =>
                {
                    dtpThisMonth.Value = rec.Date;
                    AppState.Instance.CurrentMonth = rec.Date;

                    LoadGridFromAppData();   // ← 月が変わった場合のみリロード
                    UpdateMonthlySummary();
                }));
                return;
            }

            // 同じ月なら Grid の再読み込みは絶対にしない！
            BeginInvoke(new Action(UpdateMonthlySummary));
        }

        /// <summary>
        /// ボタンとメニューの共通クリック処理
        /// </summary>
        private void ControlButtonClick(object sender, EventArgs e)
        {
            string name = string.Empty;

            if (sender is Button btn) name = btn.Name;
            else if (sender is ToolStripMenuItem menu) name = menu.Name;
            else if (sender is ToolStripItem item) name = item.Name;

            switch (name)
            {
                case "btnAddTransaction":
                case "MnuAddExpense":
                    TransactionGrid?.AddNewRow();
                    break;
                case "MnuShowAllTransactions":
                    ToggleShowAll();
                    break;
                case "btnSave":
                case "MnuSave":
                    Save();
                    break;
                case "btnSetting":
                    OpenSetting();
                    break;
                case "btnIncome":
                case "mnuAddIncome":
                    OpenIncomeForm();
                    break;
                case "btnFind":
                    ApplyFilter();
                    break;
                case "btnKaizyo":
                    ClearFilter();
                    break;
                case "btnStatistics":
                case "mnuStatistics":
                    OpenDashboard();
                    break;
                case "btnQuickInput":
                case "MnuQuickAdd":
                    OpenQuickInput();
                    break;
                case "btnDeleteTransaction":
                case "MnuDeleteExpense":
                    DeleteTransaction();
                    break;
                case "btnClose":
                case "MnuClose":
                     this.Close();
                     break;
                case "btnPayThisMonth":
                    PayThisMonth();
                    break;
            }
        }

        /// <summary>
        /// 取引データの保存処理
        /// </summary>
        private void Save()
        {
            try
            {
                string cs = DatabaseConfig.GetConnectionString();
                var manager = new DataManager(cs);
                manager.AddHandler(new TransactionDataHandler(AppData.Instance));
                manager.SaveAll();
                MessageBox.Show("データを保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("データ保存中にエラーが発生しました。\n" + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 設定画面を開き、必要に応じて再読み込みする
        /// </summary>
        private void OpenSetting()
        {
            string cs = DatabaseConfig.GetConnectionString();
            using (var dlg = new SettingForm(cs))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    var manager = new DataManager(cs);
                    manager.AddHandler(new CategoryDataHandler(AppData.Instance));
                    manager.LoadAll();
                    RefreshAll(true);
                }
            }
        }

        /// <summary>
        /// 収入入力画面を開き、更新があれば再読み込みする
        /// </summary>
        private void OpenIncomeForm()
        {
            string cs = DatabaseConfig.GetConnectionString();
            using (var dlg = new IncomeForm(cs))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    var manager = new DataManager(cs);
                    manager.AddHandler(new TransactionDataHandler(AppData.Instance));
                    manager.LoadAll();
                    RefreshAll(true);
                }
            }
        }

        /// <summary>
        /// ダッシュボード画面を開く
        /// </summary>
        private void OpenDashboard()
        {
            using (var dlg = new DashboardForm())
            {
                dlg.ShowDialog(this);
            }
        }

        /// <summary>
        /// クイック入力画面を開く。
        /// 登録された取引は今日の日付になるため、画面側も今日の月に移動して再読み込みする。
        /// </summary>
        private void OpenQuickInput()
        {
            // 支出カテゴリが存在しない場合はエラーを表示して開かせない
            var hasCategory = AppData.Instance.Categories.Values
                .Any(x => x.Type == TransactionRec.TransactionType.Expense);

            if (!hasCategory)
            {
                MessageBox.Show("支出カテゴリが未作成のため、クイック入力を開くことができません。",
                    "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var dlg = new QuickInputForm())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    // QuickInput で作成された取引の日付は今日になる
                    DateTime today = DateTime.Today;

                    // 表示中の年月を今日に合わせる
                    AppState.Instance.CurrentMonth = today;
                    dtpThisMonth.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

                    // カテゴリ再読込とグリッド更新
                    RefreshAll(true);
                }
            }
        }

        /// <summary>
        /// 今月のクレジットカード支払分をすべて現金に変更し、保存する。
        /// </summary>
        private void PayThisMonth()
        {
            if (AppState.Instance.IsDisplayAllMonth)
            {
                // 全期間表示中は支払不可
                return;
            }

            var book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            int ym = AppState.Instance.CurrentMonth.Year * 100 + AppState.Instance.CurrentMonth.Month;
            var month = book.GetOrLoadMonth(ym);

            if (month == null)
            {
                return;
            }

            bool changed = false;
            DateTime now = DateTime.Now;

            foreach (var t in month.Transactions)
            {
                if (t.IsDeleted)
                {
                    continue;
                }

                if (t.PaymentMethod == AppText.PaymentMethod_CreditCard)
                {
                    t.PaymentMethod = AppText.PaymentMethod_Cash;
                    t.IsEdited = true;
                    t.UpdatedAt = now;
                    changed = true;
                }
            }

            if (changed)
            {
                try
                {
                    string cs = DatabaseConfig.GetConnectionString();
                    var manager = new DataManager(cs);
                    manager.AddHandler(new TransactionDataHandler(AppData.Instance));
                    manager.SaveAll();

                    RefreshAll(true);

                    MessageBox.Show("クレジットカードの支払を現金に変更しました。",
                        "完了", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("支払処理中にエラーが発生しました。\n" + ex.Message,
                        "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("今月のクレジットカード支払はありません。",
                    "確認", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// 全月表示モードの切り替え処理
        /// </summary>
        private void ToggleShowAll()
        {
            TransactionRec last = TransactionGrid?.CommitCurrentRow();
            bool showAll = MnuShowAllTransactions.Checked;

            AppState.Instance.IsDisplayAllMonth = showAll;
            dtpThisMonth.Enabled = !showAll;
            btnPayThisMonth.Enabled = !showAll;

            if (!showAll)
            {
                AppState.Instance.CurrentMonth = DateTime.Today;
                dtpThisMonth.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            }

            LoadGridFromAppData();
            UpdateMonthlySummary();
        }

        /// <summary>
        /// ツールバーの支出削除ボタン押下時
        /// </summary>
        private void DeleteTransaction()
        {
            if (TransactionGrid == null)
            {
                return;
            }

            bool deleted = TransactionGrid.DeleteCurrentRowWithConfirm();
            if (deleted)
            {
                // 削除されたら集計を更新
                UpdateMonthlySummary();
            }
        }

        /// <summary>
        /// SokatsuForm を閉じる前の確認処理。
        /// 変更があれば保存確認をする。実際の Close はここで行わない。
        /// </summary>
        private bool CloseSokatsuForm()
        {
            bool hasChange = false;

            var book = AppData.Instance.CurrentBook;
            if (book != null)
            {
                foreach (var m in book.GetAllMonths())
                {
                    foreach (var t in m.Transactions)
                    {
                        if (t.IsEdited || t.IsDeleted)
                        {
                            hasChange = true;
                            break;
                        }
                    }
                    if (hasChange) break;
                }
            }

            // Không có thay đổi → cho phép đóng
            if (!hasChange)
            {
                return true;
            }

            // Có thay đổi → hỏi lưu
            var result = MessageBox.Show(
                "変更があります。保存しますか？",
                "確認",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
            {
                return false; // hủy đóng
            }

            if (result == DialogResult.Yes)
            {
                try
                {
                    Save(); // gọi Save y như nút Save
                }
                catch (Exception ex)
                {
                    MessageBox.Show("保存中にエラーが発生しました。\n" + ex.Message,
                        "エラー",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return false;
                }
            }

            // Yes hoặc No đều cho phép đóng
            return true;
        }

        private void SokatsuForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!CloseSokatsuForm())
            {
                e.Cancel = true;
            }
        }

        /// <summary>
        /// フィルタ処理の基準となる取引一覧を取得する。
        /// 全月表示か当月表示かに応じて AppData から取得する。
        /// Expense のみ対象とする。
        /// </summary>
        private List<TransactionRec> GetBaseList()
        {
            var book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return new List<TransactionRec>();
            }

            if (AppState.Instance.IsDisplayAllMonth)
            {
                return book
                    .GetAllMonths()
                    .SelectMany(m => m.Transactions)
                    .Where(t => !t.IsDeleted &&
                                t.Type == TransactionRec.TransactionType.Expense)
                    .ToList();
            }
            else
            {
                int ym = AppState.Instance.CurrentMonth.Year * 100 +
                         AppState.Instance.CurrentMonth.Month;

                return book
                    .GetOrLoadMonth(ym)
                    .Transactions
                    .Where(t => !t.IsDeleted &&
                                t.Type == TransactionRec.TransactionType.Expense)
                    .ToList();
            }
        }

        /// <summary>
        /// 画面の検索条件に基づいて取引一覧をフィルタし、
        /// TransactionGrid へ表示する。
        /// </summary>
        private void ApplyFilter()
        {
            // ベースとなる一覧（削除フラグ OFF、支出のみ）
            var query = GetBaseList().AsEnumerable();

            // 購入項目名（部分一致）
            string name = textBoxItemsName.Text.Trim();
            if (!string.IsNullOrEmpty(name))
            {
                query = query.Where(t => t.ItemName != null && t.ItemName.Contains(name));
            }

            // 金額下限
            string minText = txtMoneyMin.Text.Trim();
            if (!string.IsNullOrEmpty(minText) && decimal.TryParse(minText, out var min))
            {
                query = query.Where(t => t.Amount >= min);
            }

            // 金額上限
            string maxText = txtMoneyMax.Text.Trim();
            if (!string.IsNullOrEmpty(maxText) && decimal.TryParse(maxText, out var max))
            {
                query = query.Where(t => t.Amount <= max);
            }

            // 日付範囲（両端含む）
            DateTime start = dtpStartDay.Value.Date;
            DateTime end = dtpEndDay.Value.Date;
            if (end < start)
            {
                // 万が一、終了日の方が前になっていたら入れ替える
                var tmp = start;
                start = end;
                end = tmp;
            }
            query = query.Where(t => t.Date.Date >= start && t.Date.Date <= end);

            // 支払方法（チェックされているもののみ許可）
            bool useCash = chkPayCash.Checked;
            bool useCredit = chkPayCredit.Checked;
            if (useCash || useCredit)
            {
                query = query.Where(t =>
                    (useCash && t.PaymentMethod == AppText.PaymentMethod_Cash) ||
                    (useCredit && t.PaymentMethod == AppText.PaymentMethod_CreditCard));
            }

            // カテゴリ（チェックされたカテゴリのみ許可）
            var selectedCats = ccbCategories.GetCheckedItems();
            if (selectedCats.Count > 0)
            {
                // 「カテゴリ名 → カテゴリID」の辞書を作成（支出カテゴリのみ）
                var dict = AppData.Instance.Categories
                    .Where(x => x.Value.Type == TransactionRec.TransactionType.Expense)
                    .ToDictionary(x => x.Value.Name, x => x.Key);

                var allowIds = selectedCats
                    .Where(dict.ContainsKey)
                    .Select(x => dict[x])
                    .ToHashSet();

                query = query.Where(t => t.CategoryId.HasValue &&
                                         allowIds.Contains(t.CategoryId.Value));
            }

            // 条件に合致したものを日付順で表示
            var result = query
                .OrderBy(t => t.Date)
                .ToList();

            TransactionGrid.LoadFilteredList(result);
        }

        /// <summary>
        /// 検索条件を解除し、通常表示へ戻す。
        /// </summary>
        private void ClearFilter()
        {
            RefreshAll(true);
        }

        /// <summary>
        /// 画面全体を更新する
        /// </summary>
        private void RefreshAll(bool reloadCategories = false)
        {
            TransactionGrid?.CommitCurrentRow();

            if (!AppState.Instance.IsDisplayAllMonth)
            {
                AppState.Instance.CurrentMonth = dtpThisMonth.Value;
            }

            LoadGridFromAppData();

            if (reloadCategories)
            {
                LoadExpenseCategories();
            }

            UpdateMonthlySummary();

            // 全期間表示中は今月支払ボタンは無効
            btnPayThisMonth.Enabled = !AppState.Instance.IsDisplayAllMonth;
        }

        /// <summary>
        /// AppData の内容をグリッドへ反映する
        /// </summary>
        private void LoadGridFromAppData()
        {
            TransactionGrid.LoadFromAppData();
            TransactionGrid.RefreshCategoryColumn();
        }

        /// <summary>
        /// 支出カテゴリをチェック付きコンボへ読み込む
        /// </summary>
        private void LoadExpenseCategories()
        {
            var items = AppData.Instance.Categories
                .Where(x => x.Value.Type == TransactionType.Expense)
                .Select(x => x.Value.Name)
                .ToList();
            ccbCategories.SetItems(items);
        }

        /// <summary>
        /// 今月の収入・支出・負債・貯金を計算して画面に反映する。
        /// </summary>
        private void UpdateMonthlySummary()
        {
            if (AppState.Instance.IsDisplayAllMonth)
            {
                // 全期間表示では集計しない
                txtIncome.Text = "";
                txtExpense.Text = "";
                txtDebt.Text = "";
                txtSavings.Text = "";
                return;
            }

            var book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                txtIncome.Text = "";
                txtExpense.Text = "";
                txtDebt.Text = "";
                txtSavings.Text = "";
                return;
            }

            int ym = AppState.Instance.CurrentMonth.Year * 100 + AppState.Instance.CurrentMonth.Month;
            var month = book.GetOrLoadMonth(ym);
            if (month == null)
            {
                txtIncome.Text = "";
                txtExpense.Text = "";
                txtDebt.Text = "";
                txtSavings.Text = "";
                return;
            }

            decimal income = 0;
            decimal expense = 0;
            decimal debt = 0;

            foreach (var t in month.Transactions)
            {
                if (t.IsDeleted) continue;

                if (t.Type == TransactionRec.TransactionType.Income)
                {
                    income += t.Amount;
                }
                else
                {
                    expense += t.Amount;

                    if (t.PaymentMethod == AppText.PaymentMethod_CreditCard)
                    {
                        debt += t.Amount;
                    }
                }
            }

            decimal savings = income - expense;

            txtIncome.Text = income.ToString();
            txtExpense.Text = expense.ToString();
            txtDebt.Text = debt.ToString();
            txtSavings.Text = savings.ToString();
        }
    }
}