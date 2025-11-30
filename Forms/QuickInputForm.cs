using MoneyTrack.AppResources;
using MoneyTrack.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// 金額を素早く入力し、支出取引を登録するためのフォーム
    /// </summary>
    public partial class QuickInputForm : Form
    {
        private decimal currentAmount;
        private Stack<decimal> undoStack;
        private Stack<decimal> redoStack;

        public QuickInputForm()
        {
            InitializeComponent();
            InitializeLogic();

            // 画面表示時に毎回初期状態へ戻す
            this.Shown += (s, e) => ResetState();
        }

        /// <summary>
        /// フォーム読み込み時に必要な初期化を行う
        /// </summary>
        private void InitializeLogic()
        {
            currentAmount = 0;
            undoStack = new Stack<decimal>();
            redoStack = new Stack<decimal>();

            textBox1.ReadOnly = true;
            textBox1.Text = "0";

            btnUndo.Enabled = false;
            btnRedo.Enabled = false;

            LoadCategories();
            RegisterButtonEvents();

            rbtnCash.Checked = true;
        }

        /// <summary>
        /// フォームを開くたびに状態を完全初期化する
        /// </summary>
        private void ResetState()
        {
            currentAmount = 0;
            undoStack.Clear();
            redoStack.Clear();

            textBox1.Text = "0";
            btnUndo.Enabled = false;
            btnRedo.Enabled = false;

            LoadCategories();
            rbtnCash.Checked = true;
        }

        /// <summary>
        /// カテゴリ一覧を読み込み、先頭を選択状態にする
        /// </summary>
        private void LoadCategories()
        {
            var list = AppData.Instance.Categories.Values
                .Where(x => x.Type == TransactionRec.TransactionType.Expense)
                .OrderBy(x => x.Id)
                .ToList();

            comboBox1.DataSource = list;
            comboBox1.DisplayMember = nameof(CategoryRec.Name);
            comboBox1.ValueMember = nameof(CategoryRec.Id);

            if (list.Count > 0)
            {
                comboBox1.SelectedIndex = 0;
            }
            else
            {
                comboBox1.SelectedIndex = -1;
            }
        }

        /// <summary>
        /// 金額ボタンと各種ボタンのイベント設定
        /// </summary>
        private void RegisterButtonEvents()
        {
            foreach (Control c in panelMoney.Controls)
            {
                if (c is Button btn)
                {
                    btn.Click += (s, e) =>
                    {
                        ApplyMoneyChange(btn.Text);
                    };
                }
            }

            btnUndo.Click += (s, e) => UndoAmount();
            btnRedo.Click += (s, e) => RedoAmount();

            btnOK.Click += (s, e) => Confirm();
            btnCancel.Click += (s, e) => Cancel();
        }

        /// <summary>
        /// 金額変更ボタンの内容を解析して加算または減算を実行する
        /// </summary>
        private void ApplyMoneyChange(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            string cleaned = text.Replace("円", "").Trim();
            cleaned = cleaned.Replace("+", "").Replace("-", "").Trim();

            if (!int.TryParse(cleaned, out int yen)) return;

            decimal delta = yen;
            if (text.Contains("-")) delta *= -1;

            undoStack.Push(currentAmount);
            redoStack.Clear();

            currentAmount += delta;
            if (currentAmount < 0) currentAmount = 0;

            textBox1.Text = currentAmount.ToString("N0");

            UpdateUndoRedoState();
        }

        /// <summary>
        /// Undo処理
        /// </summary>
        private void UndoAmount()
        {
            if (undoStack.Count == 0) return;

            redoStack.Push(currentAmount);
            currentAmount = undoStack.Pop();

            textBox1.Text = currentAmount.ToString("N0");
            UpdateUndoRedoState();
        }

        /// <summary>
        /// Redo処理
        /// </summary>
        private void RedoAmount()
        {
            if (redoStack.Count == 0) return;

            undoStack.Push(currentAmount);
            currentAmount = redoStack.Pop();

            textBox1.Text = currentAmount.ToString("N0");
            UpdateUndoRedoState();
        }

        /// <summary>
        /// UndoとRedoのボタンの活性状態を更新する
        /// </summary>
        private void UpdateUndoRedoState()
        {
            btnUndo.Enabled = undoStack.Count > 0;
            btnRedo.Enabled = redoStack.Count > 0;
        }

        /// <summary>
        /// OKボタン押下時の処理
        /// 取引データをAppDataに追加し、画面を閉じる
        /// </summary>
        private void Confirm()
        {
            if (currentAmount <= 0)
            {
                MessageBox.Show("金額が0円のため登録できません。", "確認",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var category = comboBox1.SelectedItem as CategoryRec;
            if (category == null)
            {
                MessageBox.Show("カテゴリが選択されていません。", "確認",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                MessageBox.Show("ブックが選択されていません。", "確認",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime today = DateTime.Today;
            int ym = today.Year * 100 + today.Month;
            var month = book.GetOrLoadMonth(ym);

            var rec = new TransactionRec();
            rec.Id = book.GenerateNewTemporaryTransactionID();
            rec.BookID = book.BookID;
            rec.Date = today;
            rec.ItemName = category.Name;
            rec.CategoryId = category.Id;
            rec.Type = TransactionRec.TransactionType.Expense;
            rec.Amount = currentAmount;
            rec.PaymentMethod = rbtnCash.Checked
                                ? AppText.PaymentMethod_Cash
                                : AppText.PaymentMethod_CreditCard;
            rec.CreatedAt = DateTime.Now;
            rec.UpdatedAt = DateTime.Now;
            rec.IsEdited = true;

            month.Transactions.Add(rec);

            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>
        /// キャンセル押下時は何もせず画面を閉じる
        /// </summary>
        private void Cancel()
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}