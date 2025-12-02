namespace MoneyTrack.Forms
{
    partial class IncomeForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(IncomeForm));
            this.btnAdd = new System.Windows.Forms.Button();
            this.btnDelete = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnOK = new System.Windows.Forms.Button();
            this.panelInCome = new System.Windows.Forms.Panel();
            this.dtpThisMonth = new System.Windows.Forms.DateTimePicker();
            this.lblThisMonth = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // btnAdd
            // 
            this.btnAdd.Location = new System.Drawing.Point(405, 628);
            this.btnAdd.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(122, 46);
            this.btnAdd.TabIndex = 12;
            this.btnAdd.Text = "追加";
            this.btnAdd.UseVisualStyleBackColor = true;
            // 
            // btnDelete
            // 
            this.btnDelete.Location = new System.Drawing.Point(536, 628);
            this.btnDelete.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.btnDelete.Name = "btnDelete";
            this.btnDelete.Size = new System.Drawing.Size(122, 46);
            this.btnDelete.TabIndex = 11;
            this.btnDelete.Text = "削除";
            this.btnDelete.UseVisualStyleBackColor = true;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(801, 628);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(122, 46);
            this.btnCancel.TabIndex = 10;
            this.btnCancel.Text = "キャンセル";
            this.btnCancel.UseVisualStyleBackColor = true;
            // 
            // btnOK
            // 
            this.btnOK.Location = new System.Drawing.Point(666, 628);
            this.btnOK.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.btnOK.Name = "btnOK";
            this.btnOK.Size = new System.Drawing.Size(122, 46);
            this.btnOK.TabIndex = 9;
            this.btnOK.Text = "OK";
            this.btnOK.UseVisualStyleBackColor = true;
            // 
            // panelInCome
            // 
            this.panelInCome.Location = new System.Drawing.Point(20, 89);
            this.panelInCome.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.panelInCome.Name = "panelInCome";
            this.panelInCome.Size = new System.Drawing.Size(918, 529);
            this.panelInCome.TabIndex = 13;
            // 
            // dtpThisMonth
            // 
            this.dtpThisMonth.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.dtpThisMonth.CalendarFont = new System.Drawing.Font("MS Gothic", 16.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.dtpThisMonth.CalendarForeColor = System.Drawing.Color.Black;
            this.dtpThisMonth.CalendarMonthBackground = System.Drawing.SystemColors.Highlight;
            this.dtpThisMonth.CalendarTitleForeColor = System.Drawing.Color.Red;
            this.dtpThisMonth.CustomFormat = "yyyy年MM月";
            this.dtpThisMonth.Font = new System.Drawing.Font("MS Gothic", 16F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.dtpThisMonth.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpThisMonth.Location = new System.Drawing.Point(132, 23);
            this.dtpThisMonth.Name = "dtpThisMonth";
            this.dtpThisMonth.ShowUpDown = true;
            this.dtpThisMonth.Size = new System.Drawing.Size(224, 39);
            this.dtpThisMonth.TabIndex = 14;
            this.dtpThisMonth.Value = new System.DateTime(2025, 10, 13, 12, 47, 37, 0);
            // 
            // lblThisMonth
            // 
            this.lblThisMonth.AutoSize = true;
            this.lblThisMonth.BackColor = System.Drawing.Color.Transparent;
            this.lblThisMonth.Font = new System.Drawing.Font("Microsoft Sans Serif", 16F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblThisMonth.ForeColor = System.Drawing.Color.Red;
            this.lblThisMonth.Location = new System.Drawing.Point(21, 23);
            this.lblThisMonth.Name = "lblThisMonth";
            this.lblThisMonth.Size = new System.Drawing.Size(100, 37);
            this.lblThisMonth.TabIndex = 15;
            this.lblThisMonth.Text = "年月：";
            // 
            // IncomeForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(956, 692);
            this.Controls.Add(this.dtpThisMonth);
            this.Controls.Add(this.lblThisMonth);
            this.Controls.Add(this.panelInCome);
            this.Controls.Add(this.btnAdd);
            this.Controls.Add(this.btnDelete);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnOK);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "IncomeForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "収入";
            this.Load += new System.EventHandler(this.IncomeForm_Load_1);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Button btnDelete;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnOK;
        private System.Windows.Forms.Panel panelInCome;
        private System.Windows.Forms.DateTimePicker dtpThisMonth;
        private System.Windows.Forms.Label lblThisMonth;
    }
}