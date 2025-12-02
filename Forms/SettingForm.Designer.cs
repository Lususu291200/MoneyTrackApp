namespace MoneyTrack.Forms
{
    partial class SettingForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SettingForm));
            this.SettingTab = new System.Windows.Forms.TabControl();
            this.tpCategories = new System.Windows.Forms.TabPage();
            this.tpYosan = new System.Windows.Forms.TabPage();
            this.tabFixedAmount = new System.Windows.Forms.TabPage();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnOK = new System.Windows.Forms.Button();
            this.btnDelete = new System.Windows.Forms.Button();
            this.btnAdd = new System.Windows.Forms.Button();
            this.SettingTab.SuspendLayout();
            this.SuspendLayout();
            // 
            // SettingTab
            // 
            this.SettingTab.Controls.Add(this.tpCategories);
            this.SettingTab.Controls.Add(this.tpYosan);
            this.SettingTab.Controls.Add(this.tabFixedAmount);
            this.SettingTab.Location = new System.Drawing.Point(18, 18);
            this.SettingTab.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.SettingTab.Name = "SettingTab";
            this.SettingTab.SelectedIndex = 0;
            this.SettingTab.Size = new System.Drawing.Size(790, 591);
            this.SettingTab.TabIndex = 0;
            // 
            // tpCategories
            // 
            this.tpCategories.Location = new System.Drawing.Point(4, 29);
            this.tpCategories.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tpCategories.Name = "tpCategories";
            this.tpCategories.Padding = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tpCategories.Size = new System.Drawing.Size(782, 558);
            this.tpCategories.TabIndex = 0;
            this.tpCategories.Text = "カテゴリー";
            this.tpCategories.UseVisualStyleBackColor = true;
            // 
            // tpYosan
            // 
            this.tpYosan.Location = new System.Drawing.Point(4, 29);
            this.tpYosan.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tpYosan.Name = "tpYosan";
            this.tpYosan.Padding = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tpYosan.Size = new System.Drawing.Size(782, 558);
            this.tpYosan.TabIndex = 1;
            this.tpYosan.Text = "予算";
            this.tpYosan.UseVisualStyleBackColor = true;
            // 
            // tabFixedAmount
            // 
            this.tabFixedAmount.Location = new System.Drawing.Point(4, 29);
            this.tabFixedAmount.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tabFixedAmount.Name = "tabFixedAmount";
            this.tabFixedAmount.Padding = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.tabFixedAmount.Size = new System.Drawing.Size(782, 558);
            this.tabFixedAmount.TabIndex = 2;
            this.tabFixedAmount.Text = "固定金額";
            this.tabFixedAmount.UseVisualStyleBackColor = true;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(660, 622);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(122, 46);
            this.btnCancel.TabIndex = 6;
            this.btnCancel.Text = "キャンセル";
            this.btnCancel.UseVisualStyleBackColor = true;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnOK
            // 
            this.btnOK.Location = new System.Drawing.Point(525, 622);
            this.btnOK.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.btnOK.Name = "btnOK";
            this.btnOK.Size = new System.Drawing.Size(122, 46);
            this.btnOK.TabIndex = 5;
            this.btnOK.Text = "OK";
            this.btnOK.UseVisualStyleBackColor = true;
            this.btnOK.Click += new System.EventHandler(this.btnOK_Click);
            // 
            // btnDelete
            // 
            this.btnDelete.Location = new System.Drawing.Point(394, 622);
            this.btnDelete.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.btnDelete.Name = "btnDelete";
            this.btnDelete.Size = new System.Drawing.Size(122, 46);
            this.btnDelete.TabIndex = 7;
            this.btnDelete.Text = "削除";
            this.btnDelete.UseVisualStyleBackColor = true;
            this.btnDelete.Click += new System.EventHandler(this.btnDelete_Click);
            // 
            // btnAdd
            // 
            this.btnAdd.Location = new System.Drawing.Point(264, 622);
            this.btnAdd.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(122, 46);
            this.btnAdd.TabIndex = 8;
            this.btnAdd.Text = "追加";
            this.btnAdd.UseVisualStyleBackColor = true;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // SettingForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(826, 686);
            this.Controls.Add(this.btnAdd);
            this.Controls.Add(this.btnDelete);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnOK);
            this.Controls.Add(this.SettingTab);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SettingForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "設定";
            this.SettingTab.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TabControl SettingTab;
        private System.Windows.Forms.TabPage tpCategories;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnOK;
        private System.Windows.Forms.Button btnDelete;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.TabPage tpYosan;
        private System.Windows.Forms.TabPage tabFixedAmount;
    }
}