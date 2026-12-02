
namespace StockWatcher
{
    partial class StockPreviewControl
    {
        /// <summary> 
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            if (timer != null)
            {
                timer.Stop();
                timer.Dispose();
                timer = null;
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary> 
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.lblName = new System.Windows.Forms.Label();
            this.lblPrice = new System.Windows.Forms.Label();
            this.lblPct = new System.Windows.Forms.Label();
            this.lblAmt = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // lblName（左上：名称拼音首字母）
            // 
            this.lblName.AutoSize = true;
            this.lblName.BackColor = System.Drawing.Color.Transparent;
            this.lblName.Font = new System.Drawing.Font("Consolas", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblName.ForeColor = System.Drawing.Color.White;
            this.lblName.Location = new System.Drawing.Point(0, 0);
            this.lblName.Margin = new System.Windows.Forms.Padding(0);
            this.lblName.Name = "lblName";
            this.lblName.Padding = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblName.Size = new System.Drawing.Size(4, 15);
            this.lblName.TabIndex = 0;
            this.lblName.Text = "";
            this.lblName.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblName.DoubleClick += new System.EventHandler(this.GridLabel_DoubleClick);
            // 
            // lblPrice（右上：现价）
            // 
            this.lblPrice.AutoSize = true;
            this.lblPrice.BackColor = System.Drawing.Color.Transparent;
            this.lblPrice.Font = new System.Drawing.Font("Consolas", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblPrice.ForeColor = System.Drawing.Color.White;
            this.lblPrice.Location = new System.Drawing.Point(0, 0);
            this.lblPrice.Margin = new System.Windows.Forms.Padding(0);
            this.lblPrice.Name = "lblPrice";
            this.lblPrice.Padding = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblPrice.Size = new System.Drawing.Size(4, 15);
            this.lblPrice.TabIndex = 1;
            this.lblPrice.Text = "";
            this.lblPrice.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblPrice.DoubleClick += new System.EventHandler(this.GridLabel_DoubleClick);
            // 
            // lblPct（左下：涨跌幅）
            // 
            this.lblPct.AutoSize = true;
            this.lblPct.BackColor = System.Drawing.Color.Transparent;
            this.lblPct.Font = new System.Drawing.Font("Consolas", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblPct.ForeColor = System.Drawing.Color.White;
            this.lblPct.Location = new System.Drawing.Point(0, 0);
            this.lblPct.Margin = new System.Windows.Forms.Padding(0);
            this.lblPct.Name = "lblPct";
            this.lblPct.Padding = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblPct.Size = new System.Drawing.Size(4, 15);
            this.lblPct.TabIndex = 2;
            this.lblPct.Text = "";
            this.lblPct.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblPct.DoubleClick += new System.EventHandler(this.GridLabel_DoubleClick);
            // 
            // lblAmt（右下：涨跌额）
            // 
            this.lblAmt.AutoSize = true;
            this.lblAmt.BackColor = System.Drawing.Color.Transparent;
            this.lblAmt.Font = new System.Drawing.Font("Consolas", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblAmt.ForeColor = System.Drawing.Color.White;
            this.lblAmt.Location = new System.Drawing.Point(0, 0);
            this.lblAmt.Margin = new System.Windows.Forms.Padding(0);
            this.lblAmt.Name = "lblAmt";
            this.lblAmt.Padding = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblAmt.Size = new System.Drawing.Size(4, 15);
            this.lblAmt.TabIndex = 3;
            this.lblAmt.Text = "";
            this.lblAmt.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblAmt.DoubleClick += new System.EventHandler(this.GridLabel_DoubleClick);
            // 
            // lblStatus（加载/错误提示，四宫格整体居中）
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.BackColor = System.Drawing.Color.Transparent;
            this.lblStatus.Font = new System.Drawing.Font("Consolas", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblStatus.ForeColor = System.Drawing.Color.White;
            this.lblStatus.Location = new System.Drawing.Point(0, 0);
            this.lblStatus.Margin = new System.Windows.Forms.Padding(0);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Padding = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblStatus.Size = new System.Drawing.Size(4, 15);
            this.lblStatus.TabIndex = 4;
            this.lblStatus.Text = "正在加载行情";
            this.lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblStatus.Visible = true;
            // 
            // StockPreviewControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoSize = false;
            this.BackColor = System.Drawing.Color.Black;
            this.Controls.Add(this.lblName);
            this.Controls.Add(this.lblPrice);
            this.Controls.Add(this.lblPct);
            this.Controls.Add(this.lblAmt);
            this.Controls.Add(this.lblStatus);
            this.Name = "StockPreviewControl";
            this.Size = new System.Drawing.Size(180, 45);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.Label lblPrice;
        private System.Windows.Forms.Label lblPct;
        private System.Windows.Forms.Label lblAmt;
        private System.Windows.Forms.Label lblStatus;
    }
}
