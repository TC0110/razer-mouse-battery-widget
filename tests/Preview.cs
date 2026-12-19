using RazerWidget;
internal static class Preview
{
    internal static void Save(string path)
    {
        using var form = new Form {
            FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(420, 88),
            BackColor = Color.FromArgb(30, 34, 41), ForeColor = Color.White,
            Font = new Font("Segoe UI", 10), AutoScaleMode = AutoScaleMode.None
        };
        int column = 0;
        foreach (int? level in new int?[] { 15, 60, 100, null })
        {
            using var icon = TrayIndicator.DrawIcon(level, Color.White);
            form.Controls.Add(new PictureBox { Image = icon.ToBitmap(), Bounds = new Rectangle(column + 36, 12, 32, 32) });
            form.Controls.Add(new Label { Text = level is null ? "Offline" : $"{level} %", TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(column, 48, 105, 26) });
            column += 105;
        }
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-10000, -10000);
        form.Show();
        form.Update();
        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, form.ClientRectangle);
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }
}
