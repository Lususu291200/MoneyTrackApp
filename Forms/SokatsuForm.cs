using MoneyTrack.AppResources;
using MoneyTrack.Data;
using MoneyTrack.Models;
using MoneyTrackApp.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// メインフォーム
    /// </summary>
    public partial class SokatsuForm : Form
    {
        /// <summary>
        /// マイングリッド
        /// </summary>
        private TransactionGrid TransactionGrid;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public SokatsuForm()
        {
            InitializeComponent();

            // グリッドの初期化
            InitializeTransactionGrid();

            // イベント設定
            RegisterEvents();

            // 画面更新
            SokatsuFormRefresh();
        }

        /// <summary>
        /// TransactionGridを生成してpanelTransactionGridに配置する。
        /// </summary>
        private void InitializeTransactionGrid()
        {
            // 既存のコントロールをクリア
            panelTransactionGrid.Controls.Clear();

            // TransactionGridを作成して全体にフィットさせる
            var grid = new TransactionGrid()
            {
                Dock = DockStyle.Fill
            };

            // パネルに追加
            panelTransactionGrid.Controls.Add(grid);

            // フィールドに保持
            TransactionGrid = grid;
        }

        /// <summary>
        /// イベント設定
        /// </summary>
        private void RegisterEvents()
        {
            // 当月の更新
            dtpThisMonth.ValueChanged += (s, e) => SokatsuFormRefresh();

            TransactionGrid.RowEdited += OnTransactionRowEdited;
            // … ここにイベント設定
        }

        private void OnTransactionRowEdited(object sender, TransactionRowEventArgs e)
        {
            var rec = e.Data;

            // 1) Cập nhật tháng hiện tại theo ngày mới
            dtpThisMonth.Value = rec.Date;
            AppState.Instance.CurrentMonth = rec.Date;

            // 2) Load lại grid theo tháng mới
            TransactionGrid.LoadFromAppData();
            this.Refresh();
        }

        /// <summary>
        /// 当月の更新
        /// </summary>
        private void RefreshCurrentMonth()
        {
            AppState.Instance.CurrentMonth = dtpThisMonth.Value;
        }

        /// <summary>
        /// ボタンのクリックを制御するメソッド。
        /// </summary>
        private void ControlButtonClick(object sender, EventArgs e)
        {
            if (!(sender is Button || sender is ToolStripMenuItem || sender is ToolStripItem)) return;

            string name = string.Empty;

            if (sender is Button btn) name = btn.Name;
            else if (sender is ToolStripMenuItem menu) name = menu.Name;
            else if (sender is ToolStripItem item) name = item.Name;

            switch (name)
            {
                case "btnAddTransaction":
                    OnAddButtonClicked();
                    break;

                case "MnuShowAllTransactions":
                    OnShowAllTransactionsClick();
                    break;
                case "btnSave":
                    Save();
                    break;
                case "btnSetting":
                    OpenSetting();
                    break;
            }
        }

        /// <summary>
        /// 支出追加ボタンクリック
        /// </summary>
        private void OnAddButtonClicked()
        {
            TransactionGrid.AddNewRow();
        }

        /// <summary>
        /// 保存
        /// </summary>
        private void Save()
        {
            try
            {
                // 接続文字列を取得
                string connectionString = DatabaseConfig.GetConnectionString();

                // DataManagerを生成し、トランザクションハンドラを登録
                var manager = new DataManager(connectionString);
                manager.AddHandler(new TransactionDataHandler(AppData.Instance));

                // すべてのデータを保存
                manager.SaveAll();

                MessageBox.Show("データを保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"データ保存中にエラーが発生しました。\n{ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 設定画面を開く。
        /// OK が押された場合は Category の再読み込みと画面更新を行う。
        /// </summary>
        private void OpenSetting()
        {
            string connectionString = DatabaseConfig.GetConnectionString();

            using (var dlg = new SettingForm(connectionString))
            {
                var result = dlg.ShowDialog(this);

                if (result == DialogResult.OK)
                {
                    // --- SettingForm 側で SaveAll 済み ---
                    // → 最新のカテゴリを AppData へ再読み込みする
                    var manager = new DataManager(connectionString);
                    manager.AddHandler(new CategoryDataHandler(AppData.Instance));
                    manager.LoadAll();

                    // カテゴリ削除で不整合があれば補正し保存
                    RefreshAfterSetting();
                }
            }
        }

        /// <summary>
        /// 設定画面の変更後に呼ばれる。
        /// ・削除されたカテゴリを参照している取引を「未設定(0)」へ補正
        /// ・補正した場合、DB へ即時反映
        /// ・画面のコンボボックスを再バインドして完全同期させる
        /// </summary>
        private void RefreshAfterSetting()
        {
            // ---- 1. 削除済みカテゴリを参照している取引を修正 ----
            bool hasFix = FixInvalidTransactionCategories();

            if (hasFix)
            {
                // トランザクションのみ再保存（カテゴリは SettingForm で保存済み）
                string connectionString = DatabaseConfig.GetConnectionString();
                var manager = new DataManager(connectionString);
                manager.AddHandler(new TransactionDataHandler(AppData.Instance));
                manager.SaveAll();
            }

            // ---- 2. Grid を最新状態に再読み込み ----
            TransactionGrid.LoadFromAppData();

            // ---- 3. カテゴリ列の DataSource を再セット (重要!!) ----
            TransactionGrid.RefreshCategoryColumn();

            // ---- 4. 画面再描画 ----
            this.Refresh();
        }

        /// <summary>
        /// Sửa các transaction có CategoryId không hợp lệ
        /// hoặc Category đã đổi sang Income.
        /// </summary>
        private bool FixInvalidTransactionCategories()
        {
            var categories = AppData.Instance.Categories;
            var book = AppData.Instance.CurrentBook;
            bool hasFix = false;

            foreach (var month in book.GetAllMonths())
            {
                foreach (var t in month.Transactions)
                {
                    if (t.IsDeleted) continue;

                    int catId = t.CategoryId ?? 0;

                    // 0 luôn OK
                    if (catId == 0) continue;

                    // Nếu category không tồn tại → ép 0
                    if (!categories.ContainsKey(catId))
                    {
                        t.CategoryId = 0;
                        t.IsEdited = true;
                        t.UpdatedAt = DateTime.Now;
                        hasFix = true;
                        continue;
                    }

                    // Category tồn tại nhưng đã đổi sang Income → ép 0
                    var cat = categories[catId];
                    if (cat.Type != TransactionRec.TransactionType.Expense)
                    {
                        t.CategoryId = 0;
                        t.IsEdited = true;
                        t.UpdatedAt = DateTime.Now;
                        hasFix = true;
                    }
                }
            }

            return hasFix;
        }

        /// <summary>
        /// 
        /// </summary>
        private void OnShowAllTransactionsClick()
        {
            if (MnuShowAllTransactions.Checked)
            {
                dtpThisMonth.Enabled = false;
                AppState.Instance.IsDisplayAllMonth = true;
            }
            // TODO: Thêm xử lý trong AppState rằng đang hiển thị nhiều.
            // Nếu đang hiển thị nhiều thì box ngày tháng được hiển thị nhiều tháng. 
            // Không set min max. Sửa method InitializeEditingControl trong class Cell
        }

        /// <summary>
        /// 画面更新
        /// </summary>
        private void SokatsuFormRefresh()
        {
            RefreshCurrentMonth();
            TransactionGrid.LoadFromAppData();
            this.Refresh();
        }
    }
}