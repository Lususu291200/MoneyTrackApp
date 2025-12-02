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
        #region Fields

        private readonly string _connectionString;
        private readonly DataManager _dataManager;
        private readonly IncomeGrid _incomeGrid;

        #endregion

        #region Constructor

        /// <summary>
        /// コンストラクタ。
        /// 指定された接続文字列を用いてフォームを初期化する。
        /// </summary>
        /// <param name="connectionString">DB 接続文字列。</param>
        public IncomeForm(string connectionString)
        {
            InitializeComponent();

            _connectionString = connectionString;

            _dataManager = new DataManager(connectionString);
            _dataManager.AddHandler(new TransactionDataHandler(AppData.Instance));

            _incomeGrid = new IncomeGrid();
            _incomeGrid.Dock = DockStyle.Fill;
            panelInCome.Controls.Clear();
            panelInCome.Controls.Add(_incomeGrid);

            dtpThisMonth.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            RegisterEvents();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// フォーム内で使用するイベントハンドラを登録する。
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

        #endregion

        #region Event Handlers

        /// <summary>
        /// フォームロード時の処理。
        /// AppState の CurrentMonth を同期し、AppData の現在内容から収入のみをグリッドに表示する。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
        private void IncomeForm_Load(object sender, EventArgs e)
        {
            AppState.Instance.CurrentMonth = dtpThisMonth.Value;

            _incomeGrid.LoadFromAppData();
        }

        /// <summary>
        /// フォームロード用の予備ハンドラ（デザイナ用）。
        /// 現在は処理を行わない。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
        private void IncomeForm_Load_1(object sender, EventArgs e)
        {
        }

        /// <summary>
        /// 月選択用 DateTimePicker の値が変更されたときの処理。
        /// AppState の CurrentMonth を更新し、AppData から収入のみを再表示する。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
        private void OnMonthChanged(object sender, EventArgs e)
        {
            AppState.Instance.CurrentMonth = dtpThisMonth.Value;

            _incomeGrid.LoadFromAppData();
        }

        /// <summary>
        /// 行追加ボタン押下時の処理。
        /// 収入行をグリッドに追加する。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
        private void OnAddClicked(object sender, EventArgs e)
        {
            _incomeGrid.AddIncomeRow();
        }

        /// <summary>
        /// 行削除ボタン押下時の処理。
        /// 選択中の収入データを削除するかを確認し、削除可能な場合はグリッドから削除する。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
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

            bool canDelete = _incomeGrid.DeleteIncomeFromAppData(rec);

            if (!canDelete)
            {
                return;
            }

            _incomeGrid.DataGridView.Rows.Remove(row);
        }

        /// <summary>
        /// OK ボタン押下時の処理。
        /// AppData の変更内容を DB に保存し、フォームを閉じる。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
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
        /// キャンセルボタン押下時の処理。
        /// 変更を DB に保存せずにフォームを閉じる。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
        private void OnCancelClicked(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        #endregion
    }
}