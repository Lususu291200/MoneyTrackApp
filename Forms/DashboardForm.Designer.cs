namespace MoneyTrack.Forms
{
    partial class DashboardForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.DataVisualization.Charting.ChartArea chartArea1 = new System.Windows.Forms.DataVisualization.Charting.ChartArea();
            System.Windows.Forms.DataVisualization.Charting.Legend legend1 = new System.Windows.Forms.DataVisualization.Charting.Legend();
            System.Windows.Forms.DataVisualization.Charting.Series series1 = new System.Windows.Forms.DataVisualization.Charting.Series();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(DashboardForm));
            this.tabAll = new System.Windows.Forms.TabPage();
            this.chartTotal = new System.Windows.Forms.DataVisualization.Charting.Chart();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.txtTotalAssets = new System.Windows.Forms.TextBox();
            this.txtCashBalance = new System.Windows.Forms.TextBox();
            this.txtTotalDebt = new System.Windows.Forms.TextBox();
            this.txtTotalExpense = new System.Windows.Forms.TextBox();
            this.txtTotalIncome = new System.Windows.Forms.TextBox();
            this.lblTotalIncome = new System.Windows.Forms.Label();
            this.lblCashBalance = new System.Windows.Forms.Label();
            this.lblTotalExpense = new System.Windows.Forms.Label();
            this.lblTotalAssets = new System.Windows.Forms.Label();
            this.lblTotalDebt = new System.Windows.Forms.Label();
            this.tabPage2 = new System.Windows.Forms.TabPage();
            this.panelYosan = new System.Windows.Forms.Panel();
            this.dtpYearMonthYosan = new System.Windows.Forms.DateTimePicker();
            this.lblYearMonthYosan = new System.Windows.Forms.Label();
            this.tabYosan = new System.Windows.Forms.TabControl();
            this.tabAll.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.chartTotal)).BeginInit();
            this.groupBox1.SuspendLayout();
            this.tabPage2.SuspendLayout();
            this.tabYosan.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabAll
            // 
            this.tabAll.Controls.Add(this.chartTotal);
            this.tabAll.Controls.Add(this.groupBox1);
            this.tabAll.Location = new System.Drawing.Point(4, 29);
            this.tabAll.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tabAll.Name = "tabAll";
            this.tabAll.Padding = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tabAll.Size = new System.Drawing.Size(704, 965);
            this.tabAll.TabIndex = 3;
            this.tabAll.Text = "全体";
            this.tabAll.UseVisualStyleBackColor = true;
            // 
            // chartTotal
            // 
            chartArea1.Name = "ChartArea1";
            this.chartTotal.ChartAreas.Add(chartArea1);
            legend1.Name = "Legend1";
            this.chartTotal.Legends.Add(legend1);
            this.chartTotal.Location = new System.Drawing.Point(9, 520);
            this.chartTotal.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.chartTotal.Name = "chartTotal";
            series1.ChartArea = "ChartArea1";
            series1.Legend = "Legend1";
            series1.Name = "Series1";
            this.chartTotal.Series.Add(series1);
            this.chartTotal.Size = new System.Drawing.Size(682, 432);
            this.chartTotal.TabIndex = 6;
            this.chartTotal.Text = "chart1";
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.txtTotalAssets);
            this.groupBox1.Controls.Add(this.txtCashBalance);
            this.groupBox1.Controls.Add(this.txtTotalDebt);
            this.groupBox1.Controls.Add(this.txtTotalExpense);
            this.groupBox1.Controls.Add(this.txtTotalIncome);
            this.groupBox1.Controls.Add(this.lblTotalIncome);
            this.groupBox1.Controls.Add(this.lblCashBalance);
            this.groupBox1.Controls.Add(this.lblTotalExpense);
            this.groupBox1.Controls.Add(this.lblTotalAssets);
            this.groupBox1.Controls.Add(this.lblTotalDebt);
            this.groupBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 17F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.groupBox1.Location = new System.Drawing.Point(36, 37);
            this.groupBox1.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Padding = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.groupBox1.Size = new System.Drawing.Size(614, 420);
            this.groupBox1.TabIndex = 5;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "全体";
            // 
            // txtTotalAssets
            // 
            this.txtTotalAssets.Enabled = false;
            this.txtTotalAssets.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.txtTotalAssets.Location = new System.Drawing.Point(282, 329);
            this.txtTotalAssets.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtTotalAssets.Name = "txtTotalAssets";
            this.txtTotalAssets.Size = new System.Drawing.Size(298, 35);
            this.txtTotalAssets.TabIndex = 9;
            // 
            // txtCashBalance
            // 
            this.txtCashBalance.Enabled = false;
            this.txtCashBalance.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.txtCashBalance.Location = new System.Drawing.Point(282, 258);
            this.txtCashBalance.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtCashBalance.Name = "txtCashBalance";
            this.txtCashBalance.Size = new System.Drawing.Size(298, 35);
            this.txtCashBalance.TabIndex = 8;
            // 
            // txtTotalDebt
            // 
            this.txtTotalDebt.Enabled = false;
            this.txtTotalDebt.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.txtTotalDebt.Location = new System.Drawing.Point(282, 189);
            this.txtTotalDebt.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtTotalDebt.Name = "txtTotalDebt";
            this.txtTotalDebt.Size = new System.Drawing.Size(298, 35);
            this.txtTotalDebt.TabIndex = 7;
            // 
            // txtTotalExpense
            // 
            this.txtTotalExpense.Enabled = false;
            this.txtTotalExpense.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.txtTotalExpense.Location = new System.Drawing.Point(282, 120);
            this.txtTotalExpense.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtTotalExpense.Name = "txtTotalExpense";
            this.txtTotalExpense.Size = new System.Drawing.Size(298, 35);
            this.txtTotalExpense.TabIndex = 6;
            // 
            // txtTotalIncome
            // 
            this.txtTotalIncome.Enabled = false;
            this.txtTotalIncome.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.txtTotalIncome.Location = new System.Drawing.Point(282, 52);
            this.txtTotalIncome.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtTotalIncome.Name = "txtTotalIncome";
            this.txtTotalIncome.Size = new System.Drawing.Size(298, 35);
            this.txtTotalIncome.TabIndex = 5;
            // 
            // lblTotalIncome
            // 
            this.lblTotalIncome.AutoSize = true;
            this.lblTotalIncome.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblTotalIncome.Location = new System.Drawing.Point(138, 57);
            this.lblTotalIncome.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblTotalIncome.Name = "lblTotalIncome";
            this.lblTotalIncome.Size = new System.Drawing.Size(131, 29);
            this.lblTotalIncome.TabIndex = 0;
            this.lblTotalIncome.Text = "総収入（１）";
            // 
            // lblCashBalance
            // 
            this.lblCashBalance.AutoSize = true;
            this.lblCashBalance.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblCashBalance.Location = new System.Drawing.Point(26, 263);
            this.lblCashBalance.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblCashBalance.Name = "lblCashBalance";
            this.lblCashBalance.Size = new System.Drawing.Size(240, 29);
            this.lblCashBalance.TabIndex = 3;
            this.lblCashBalance.Text = "現金残高（１－２＋３）";
            // 
            // lblTotalExpense
            // 
            this.lblTotalExpense.AutoSize = true;
            this.lblTotalExpense.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblTotalExpense.Location = new System.Drawing.Point(138, 125);
            this.lblTotalExpense.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblTotalExpense.Name = "lblTotalExpense";
            this.lblTotalExpense.Size = new System.Drawing.Size(131, 29);
            this.lblTotalExpense.TabIndex = 1;
            this.lblTotalExpense.Text = "総支出（２）";
            // 
            // lblTotalAssets
            // 
            this.lblTotalAssets.AutoSize = true;
            this.lblTotalAssets.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblTotalAssets.Location = new System.Drawing.Point(94, 334);
            this.lblTotalAssets.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblTotalAssets.Name = "lblTotalAssets";
            this.lblTotalAssets.Size = new System.Drawing.Size(173, 29);
            this.lblTotalAssets.TabIndex = 4;
            this.lblTotalAssets.Text = "総資産（１－２）";
            // 
            // lblTotalDebt
            // 
            this.lblTotalDebt.AutoSize = true;
            this.lblTotalDebt.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblTotalDebt.Location = new System.Drawing.Point(164, 194);
            this.lblTotalDebt.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblTotalDebt.Name = "lblTotalDebt";
            this.lblTotalDebt.Size = new System.Drawing.Size(106, 29);
            this.lblTotalDebt.TabIndex = 2;
            this.lblTotalDebt.Text = "負債（３）";
            // 
            // tabPage2
            // 
            this.tabPage2.Controls.Add(this.panelYosan);
            this.tabPage2.Controls.Add(this.dtpYearMonthYosan);
            this.tabPage2.Controls.Add(this.lblYearMonthYosan);
            this.tabPage2.Location = new System.Drawing.Point(4, 29);
            this.tabPage2.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tabPage2.Name = "tabPage2";
            this.tabPage2.Padding = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tabPage2.Size = new System.Drawing.Size(704, 965);
            this.tabPage2.TabIndex = 2;
            this.tabPage2.Text = "予算";
            this.tabPage2.UseVisualStyleBackColor = true;
            // 
            // panelYosan
            // 
            this.panelYosan.Location = new System.Drawing.Point(22, 78);
            this.panelYosan.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.panelYosan.Name = "panelYosan";
            this.panelYosan.Size = new System.Drawing.Size(642, 854);
            this.panelYosan.TabIndex = 10;
            // 
            // dtpYearMonthYosan
            // 
            this.dtpYearMonthYosan.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.dtpYearMonthYosan.CalendarFont = new System.Drawing.Font("MS Gothic", 16.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.dtpYearMonthYosan.CalendarForeColor = System.Drawing.Color.Black;
            this.dtpYearMonthYosan.CalendarMonthBackground = System.Drawing.SystemColors.Highlight;
            this.dtpYearMonthYosan.CalendarTitleForeColor = System.Drawing.Color.Red;
            this.dtpYearMonthYosan.CustomFormat = "yyyy年MM月";
            this.dtpYearMonthYosan.Font = new System.Drawing.Font("MS Gothic", 16F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.dtpYearMonthYosan.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpYearMonthYosan.Location = new System.Drawing.Point(120, 9);
            this.dtpYearMonthYosan.Name = "dtpYearMonthYosan";
            this.dtpYearMonthYosan.ShowUpDown = true;
            this.dtpYearMonthYosan.Size = new System.Drawing.Size(224, 39);
            this.dtpYearMonthYosan.TabIndex = 8;
            this.dtpYearMonthYosan.Value = new System.DateTime(2025, 11, 27, 0, 0, 0, 0);
            // 
            // lblYearMonthYosan
            // 
            this.lblYearMonthYosan.AutoSize = true;
            this.lblYearMonthYosan.BackColor = System.Drawing.Color.Transparent;
            this.lblYearMonthYosan.Font = new System.Drawing.Font("Microsoft Sans Serif", 16F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblYearMonthYosan.ForeColor = System.Drawing.Color.Red;
            this.lblYearMonthYosan.Location = new System.Drawing.Point(9, 12);
            this.lblYearMonthYosan.Name = "lblYearMonthYosan";
            this.lblYearMonthYosan.Size = new System.Drawing.Size(100, 37);
            this.lblYearMonthYosan.TabIndex = 9;
            this.lblYearMonthYosan.Text = "年月：";
            // 
            // tabYosan
            // 
            this.tabYosan.Controls.Add(this.tabPage2);
            this.tabYosan.Controls.Add(this.tabAll);
            this.tabYosan.Location = new System.Drawing.Point(20, 18);
            this.tabYosan.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tabYosan.Name = "tabYosan";
            this.tabYosan.SelectedIndex = 0;
            this.tabYosan.Size = new System.Drawing.Size(712, 998);
            this.tabYosan.TabIndex = 0;
            // 
            // DashboardForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(750, 1034);
            this.Controls.Add(this.tabYosan);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "DashboardForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "ダッシュボード";
            this.tabAll.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.chartTotal)).EndInit();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.tabPage2.ResumeLayout(false);
            this.tabPage2.PerformLayout();
            this.tabYosan.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TabPage tabAll;
        private System.Windows.Forms.DataVisualization.Charting.Chart chartTotal;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.TextBox txtTotalAssets;
        private System.Windows.Forms.TextBox txtCashBalance;
        private System.Windows.Forms.TextBox txtTotalDebt;
        private System.Windows.Forms.TextBox txtTotalExpense;
        private System.Windows.Forms.TextBox txtTotalIncome;
        private System.Windows.Forms.Label lblTotalIncome;
        private System.Windows.Forms.Label lblCashBalance;
        private System.Windows.Forms.Label lblTotalExpense;
        private System.Windows.Forms.Label lblTotalAssets;
        private System.Windows.Forms.Label lblTotalDebt;
        private System.Windows.Forms.TabPage tabPage2;
        private System.Windows.Forms.Panel panelYosan;
        private System.Windows.Forms.DateTimePicker dtpYearMonthYosan;
        private System.Windows.Forms.Label lblYearMonthYosan;
        private System.Windows.Forms.TabControl tabYosan;
    }
}