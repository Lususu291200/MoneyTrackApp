using System;
using System.Windows.Forms;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// 新規ブック名を入力するダイアログ。
    /// </summary>
    public partial class NewBookNameForm : Form
    {
        /// <summary>
        /// 入力されたブック名。
        /// </summary>
        public string BookName
        {
            get { return txtBookName.Text.Trim(); }
        }

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public NewBookNameForm()
        {
            InitializeComponent();
        }

        /// <summary>
        /// OKボタンクリック時の処理。
        /// </summary>
        private void btnOK_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBookName.Text))
            {
                MessageBox.Show(
                    "ブック名を入力してください。",
                    "確認",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        /// <summary>
        /// キャンセルボタンクリック時の処理。
        /// </summary>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        /// <summary>
        /// EnterキーでOKを実行するための処理。
        /// </summary>
        private void txtBookName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                btnOK_Click(sender, e);
            }
        }
    }
}
