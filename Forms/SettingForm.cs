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
        private readonly string _connectionString;
        private readonly DataManager _dataManager;
        private readonly CategoryGrid _categoryGrid;
        private readonly YosanGrid _yosanGrid;
        private readonly FixedAmountGrid _fixedAmountGrid;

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

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            _categoryGrid.LoadFromAppData();
            _yosanGrid.LoadFromAppData();
            _fixedAmountGrid.LoadFromAppData();
        }

        private void SettingTab_Deselecting(object sender, TabControlCancelEventArgs e)
        {
            // tab đang rời khỏi (khác Selecting)
            TabPage leavingTab = e.TabPage;

            // chỉ xử lý nếu đang rời khỏi tab Category
            if (leavingTab != tpCategories)
            {
                return;
            }

            // không thay đổi → cho phép đổi tab
            if (!_categoryGrid.HasChanged())
            {
                return;
            }

            // hiển thị cảnh báo
            DialogResult dr = MessageBox.Show(
                "カテゴリが変更されています。\n保存しますか？",
                "確認",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Warning);

            if (dr == DialogResult.No || dr == DialogResult.Cancel)
            {
                e.Cancel = true;   // ngăn đổi tab
                return;
            }

            // kiểm tra lỗi nhập
            string msg;
            if (!_categoryGrid.ValidateAllRows(out msg))
            {
                MessageBox.Show(msg, "入力エラー",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
                return;
            }

            // lưu vào AppData
            _categoryGrid.ApplyToAppData();

            try
            {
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

            // reload hai tab còn lại
            _yosanGrid.LoadFromAppData();
            _fixedAmountGrid.LoadFromAppData();
        }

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

        private void btnOK_Click(object sender, EventArgs e)
        {
            if (!ValidateCategoryTab())
            {
                return;
            }

            if (!ValidateYosanTab())
            {
                return;
            }

            string fixedError;
            if (!_fixedAmountGrid.ValidateAllRows(out fixedError))
            {
                MessageBox.Show(fixedError, "入力エラー",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool categoryChanged = _categoryGrid.HasChanged();
            bool yosanChanged = _yosanGrid.HasChanged();
            bool fixedChanged = _fixedAmountGrid.HasChanged();

            if (!categoryChanged && !yosanChanged && !fixedChanged)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
                return;
            }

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

            _categoryGrid.ApplyToAppData();
            _yosanGrid.ApplyToAppData();

            string rebuildError;
            if (!_fixedAmountGrid.ApplyToAppDataAndRebuildTransactions(out rebuildError))
            {
                if (!string.IsNullOrEmpty(rebuildError))
                {
                    MessageBox.Show(rebuildError, "入力エラー",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }

            try
            {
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

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}