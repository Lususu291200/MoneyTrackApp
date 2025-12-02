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
    /// 家計データの集計・表示を行うメインフォーム。
    /// </summary>
    public partial class SokatsuForm : Form
    {
        #region Fields

        /// <summary>
        /// 取引一覧グリッド。
        /// </summary>
        private TransactionGrid TransactionGrid;

        /// <summary>
        /// 年月ピッカー変更中かどうかを示すフラグ。
        /// RowEdited 側での再入を防ぐために使用する。
        /// </summary>
        private bool _isChangingMonthByPicker = false;

        #endregion

        #region Constructor / Initialize

        /// <summary>
        /// コンストラクタ。
        /// 当月で初期化し、グリッドとイベントを設定したうえで画面全体を更新する。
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
        /// 取引グリッドをパネルに配置する。
        /// </summary>
        private void InitializeTransactionGrid()
        {
            panelTransactionGrid.Controls.Clear();
            TransactionGrid = new TransactionGrid { Dock = DockStyle.Fill };
            panelTransactionGrid.Controls.Add(TransactionGrid);
        }

        /// <summary>
        /// フォーム内の各種イベントを登録する。
        /// </summary>
        private void RegisterEvents()
        {
            dtpThisMonth.ValueChanged += (s, e) =>
            {
                // 全月表示中は年月変更を無視する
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

        #endregion

        #region Event Handlers

        /// <summary>
        /// 行編集完了時の処理。
        /// 編集された取引の年月に応じて月表示を切り替え、月次集計を更新する。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">編集された行情報。</param>
        private void OnTransactionRowEdited(object sender, TransactionRowEventArgs e)
        {
            // 全月表示中は月を動かさず、集計のみ更新する
            if (AppState.Instance.IsDisplayAllMonth)
            {
                BeginInvoke(new Action(UpdateMonthlySummary));
                return;
            }

            // 年月ピッカー変更中に発火した場合も再読み込みのみ行う
            if (_isChangingMonthByPicker)
            {
                BeginInvoke(new Action(UpdateMonthlySummary));
                return;
            }

            var rec = e.Data;

            // 編集された取引の年月と、現在表示中の年月を比較する
            int editedYm = rec.Date.Year * 100 + rec.Date.Month;
            int currentYm = AppState.Instance.CurrentMonth.Year * 100 + AppState.Instance.CurrentMonth.Month;

            if (editedYm != currentYm)
            {
                // 月が変わった場合は表示中の月も編集後の月に合わせて再読み込みする
                BeginInvoke(new Action(() =>
                {
                    dtpThisMonth.Value = rec.Date;
                    AppState.Instance.CurrentMonth = rec.Date;

                    LoadGridFromAppData();   // 月が変わった場合のみグリッドをリロードする
                    UpdateMonthlySummary();
                }));
                return;
            }

            // 同じ月であればグリッドはリロードせず、集計だけ更新する
            BeginInvoke(new Action(UpdateMonthlySummary));
        }

        /// <summary>
        /// ボタンおよびメニューの共通クリック処理。
        /// sender の Name に応じて対応する処理を呼び出す。
        /// </summary>
        /// <param name="sender">クリックされたボタンまたはメニュー。</param>
        /// <param name="e">イベント引数。</param>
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
        /// フォームクローズ前の処理。
        /// 閉じてよいかどうかを確認し、必要に応じてキャンセルする。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">フォームクローズイベント引数。</param>
        private void SokatsuForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!CloseSokatsuForm())
            {
                e.Cancel = true;
            }
        }

        #endregion

        #region Commands (Save / Open Forms / Pay)

        /// <summary>
        /// 取引データを DB に保存する。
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
        /// 設定画面を開き、OK の場合はカテゴリを再読み込みして画面を更新する。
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
        /// 収入入力画面を開き、OK の場合はデータを再読み込みして画面を更新する。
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
        /// ダッシュボード画面をモーダルで開く。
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
        /// 新規登録された取引は今日の日付になるため、表示月も今日の月に合わせて再描画する。
        /// </summary>
        private void OpenQuickInput()
        {
            // 支出カテゴリが存在しない場合はクイック入力を開かない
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
        /// 全月表示中は処理を行わない。
        /// </summary>
        private void PayThisMonth()
        {
            if (AppState.Instance.IsDisplayAllMonth)
            {
                // 全期間表示中は支払処理を行わない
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

            // 今月のクレジットカード支払を現金に変更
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
        /// 全月表示モードの切り替えを行う。
        /// チェック状態に応じて年月ピッカーの有効／無効を切り替える。
        /// </summary>
        private void ToggleShowAll()
        {
            bool showAll = MnuShowAllTransactions.Checked;

            AppState.Instance.IsDisplayAllMonth = showAll;
            dtpThisMonth.Enabled = !showAll;
            btnPayThisMonth.Enabled = !showAll;

            // 全月表示から当月表示に戻る場合は表示月を「今月」に戻す
            if (!showAll)
            {
                AppState.Instance.CurrentMonth = DateTime.Today;
                dtpThisMonth.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            }

            LoadGridFromAppData();
            UpdateMonthlySummary();
        }

        /// <summary>
        /// ツールバーの支出削除ボタンクリック時の処理。
        /// 行削除に成功した場合は月次集計を更新する。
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
        /// フォームを閉じる前に変更の有無を確認し、必要に応じて保存確認を行う。
        /// 実際の Close 呼び出しはここでは行わない。
        /// </summary>
        /// <returns>閉じてよい場合は true、閉じる処理を中止する場合は false。</returns>
        private bool CloseSokatsuForm()
        {
            bool hasChange = false;

            var book = AppData.Instance.CurrentBook;
            if (book != null)
            {
                // いずれかの月で編集または削除フラグが立っていれば変更ありとみなす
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

            // 変更がない場合はそのまま閉じる
            if (!hasChange)
            {
                return true;
            }

            // 変更がある場合は保存するかどうかを確認する
            var result = MessageBox.Show(
                "変更があります。保存しますか？",
                "確認",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
            {
                // キャンセルの場合は閉じる処理を中止
                return false;
            }

            if (result == DialogResult.Yes)
            {
                try
                {
                    // Save ボタンと同じ処理を呼び出す
                    Save();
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

            // Yes または No の場合は閉じることを許可する
            return true;
        }

        #endregion

        #region Filter Helpers

        /// <summary>
        /// フィルタ処理の基準となる取引一覧を取得する。
        /// 全月表示か当月表示かに応じて AppData から支出取引のみを取得する。
        /// </summary>
        /// <returns>フィルタのベースとする取引一覧。</returns>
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
        /// 結果を TransactionGrid に表示する。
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
                // 終了日の方が開始日より前になっていた場合は入れ替える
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
        /// カテゴリも再読み込みする。
        /// </summary>
        private void ClearFilter()
        {
            RefreshAll(true);
        }

        #endregion

        #region Refresh / Summary

        /// <summary>
        /// 画面全体を更新する。
        /// 必要に応じてカテゴリ一覧も再読み込みする。
        /// </summary>
        /// <param name="reloadCategories">カテゴリを再読み込みする場合は true。</param>
        private void RefreshAll(bool reloadCategories = false)
        {
            // 全月表示でない場合は、現在月をピッカーの値に合わせる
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
        /// AppData の内容を取引グリッドに反映する。
        /// カテゴリ列も最新の内容に更新する。
        /// </summary>
        private void LoadGridFromAppData()
        {
            TransactionGrid.LoadFromAppData();
            TransactionGrid.RefreshCategoryColumn();
        }

        /// <summary>
        /// 支出カテゴリをチェック付きコンボボックスに読み込む。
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
        /// 今月の収入・支出・負債・貯金を計算し、画面に反映する。
        /// 全月表示中や月データが存在しない場合はクリアする。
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

            // 当月トランザクションから収入・支出・負債を集計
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

        #endregion
    }
}