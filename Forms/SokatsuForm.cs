using MoneyTrack.AppResources;
using MoneyTrack.Models;
using MoneyTrackApp.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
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

            ccbCategories.SetItems(new[]{"食費", "遊び", "衣類", "イベント", "勉強"});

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

            // … ここにイベント設定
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
            this.Refresh();
        }
    }
}
