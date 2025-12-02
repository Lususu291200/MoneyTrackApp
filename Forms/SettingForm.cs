using System;
using System.Windows.Forms;
using MoneyTrack.Data;
using MoneyTrackApp.Controls;
using MoneyTrack.Models;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// 各種設定（カテゴリ・予算・固定金額など）を行うフォーム。
    /// </summary>
    public partial class SettingForm : Form
    {
        #region Fields

        /// <summary>
        /// 接続文字列。
        /// </summary>
        private readonly string _connectionString;

        /// <summary>
        /// 各種データの読み書きを行うデータマネージャ。
        /// </summary>
        private readonly DataManager _dataManager;

        /// <summary>
        /// カテゴリ設定用グリッド。
        /// </summary>
        private readonly CategoryGrid _categoryGrid;

        /// <summary>
        /// 予算設定用グリッド。
        /// </summary>
        private readonly YosanGrid _yosanGrid;

        /// <summary>
        /// 固定金額設定用グリッド。
        /// </summary>
        private readonly FixedAmountGrid _fixedAmountGrid;

        #endregion

        #region Constructor

        /// <summary>
        /// コンストラクタ。
        /// 接続文字列を受け取り、各グリッドとデータマネージャを初期化する。
        /// </summary>
        /// <param name="connectionString">DB 接続文字列。</param>
        public SettingForm(string connectionString)
        {
            InitializeComponent();

            _connectionString = connectionString;
            _dataManager = new DataManager(connectionString);
            _dataManager.AddHandler(new CategoryDataHandler(AppData.Instance));
            _dataManager.AddHandler(new RecurringBudgetDataHandler(AppData.Instance));
            _dataManager.AddHandler(new BudgetDataHandler(AppData.Instance));
            _dataManager.AddHandler(new FixedAmountDataHandler(AppData.Instance));
            _dataManager.AddHandler(new TransactionDataHandler(AppData.Instance));

            _categoryGrid = new CategoryGrid();
            _categoryGrid.Dock = DockStyle.Fill;
            tpCategories.Controls.Add(_categoryGrid);

            _yosanGrid = new YosanGrid();
            _yosanGrid.Dock = DockStyle.Fill;
            tpYosan.Controls.Add(_yosanGrid);

            _fixedAmountGrid = new FixedAmountGrid();
            _fixedAmountGrid.Dock = DockStyle.Fill;
            tabFixedAmount.Controls.Add(_fixedAmountGrid);
            _fixedAmountGrid.AttachCategoryGrid(_categoryGrid);

            _yosanGrid.AttachCategoryGrid(_categoryGrid);
            _categoryGrid.AttachYosanGrid(_yosanGrid);

            SettingTab.Deselecting += SettingTab_Deselecting;
        }

        #endregion

        #region Form Events

        /// <summary>
        /// フォームロード時の処理。
        /// AppData の内容を各グリッドに読み込む。
        /// </summary>
        /// <param name="e">イベント引数。</param>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            _categoryGrid.LoadFromAppData();
            _yosanGrid.LoadFromAppData();
            _fixedAmountGrid.LoadFromAppData();
        }

        /// <summary>
        /// タブ切り替え時の処理。
        /// カテゴリタブから離れる際に、未保存の変更がある場合は保存確認を行う。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">タブ切り替えイベント引数。</param>
        private void SettingTab_Deselecting(object sender, TabControlCancelEventArgs e)
        {
            // 離れようとしているタブ
            TabPage leavingTab = e.TabPage;

            // カテゴリタブから離れる場合のみチェックする
            if (leavingTab != tpCategories)
            {
                return;
            }

            // 変更がなければそのままタブ切り替えを許可
            if (!_categoryGrid.HasChanged())
            {
                return;
            }

            // カテゴリ変更の保存確認
            DialogResult dr = MessageBox.Show(
                "カテゴリが変更されています。\n保存しますか？",
                "確認",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Warning);

            // No または Cancel の場合はタブ切り替え自体をキャンセルする
            if (dr == DialogResult.No || dr == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }

            // 入力チェック
            string msg;
            if (!_categoryGrid.ValidateAllRows(out msg))
            {
                MessageBox.Show(
                    msg,
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                e.Cancel = true;
                return;
            }

            // AppData に反映
            _categoryGrid.ApplyToAppData();

            try
            {
                // DB へ保存し、再読み込みする
                _dataManager.SaveAll();
                _categoryGrid.LoadFromAppData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "保存中にエラーが発生しました。\n" + ex.Message,
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                e.Cancel = true;
                return;
            }

            // カテゴリ変更に合わせて他タブも再読み込みする
            _yosanGrid.LoadFromAppData();
            _fixedAmountGrid.LoadFromAppData();
        }

        #endregion

        #region Button Events

        /// <summary>
        /// 追加ボタンクリック時の処理。
        /// 選択中のタブに応じて行を追加する。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">イベント引数。</param>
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
            else if (SettingTab.SelectedTab == tabFixedAmount)
            {
                _fixedAmountGrid.AddRow();
            }
        }

        /// <summary>
        /// 削除ボタンクリック時の処理。
        /// 選択中のタブに応じて行を削除する。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">イベント引数。</param>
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
            else if (SettingTab.SelectedTab == tabFixedAmount)
            {
                _fixedAmountGrid.DeleteSelected();
            }
        }

        /// <summary>
        /// OK ボタンクリック時の処理。
        /// 各タブの入力を検証し、必要に応じて保存と再生成を行う。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">イベント引数。</param>
        private void btnOK_Click(object sender, EventArgs e)
        {
            // カテゴリタブの検証
            if (!ValidateCategoryTab())
            {
                return;
            }

            // 予算タブの検証
            if (!ValidateYosanTab())
            {
                return;
            }

            // 固定金額タブの検証
            string fixedError;
            if (!_fixedAmountGrid.ValidateAllRows(out fixedError))
            {
                MessageBox.Show(
                    fixedError,
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            bool categoryChanged = _categoryGrid.HasChanged();
            bool yosanChanged = _yosanGrid.HasChanged();
            bool fixedChanged = _fixedAmountGrid.HasChanged();

            // いずれのタブにも変更がない場合は何も保存せずに閉じる
            if (!categoryChanged && !yosanChanged && !fixedChanged)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
                return;
            }

            // 保存前の最終確認
            DialogResult result = MessageBox.Show(
                "カテゴリ・予算・固定金額の変更内容を保存すると、\n" +
                "関連する取引データや予算データもあわせて保存されます。\n\n" +
                "よろしいですか？",
                "保存確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                return;
            }

            // カテゴリ・予算を AppData に反映
            _categoryGrid.ApplyToAppData();
            _yosanGrid.ApplyToAppData();

            // 固定金額定義を反映し、対応する取引を再生成
            string rebuildError;
            if (!_fixedAmountGrid.ApplyToAppDataAndRebuildTransactions(out rebuildError))
            {
                if (!string.IsNullOrEmpty(rebuildError))
                {
                    MessageBox.Show(
                        rebuildError,
                        "入力エラー",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                return;
            }

            try
            {
                // すべての変更を DB に保存
                _dataManager.SaveAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "保存中にエラーが発生しました。\n" + ex.Message,
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        /// <summary>
        /// キャンセルボタンクリック時の処理。
        /// 変更内容を保存せずにフォームを閉じる。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">イベント引数。</param>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        #endregion

        #region Validation

        /// <summary>
        /// カテゴリタブの入力を検証する。
        /// </summary>
        /// <returns>検証が成功した場合は true。それ以外は false。</returns>
        private bool ValidateCategoryTab()
        {
            string msg;
            if (!_categoryGrid.ValidateAllRows(out msg))
            {
                MessageBox.Show(
                    msg,
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 予算タブの入力を検証する。
        /// </summary>
        /// <returns>検証が成功した場合は true。それ以外は false。</returns>
        private bool ValidateYosanTab()
        {
            string message;
            if (!_yosanGrid.ValidateAllRows(out message))
            {
                MessageBox.Show(
                    message,
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        #endregion
    }
}