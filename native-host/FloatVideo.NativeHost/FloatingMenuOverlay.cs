using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FloatVideo.Poc.Services;

internal sealed class FloatingMenuOverlay : IDisposable
{
    private readonly OpacityManager opacityManager;
    private readonly Thread thread;
    private readonly ManualResetEventSlim ready = new(false);
    private ApplicationContext? context;
    private MenuButton? button;
    private OpacityPanel? panel;
    private Exception? startupError;

    public FloatingMenuOverlay(OpacityManager opacityManager)
    {
        this.opacityManager = opacityManager;
        thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "FloatVideo opacity menu"
        };
        thread.SetApartmentState(ApartmentState.STA);
    }

    public void Start()
    {
        thread.Start();
        ready.Wait();
        if (startupError is not null)
        {
            throw new InvalidOperationException(
                "Could not start the floating controls.",
                startupError
            );
        }
    }

    private void Run()
    {
        try
        {
            context = new ApplicationContext();
            panel = new OpacityPanel(opacityManager);
            button = new MenuButton(panel, opacityManager);
            _ = button.Handle;
            ready.Set();
            Application.Run(context);
            button.Dispose();
            panel.Dispose();
        }
        catch (Exception ex)
        {
            startupError = ex;
            ready.Set();
            Console.Error.WriteLine(ex);
        }
    }

    public void Dispose()
    {
        if (button?.IsHandleCreated == true)
        {
            try
            {
                button.BeginInvoke(new Action(() =>
                {
                    panel?.Hide();
                    button.Close();
                    context?.ExitThread();
                }));
                thread.Join(TimeSpan.FromSeconds(3));
            }
            catch (InvalidOperationException)
            {
                // The UI thread has already exited.
            }
        }
        ready.Dispose();
    }

    private sealed class MenuButton : Form
    {
        private const int SizePixels = 30;
        private const uint KeepOnTopWithoutFocus = 0x0010 | 0x0200;
        private readonly WindowManager windowManager = new();
        private readonly OpacityPanel panel;
        private readonly OpacityManager opacityManager;
        private readonly System.Windows.Forms.Timer timer;
        private long lastHoverTick;

        protected override bool ShowWithoutActivation => true;

        public MenuButton(
            OpacityPanel panel,
            OpacityManager opacityManager
        )
        {
            this.panel = panel;
            this.opacityManager = opacityManager;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            ClientSize = new Size(SizePixels, SizePixels);
            BackColor = Color.FromArgb(36, 38, 42);
            Opacity = 1;
            AccessibleName = "Opacidad de FloatVideo";
            using (var shape = new GraphicsPath())
            {
                shape.AddEllipse(0, 0, SizePixels, SizePixels);
                Region = new Region(shape);
            }

            Click += (_, _) =>
            {
                if (panel.Visible)
                {
                    panel.Hide();
                }
                else
                {
                    panel.RefreshStatus();
                    PositionPanel();
                    panel.Show();
                    panel.BringToFront();
                }
            };

            timer = new System.Windows.Forms.Timer { Interval = 100 };
            timer.Tick += (_, _) =>
            {
                try
                {
                    UpdatePosition();
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.Message);
                }
            };
            timer.Start();
        }

        protected override void OnPaint(PaintEventArgs args)
        {
            base.OnPaint(args);
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(Color.White);
            foreach (int y in new[] { 7, 14, 21 })
            {
                args.Graphics.FillEllipse(brush, 13, y, 4, 4);
            }
        }

        private void UpdatePosition()
        {
            var windows = windowManager.GetPictureInPictureWindows();
            if (windows.Count != 1 ||
                !GetWindowRect(windows[0].Handle, out var rect))
            {
                if (panel.Visible) panel.Hide();
                if (Visible) Hide();
                return;
            }

            var area = Screen.FromHandle(windows[0].Handle).WorkingArea;
            GetCursorPos(out var cursor);
            var cursorPoint = new Point(cursor.X, cursor.Y);
            bool overVideo = cursor.X >= rect.Left &&
                cursor.X < rect.Right &&
                cursor.Y >= rect.Top &&
                cursor.Y < rect.Bottom;
            bool overPanel = panel.Visible &&
                panel.Bounds.Contains(cursorPoint);
            long now = Environment.TickCount64;
            if (overVideo || overPanel)
            {
                lastHoverTick = now;
            }
            else if (panel.Visible && now - lastHoverTick > 600)
            {
                panel.Hide();
            }
            bool showButton = overVideo || panel.Visible ||
                now - lastHoverTick <= 600;
            if (!showButton)
            {
                if (Visible) Hide();
                return;
            }

            int x = Math.Clamp(
                rect.Right - 76,
                area.Left + 4,
                area.Right - SizePixels - 4
            );
            int y = Math.Clamp(
                rect.Top + 8,
                area.Top + 4,
                area.Bottom - SizePixels - 4
            );
            if (Location != new Point(x, y))
            {
                Location = new Point(x, y);
            }
            double windowOpacity =
                (opacityManager.RequestedOpacity ?? 100) / 100.0;
            double matchingOpacity = Math.Clamp(
                windowOpacity * (0.72 + 0.25 * windowOpacity),
                0.08,
                1.0
            );
            if (Math.Abs(Opacity - matchingOpacity) > 0.01)
            {
                Opacity = matchingOpacity;
            }
            if (!Visible) Show();
            SetWindowPos(
                Handle, new IntPtr(-1), x, y,
                Width, Height, KeepOnTopWithoutFocus
            );

            if (panel.Visible)
            {
                PositionPanel();
                panel.RefreshStatus();
                SetWindowPos(
                    panel.Handle, new IntPtr(-1),
                    panel.Left, panel.Top,
                    panel.Width, panel.Height,
                    KeepOnTopWithoutFocus
                );
            }
        }

        private void PositionPanel()
        {
            var area = Screen.FromPoint(Location).WorkingArea;
            int x = Math.Clamp(
                Right - panel.Width,
                area.Left + 8,
                area.Right - panel.Width - 8
            );
            int below = Bottom + 6;
            int above = Top - panel.Height - 6;
            int y = below + panel.Height <= area.Bottom - 8
                ? below
                : above >= area.Top + 8
                    ? above
                    : Math.Clamp(
                        below,
                        area.Top + 8,
                        area.Bottom - panel.Height - 8
                    );
            panel.Location = new Point(x, y);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }

    private sealed class OpacityPanel : Form
    {
        private readonly OpacityManager opacityManager;
        private readonly Label valueLabel;
        private readonly TrackBar slider;
        private readonly Button restore;
        private bool dragging;

        public OpacityPanel(OpacityManager opacityManager)
        {
            this.opacityManager = opacityManager;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            ClientSize = new Size(268, 132);
            BackColor = Color.FromArgb(27, 28, 32);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9);
            Opacity = 0.96;
            AccessibleName = "Controles de opacidad de FloatVideo";
            using (var shape = RoundedRectangle(268, 132, 12))
            {
                Region = new Region(shape);
            }

            Controls.Add(new Label
            {
                Text = "Opacidad",
                Location = new Point(14, 12),
                Size = new Size(150, 22),
                ForeColor = Color.White
            });
            valueLabel = new Label
            {
                Text = "100%",
                Location = new Point(210, 12),
                Size = new Size(44, 22),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.White
            };
            Controls.Add(valueLabel);

            slider = new TrackBar
            {
                Minimum = 10,
                Maximum = 100,
                Value = 100,
                TickStyle = TickStyle.None,
                Location = new Point(12, 39),
                Size = new Size(242, 38),
                BackColor = BackColor
            };
            slider.MouseDown += (_, _) => dragging = true;
            slider.MouseUp += (_, _) => dragging = false;
            slider.Scroll += (_, _) =>
            {
                try
                {
                    opacityManager.SetOpacity(slider.Value);
                    valueLabel.Text = slider.Value + "%";
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "FloatVideo");
                }
            };
            Controls.Add(slider);

            restore = new Button
            {
                Text = "Restaurar opacidad",
                Location = new Point(14, 83),
                Size = new Size(240, 34),
                BackColor = Color.FromArgb(57, 58, 65),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            restore.FlatAppearance.BorderSize = 0;
            restore.Click += (_, _) =>
            {
                try
                {
                    opacityManager.RestoreOpacity();
                    RefreshStatus();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "FloatVideo");
                }
            };
            Controls.Add(restore);
        }

        public void RefreshStatus()
        {
            try
            {
                var status = opacityManager.GetStatus();
                slider.Enabled = status.CanControl;
                restore.Enabled = status.Active;
                if (!dragging && status.Opacity is int value)
                {
                    slider.Value = Math.Clamp(value, 10, 100);
                    valueLabel.Text = value + "%";
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                slider.Enabled = false;
            }
        }

        private static GraphicsPath RoundedRectangle(
            int width, int height, int radius
        )
        {
            var path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(0, 0, diameter, diameter, 180, 90);
            path.AddArc(width - diameter, 0,
                diameter, diameter, 270, 90);
            path.AddArc(width - diameter, height - diameter,
                diameter, diameter, 0, 90);
            path.AddArc(0, height - diameter,
                diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PointCoordinates
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(
        out PointCoordinates point
    );

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(
        IntPtr window, out Rect rect
    );

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr window,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags
    );
}
