namespace YMH219_KeyEventLogger
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize          = new System.Drawing.Size(1120, 720);
            this.MinimumSize         = new System.Drawing.Size(900, 580);
            this.StartPosition       = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Name                = "MainForm";
            this.Text                = "YMH219-KeyEventLogger — Klavye Olay Analizörü";
            this.KeyPreview          = true;
            this.ResumeLayout(false);
        }
    }
}
