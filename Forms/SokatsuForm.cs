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
        /// フォーム初期化
        /// </summary>
        public SokatsuForm()
        {
            InitializeComponent();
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
                if (!AppState.Instance.IsDisplayAllMonth)
                {
                    RefreshAll();
                }
            };
            TransactionGrid.RowEdited += OnTransactionRowEdited;
        }

        /// <summary>
        /// 行編集完了時の処理
        /// </summary>
        private void OnTransactionRowEdited(object sender, TransactionRowEventArgs e)
        {
            if (AppState.Instance.IsDisplayAllMonth)
            {
                LoadGridFromAppData();
                return;
            }
            var rec = e.Data;
            dtpThisMonth.Value = rec.Date;
            AppState.Instance.CurrentMonth = rec.Date;
            LoadGridFromAppData();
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
                    TransactionGrid?.AddNewRow();
                    break;
                case "MnuShowAllTransactions":
                    ToggleShowAll();
                    break;
                case "btnSave":
                    Save();
                    break;
                case "btnSetting":
                    OpenSetting();
                    break;
                case "btnIncome":
                    OpenIncomeForm();
                    break;
                case "btnFind":
                    ApplyFilter();
                    break;
                case "btnKaizyo":
                    ClearFilter();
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
        /// 全月表示モードの切り替え処理
        /// </summary>
        private void ToggleShowAll()
        {
            TransactionRec last = TransactionGrid?.CommitCurrentRow();
            bool showAll = MnuShowAllTransactions.Checked;

            AppState.Instance.IsDisplayAllMonth = showAll;
            dtpThisMonth.Enabled = !showAll;

            if (!showAll)
            {
                if (last != null)
                {
                    dtpThisMonth.Value = last.Date;
                    AppState.Instance.CurrentMonth = last.Date;
                }
                else
                {
                    AppState.Instance.CurrentMonth = dtpThisMonth.Value;
                }
            }
            LoadGridFromAppData();
        }

        /// <summary>
        /// フィルタ処理の基準となる取引一覧を取得する。
        /// 全月表示か当月表示かに応じて AppData から取得する。
        /// Expense のみ対象とする。
        /// </summary>
        private List<TransactionRec> GetBaseList()
        {
            if (AppState.Instance.IsDisplayAllMonth)
            {
                return AppData.Instance.CurrentBook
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

                return AppData.Instance.CurrentBook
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
            var list = GetBaseList();

            // 購入項目名
            string name = textBoxItemsName.Text.Trim();
            if (name != "")
            {
                list = list.Where(t => t.ItemName.Contains(name)).ToList();
            }

            // 金額下限
            if (decimal.TryParse(txtMoneyMin.Text, out var min))
            {
                list = list.Where(t => t.Amount >= min).ToList();
            }

            // 金額上限
            if (decimal.TryParse(txtMoneyMax.Text, out var max))
            {
                list = list.Where(t => t.Amount <= max).ToList();
            }

            // 日付範囲
            DateTime start = dtpStartDay.Value.Date;
            DateTime end = dtpEndDay.Value.Date;

            list = list.Where(t => t.Date.Date >= start &&
                                   t.Date.Date <= end).ToList();

            // 支払方法
            bool useCash = chkPayCash.Checked;
            bool useCredit = chkPayCredit.Checked;

            if (useCash || useCredit)
            {
                list = list.Where(t =>
                    (useCash && t.PaymentMethod == AppText.PaymentMethod_Cash) ||
                    (useCredit && t.PaymentMethod == AppText.PaymentMethod_CreditCard)
                ).ToList();
            }

            // カテゴリ
            var selectedCats = ccbCategories.GetCheckedItems();
            if (selectedCats.Count > 0)
            {
                var dict = AppData.Instance.Categories
                            .Where(x => x.Value.Type == TransactionRec.TransactionType.Expense)
                            .ToDictionary(x => x.Value.Name, x => x.Key);

                var allowIds = selectedCats
                                .Where(dict.ContainsKey)
                                .Select(x => dict[x])
                                .ToHashSet();

                list = list.Where(t => t.CategoryId.HasValue &&
                                       allowIds.Contains(t.CategoryId.Value))
                           .ToList();
            }

            TransactionGrid.LoadFilteredList(list);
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
            AppState.Instance.CurrentMonth = dtpThisMonth.Value;
            LoadGridFromAppData();
            if (reloadCategories) LoadExpenseCategories();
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
    }
}