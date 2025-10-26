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
    /// 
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

            InitializeTransactionGrid();
        }

        /// <summary>
        /// TransactionGridを生成してpanelTransactionGridに配置する。
        /// </summary>
        private void InitializeTransactionGrid()
        {
            // 既存のコントロールをクリア
            panelTransactionGrid.Controls.Clear();

            // TransactionGridを作成して全体にフィットさせる
            var grid = new TransactionGrid
            {
                Dock = DockStyle.Fill
            };

            // パネルに追加
            panelTransactionGrid.Controls.Add(grid);

            // フィールドに保持
            TransactionGrid = grid;
        }

        /// <summary>
        /// ボタンのクリックを制御するメソッド。
        /// </summary>
        private void ControlButtonClick(object sender, EventArgs e)
        {
            if (!(sender is ToolStripButton btn)) return;

            // --- 個別処理を振り分け ---
            switch (btn.Name)
            {
                case "btnAddTransaction":
                    OnAddButtonClicked();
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
    }
}
