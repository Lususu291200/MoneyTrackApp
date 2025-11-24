using System;
using System.Windows.Forms;
using MoneyTrack.Data;
using MoneyTrack.Models;
using MoneyTrackApp.Controls;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// 収入入力用フォーム。
    /// 特定の月の収入データのみを編集する。
    /// </summary>
    public partial class IncomeForm : Form
    {
        private readonly string _connectionString;
        private readonly DataManager _dataManager;
        private readonly IncomeGrid _incomeGrid;

        public IncomeForm(string connectionString)
        {
            InitializeComponent();

            _connectionString = connectionString;

            // Transaction 用ハンドラのみ登録
            _dataManager = new DataManager(connectionString);
            _dataManager.AddHandler(new TransactionDataHandler(AppData.Instance));

            // IncomeGrid を panelInCome に配置
            _incomeGrid = new IncomeGrid();
            _incomeGrid.Dock = DockStyle.Fill;
            panelInCome.Controls.Clear();
            panelInCome.Controls.Add(_incomeGrid);

            RegisterEvents();
        }

        /// <summary>
        /// イベントを登録する。
        /// </summary>
        private void RegisterEvents()
        {
            this.Load += IncomeForm_Load;

            btnAdd.Click += OnAddClicked;
            btnDelete.Click += OnDeleteClicked;
            btnOK.Click += OnOkClicked;
            btnCancel.Click += OnCancelClicked;

            dtpThisMonth.ValueChanged += OnMonthChanged;
        }

        /// <summary>
        /// フォームロード時。
        /// AppState の CurrentMonth を同期し、DB から読み込んだ AppData をグリッドに表示する。
        /// </summary>
        private void IncomeForm_Load(object sender, EventArgs e)
        {
            AppState.Instance.CurrentMonth = dtpThisMonth.Value;

            // すべてのトランザクションを AppData に読み込み
            _dataManager.LoadAll();

            // 当月の収入だけ表示
            _incomeGrid.LoadFromAppData();
        }

        /// <summary>
        /// 月変更時。
        /// </summary>
        private void OnMonthChanged(object sender, EventArgs e)
        {
            AppState.Instance.CurrentMonth = dtpThisMonth.Value;
            _incomeGrid.LoadFromAppData();
        }

        /// <summary>
        /// 行追加ボタン。
        /// </summary>
        private void OnAddClicked(object sender, EventArgs e)
        {
            _incomeGrid.AddIncomeRow();
        }

        /// <summary>
        /// 行削除ボタン。
        /// </summary>
        private void OnDeleteClicked(object sender, EventArgs e)
        {
            DataGridViewRow row = _incomeGrid.DataGridView.CurrentRow;
            if (row == null)
            {
                return;
            }

            TransactionRec rec = row.Tag as TransactionRec;
            if (rec == null)
            {
                return;
            }

            DialogResult result = MessageBox.Show(
                "選択した収入を削除しますか？",
                "確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
            {
                return;
            }

            // AppData 側のフラグ更新
            _incomeGrid.DeleteIncomeFromAppData(rec);

            // グリッドから行を削除
            _incomeGrid.DataGridView.Rows.Remove(row);
        }

        /// <summary>
        /// OK ボタン（保存）。
        /// AppData の変更を DB へ保存する。
        /// </summary>
        private void OnOkClicked(object sender, EventArgs e)
        {
            try
            {
                _dataManager.SaveAll();

                MessageBox.Show(
                    "収入データを保存しました。",
                    "保存完了",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                // 再読み込みして最新状態を反映（念のため）
                _incomeGrid.LoadFromAppData();

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "保存中にエラーが発生しました。\n" + ex.Message,
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// キャンセルボタン。
        /// 変更を破棄して閉じる（AppData には既に反映済みだが、SaveAll しなければ DB には反映されない）。
        /// </summary>
        private void OnCancelClicked(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void IncomeForm_Load_1(object sender, EventArgs e)
        {

        }
    }
}