using MoneyTrack.Models;
using MoneyTrack.AppResources;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace MoneyTrack.Forms
{
    /// <summary>
    /// ダッシュボード画面。
    /// 全体集計と予算状況を表示する。
    /// </summary>
    public partial class DashboardForm : Form
    {
        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public DashboardForm()
        {
            InitializeComponent();

            this.Load += DashboardForm_Load;

            // 予算タブ：年月変更時に再描画
            dtpYearMonthYosan.ValueChanged += DtpYearMonthYosan_ValueChanged;

            // 予算パネル：スクロール有効化
            panelYosan.AutoScroll = true;
            panelYosan.Paint += PanelYosan_Paint;
        }

        /// <summary>
        /// フォームロード時。
        /// 全体タブと予算タブを初期表示する。
        /// </summary>
        private void DashboardForm_Load(object sender, EventArgs e)
        {
            LoadAllSummary();
            LoadTotalChart();
            RefreshYosan();
        }

        /// <summary>
        /// 年月(DateTime)を yyyyMM の整数に変換する。
        /// </summary>
        private int ToYearMonth(DateTime dt)
        {
            return dt.Year * 100 + dt.Month;
        }

        /// <summary>
        /// カテゴリIDからカテゴリ名を取得する。
        /// 見つからない場合は「未分類」を返す。
        /// </summary>
        private string GetCategoryName(int categoryId)
        {
            if (AppData.Instance.Categories == null)
            {
                return "未分類";
            }

            if (AppData.Instance.Categories.TryGetValue(categoryId, out CategoryRec rec))
            {
                return rec.Name;
            }

            return "未分類";
        }

        /// <summary>
        /// 支払方法がクレジットカードかどうかを判定する。
        /// </summary>
        private bool IsCredit(TransactionRec t)
        {
            if (string.IsNullOrEmpty(t.PaymentMethod))
            {
                return false;
            }

            return string.Equals(
                t.PaymentMethod,
                AppText.PaymentMethod_CreditCard,
                StringComparison.OrdinalIgnoreCase
            );
        }

        /// <summary>
        /// 全体タブの集計を行い、テキストボックスへ反映する。
        /// </summary>
        private void LoadAllSummary()
        {
            var book = AppData.Instance.CurrentBook;
            if (book == null) return;

            var incomes = book.GetAllIncomes()
                .Where(t => !t.IsDeleted)
                .ToList();

            var allMonths = book.GetAllMonths().ToList();
            var expenses = allMonths
                .SelectMany(m => m.Transactions)
                .Where(t => !t.IsDeleted && t.Type == TransactionRec.TransactionType.Expense)
                .ToList();

            decimal totalIncome = incomes.Sum(t => t.Amount);

            decimal totalExpense = expenses
                .Where(t => !IsCredit(t))
                .Sum(t => t.Amount);

            decimal totalDebt = expenses
                .Where(t => IsCredit(t))
                .Sum(t => t.Amount);

            decimal cashBalance = totalIncome - totalExpense + totalDebt;
            decimal totalAssets = totalIncome - totalExpense;

            txtTotalIncome.Text = totalIncome.ToString("N0");
            txtTotalExpense.Text = totalExpense.ToString("N0");
            txtTotalDebt.Text = totalDebt.ToString("N0");
            txtCashBalance.Text = cashBalance.ToString("N0");
            txtTotalAssets.Text = totalAssets.ToString("N0");
        }

        /// <summary>
        /// 全体タブのグラフ(chartTotal)を縦棒グラフで描画する。
        /// </summary>
        private void LoadTotalChart()
        {
            var book = AppData.Instance.CurrentBook;
            if (book == null) return;

            chartTotal.Series.Clear();
            chartTotal.ChartAreas[0].AxisX.Interval = 1;

            decimal income = 0;
            decimal expense = 0;
            decimal debt = 0;
            decimal cash = 0;
            decimal assets = 0;

            decimal.TryParse(txtTotalIncome.Text.Replace(",", ""), out income);
            decimal.TryParse(txtTotalExpense.Text.Replace(",", ""), out expense);
            decimal.TryParse(txtTotalDebt.Text.Replace(",", ""), out debt);
            decimal.TryParse(txtCashBalance.Text.Replace(",", ""), out cash);
            decimal.TryParse(txtTotalAssets.Text.Replace(",", ""), out assets);

            string[] labels = { "収入", "支出", "負債", "現金残高", "総資産" };
            decimal[] values = { income, expense, debt, cash, assets };

            Series series = new Series("全体")
            {
                ChartType = SeriesChartType.Column,
                IsValueShownAsLabel = true,
                LabelFormat = "N0",
                Font = new Font("Meiryo", 10F)
            };

            chartTotal.Series.Add(series);

            Color[] colors =
            {
                Color.FromArgb(72, 133, 237),
                Color.FromArgb(219, 68, 55),
                Color.FromArgb(244, 180, 0),
                Color.FromArgb(15, 157, 88),
                Color.FromArgb(171, 71, 188)
            };

            for (int i = 0; i < labels.Length; i++)
            {
                int idx = series.Points.AddY((double)values[i]);
                series.Points[idx].AxisLabel = labels[i];
                series.Points[idx].Color = colors[i];
            }

            var area = chartTotal.ChartAreas[0];
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineDashStyle = ChartDashStyle.Dash;

            // === FIX LỆCH CHỮ TRỤC X ===
            area.AxisX.IsLabelAutoFit = false;
            area.AxisX.LabelStyle.Angle = 0;
            area.AxisX.LabelStyle.Font = new Font("Meiryo", 10F);
            area.AxisX.Interval = 1;
            area.AxisX.LabelStyle.IsEndLabelVisible = true;
            area.AxisX.IsMarginVisible = true;
            area.AxisX.LineWidth = 1;
            area.AxisX.LineColor = Color.Black;
            // ===========================

            chartTotal.Legends[0].Enabled = false;
        }


        /// <summary>
        /// 予算タブの年月変更時に呼び出される。
        /// </summary>
        private void DtpYearMonthYosan_ValueChanged(object sender, EventArgs e)
        {
            RefreshYosan();
        }

        /// <summary>
        /// 予算タブの表示を更新する。
        /// 年月に対応する月データを取得し、使用額を再計算してから描画する。
        /// </summary>
        private void RefreshYosan()
        {
            var book = AppData.Instance.CurrentBook;
            if (book == null) return;

            int ym = ToYearMonth(dtpYearMonthYosan.Value);
            var month = book.GetOrLoadMonth(ym);
            if (month == null) return;

            RecalculateUsedAmounts(month);

            // パネル再描画
            panelYosan.Invalidate();
        }

        /// <summary>
        /// 月の予算について、カテゴリごとの使用額(UsedAmount)を
        /// 当月の支出トランザクションから再計算する。
        /// </summary>
        private void RecalculateUsedAmounts(MonthRec month)
        {
            if (month == null) return;

            foreach (var b in month.Budgets)
            {
                // Limit が 0 以下の場合は対象外とする
                if (b.LimitAmount <= 0)
                {
                    b.UsedAmount = 0;
                    continue;
                }

                b.UsedAmount = month.Transactions
                    .Where(t => !t.IsDeleted
                                && t.Type == TransactionRec.TransactionType.Expense
                                && t.CategoryId == b.CategoryId)
                    .Sum(t => t.Amount);
            }
        }

        /// <summary>
        /// 予算タブのパネルに、カテゴリ別予算バーを描画する。
        /// パステルカラーの横棒グラフ風に表示する。
        /// </summary>
        private void PanelYosan_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            var book = AppData.Instance.CurrentBook;
            if (book == null) return;

            int ym = ToYearMonth(dtpYearMonthYosan.Value);
            var month = book.GetOrLoadMonth(ym);
            if (month == null) return;

            var budgets = month.Budgets
                .Where(b => b.LimitAmount > 0)
                .OrderBy(b => b.CategoryId)
                .ToList();

            if (budgets.Count == 0) return;

            // スクロール位置を反映
            var scrollPos = panelYosan.AutoScrollPosition;
            g.TranslateTransform(scrollPos.X, scrollPos.Y);

            // パステルカラー配列
            Color[] pastel =
            {
                Color.FromArgb(255, 179, 186),
                Color.FromArgb(255, 223, 186),
                Color.FromArgb(255, 255, 186),
                Color.FromArgb(186, 255, 201),
                Color.FromArgb(186, 225, 255)
            };

            int xLabel = 10;
            int xBar = 140;

            int clientWidth = panelYosan.ClientSize.Width;
            int barWidth = clientWidth - xBar - 20;
            if (barWidth < 50)
            {
                barWidth = 50;
            }

            int barHeight = 28;
            int spacing = 18;
            int y = 10;

            foreach (var b in budgets)
            {
                string name = GetCategoryName(b.CategoryId);

                double used = (double)b.UsedAmount;
                double limit = (double)b.LimitAmount;

                double ratio = 0;
                if (limit > 0)
                {
                    ratio = used / limit;
                    if (ratio > 1.0) ratio = 1.0; // 使い過ぎの場合はバーを最大にする
                }

                // カテゴリ名
                using (var f = new Font("Meiryo", 10, FontStyle.Bold))
                {
                    g.DrawString(name, f, Brushes.Black, xLabel, y + 4);
                }

                // バー背景
                var bgRect = new Rectangle(xBar, y, barWidth, barHeight);
                using (var bg = new SolidBrush(Color.FromArgb(235, 235, 235)))
                {
                    g.FillRectangle(bg, bgRect);
                }

                // 使用量バー
                int usedWidth = (int)(barWidth * ratio);
                if (usedWidth > 0)
                {
                    var usedRect = new Rectangle(xBar, y, usedWidth, barHeight);

                    // カテゴリIDを元に色を決定（簡易的な割り当て）
                    int colorIndex = 0;
                    if (pastel.Length > 0)
                    {
                        colorIndex = Math.Abs(b.CategoryId.GetHashCode()) % pastel.Length;
                    }
                    Color c = pastel[colorIndex];

                    using (var br = new SolidBrush(c))
                    {
                        g.FillRectangle(br, usedRect);
                    }
                }

                // 数値表示（使用額 / 予算額）
                string valueText = $"{b.UsedAmount:N0} / {b.LimitAmount:N0}";
                using (var f2 = new Font("Meiryo", 9))
                {
                    g.DrawString(valueText, f2, Brushes.Black, xBar + 5, y + barHeight + 2);
                }

                y += barHeight + spacing;
            }

            // スクロール範囲を設定
            panelYosan.AutoScrollMinSize = new Size(0, y + 20);
        }
    }
}