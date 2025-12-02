using System;
using System.Windows.Forms;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// 新規ブック名を入力するダイアログ。
    /// </summary>
    public partial class NewBookNameForm : Form
    {
        #region Properties

        /// <summary>
        /// 入力されたブック名を取得する。
        /// 前後の空白は取り除かれる。
        /// </summary>
        public string BookName
        {
            get { return txtBookName.Text.Trim(); }
        }

        #endregion

        #region Constructor

        /// <summary>
        /// コンストラクタ。
        /// ダイアログの初期化を行う。
        /// </summary>
        public NewBookNameForm()
        {
            InitializeComponent();
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// OKボタンクリック時の処理。
        /// ブック名が未入力の場合はメッセージを表示し、入力されている場合はダイアログを確定する。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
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
        /// 変更を確定せずにダイアログを閉じる。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">イベント引数。</param>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        /// <summary>
        /// テキストボックスで Enter キーが押されたときの処理。
        /// Enter キー入力で OK ボタンの処理を実行する。
        /// </summary>
        /// <param name="sender">イベント送信元のオブジェクト。</param>
        /// <param name="e">キーイベント引数。</param>
        private void txtBookName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                btnOK_Click(sender, e);
            }
        }

        #endregion
    }
}