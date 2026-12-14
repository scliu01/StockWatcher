using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StockWatcher
{
    /// <summary>
    /// 悬浮窗：无边框、置顶、可拖动、圆角，托管 StockPreviewControl。
    /// 支持两种显示模式：桌面悬浮（FLOAT）/ 贴靠任务栏（DOCK）。
    /// 贴靠模式下窗口吸附在任务栏带内（默认位于时钟左侧），跟随任务栏移动/缩放，
    /// 可沿任务栏横向拖动调整位置。
    /// </summary>
    public class frmFloat : Form
    {
        /// <summary>
        /// 贴靠模式下的透明键色：窗口本体完全透明，
        /// 真实任务栏（含渐变/亚克力层）直接透出。
        /// </summary>
        public static readonly Color TRANSPARENT_KEY = Color.FromArgb(251, 0, 251);

        /// <summary>与托盘抽屉箭头的固定间距（像素）。</summary>
        private const int TRAY_GAP = 8;
        /// <summary>找不到托盘区时的回退保留宽度（逻辑像素，时钟+托盘）。</summary>
        private const int TRAY_RESERVE_DP = 300;

        private StockPreviewControl _stockControl;
        private bool _dragging;
        private Point _dragStartScreenOffset;
        private bool _dockMode;
        private Timer _dockTimer;
        private bool _dockPaused = false;
        private Color _lastTextBg = Color.Empty;
        private bool _lightMode = false;
        private bool _inTopMostReassert = false;
        private int _errLogCount = 0;

        public frmFloat()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Black;
            Padding = new Padding(4);
            Opacity = 0.94;
            ClientSize = new Size(212, 62);
            MinimumSize = new Size(100, 30);
            Text = "StockWatcher 悬浮窗";

            _stockControl = new StockPreviewControl();
            _stockControl.Dock = DockStyle.Fill;
            Controls.Add(_stockControl);

            // 行情更新时，悬浮模式自动贴合内容尺寸（分辨率/DPI 自适应）
            _stockControl.StockUpdated += new Action<StockModel>(StockControl_StockUpdated);

            // 双击透明区域也可查看详情
            this.MouseDoubleClick += new MouseEventHandler(Form_MouseDoubleClick);

            HookDrag(this);
            HookDrag(_stockControl);
            foreach (Control c in _stockControl.Controls)
            {
                HookDrag(c);
            }
        }

        public StockPreviewControl StockControl
        {
            get { return _stockControl; }
        }

        public bool DockMode
        {
            get { return _dockMode; }
        }

        public void SaveWindowPosition()
        {
            StockConfig.SaveWindowPosition(Location);
        }

        /// <summary>
        /// 切换贴靠任务栏模式。
        /// </summary>
        public void SetDockMode(bool on)
        {
            if (_dockMode == on)
            {
                return;
            }
            _dockMode = on;
            StockConfig.DisplayMode = on ? "DOCK" : "FLOAT";
            if (on)
            {
                // 贴靠模式：窗口本体纯透明，真实任务栏透出
                Padding = new Padding(2);
                Opacity = 1.0;
                TransparencyKey = TRANSPARENT_KEY;
                BackColor = TRANSPARENT_KEY;
                _stockControl.SetTransparent(true);
                ApplyDock(true);
                SyncBackgroundWithTaskbar();
                if (_dockTimer == null)
                {
                    _dockTimer = new Timer();
                    _dockTimer.Interval = 500;
                    _dockTimer.Tick += new EventHandler(DockTimer_Tick);
                }
                _lastTextBg = Color.Empty;
                _lightMode = false;
                _dockTimer.Start();
                TopMost = true;
            }
            else
            {
                // 悬浮模式：恢复黑色半透明样式，尺寸贴合内容（DPI 自适应）
                Padding = new Padding(4);
                Opacity = 0.94;
                TransparencyKey = Color.Empty;
                BackColor = Color.Black;
                _stockControl.SetTransparent(false);
                _stockControl.SetTextBackground(Color.Black);
                _stockControl.SetTextTheme(false);
                if (_dockTimer != null)
                {
                    _dockTimer.Stop();
                }
                ClientSize = _stockControl.MeasureCompactSize();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (string.Equals(StockConfig.DisplayMode, "DOCK", StringComparison.OrdinalIgnoreCase))
            {
                SetDockMode(true);
                return;
            }
            // 桌面悬浮模式：恢复上次位置或默认右上角
            ClientSize = _stockControl.MeasureCompactSize();
            Point p = StockConfig.LoadWindowPosition();
            if (p.X > -100000)
            {
                Screen screen = Screen.FromPoint(p);
                Rectangle wa = screen.WorkingArea;
                if (p.X < wa.Left || p.X > wa.Right - 60)
                {
                    p.X = wa.Right - Width - 20;
                }
                if (p.Y < wa.Top || p.Y > wa.Bottom - 60)
                {
                    p.Y = wa.Top + 20;
                }
                Location = p;
            }
            else
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(wa.Right - Width - 20, wa.Top + 20);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && _dockMode)
            {
                ApplyDock(false);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 贴靠模式位置自动计算（固定距托盘箭头），无需保存
            if (!_dockMode)
            {
                SaveWindowPosition();
            }
            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Region = new Region(GetRoundedPath(ClientRectangle, _dockMode ? 8 : 10));
        }

        #region 任务栏贴靠

        private void DockTimer_Tick(object sender, EventArgs e)
        {
            // 隐藏/拖动/弹窗期间跳过：避免定时器把窗口拽回原位置、重新显示、
            // 置顶重排关闭设置窗口的下拉列表、以及重绘闪烁
            if (_dockMode && !_dragging && !_dockPaused && Visible)
            {
                try
                {
                    ApplyDock(false);
                    SyncBackgroundWithTaskbar();
                }
                catch (Exception ex)
                {
                    // 锁屏/息屏/休眠唤醒等场景可能出现屏显句柄异常，忽略并限频记录
                    if (_errLogCount < 3)
                    {
                        _errLogCount++;
                        Util.Log("贴靠定时器异常（已忽略）", ex);
                    }
                }
            }
        }

        /// <summary>
        /// 暂停/恢复贴靠定时循环（定位、置顶重排、背景同步）。
        /// 设置窗口等模态弹窗打开期间必须暂停：每 500ms 的 SetWindowPos
        /// 置顶重排会导致 ComboBox 下拉列表刚展开就被系统自动收回。
        /// </summary>
        public void SetDockPaused(bool paused)
        {
            _dockPaused = paused;
            if (!paused && _dockMode)
            {
                try
                {
                    ApplyDock(false);
                    SyncBackgroundWithTaskbar();
                }
                catch (Exception ex)
                {
                    if (_errLogCount < 3)
                    {
                        _errLogCount++;
                        Util.Log("恢复贴靠异常（已忽略）", ex);
                    }
                }
            }
        }

        /// <summary>
        /// 贴靠模式背景处理：窗口本体保持纯透明（真实任务栏渐变层透出），
        /// 仅把任务栏当前底色同步到文字衬底（衬底紧贴文字、与任务栏同色而隐形），
        /// 并按亮度切换文字配色。
        /// 带迟滞：颜色变化超过阈值才更新，主题亮暗切换带死区，避免闪烁。
        /// 整体异常保护：屏显不可用（锁屏/息屏等）时静默跳过，不影响程序运行。
        /// </summary>
        private void SyncBackgroundWithTaskbar()
        {
            try
            {
                Color c = SampleTaskbarColor();
                if (c == Color.Empty)
                {
                    return;
                }
                if (_lastTextBg != Color.Empty)
                {
                    int delta = Math.Abs(c.R - _lastTextBg.R) + Math.Abs(c.G - _lastTextBg.G) + Math.Abs(c.B - _lastTextBg.B);
                    if (delta < 24)
                    {
                        return;
                    }
                }
                _lastTextBg = c;
                _stockControl.SetTextBackground(c);

                int lum = (c.R * 299 + c.G * 587 + c.B * 114) / 1000;
                bool wantLight = lum > 140;
                // 亮度死区：避免临界值附近反复翻转配色导致闪烁
                if (wantLight != _lightMode && Math.Abs(lum - 140) < 15)
                {
                    wantLight = _lightMode;
                }
                if (wantLight != _lightMode)
                {
                    _lightMode = wantLight;
                    _stockControl.SetTextTheme(wantLight);
                }
            }
            catch (Exception ex)
            {
                if (_errLogCount < 3)
                {
                    _errLogCount++;
                    Util.Log("同步任务栏背景异常（已忽略）", ex);
                }
            }
        }

        /// <summary>
        /// 在窗口上/下/左/右 2px 处的任务栏空白带上取样，取平均色。
        /// </summary>
        private Color SampleTaskbarColor()
        {
            Rectangle tb = GetTaskbarRect();
            if (tb.IsEmpty)
            {
                return Color.Empty;
            }
            List<Point> pts = new List<Point>();
            int cx = Left + Width / 2;
            int cy = Top + Height / 2;
            if (Top - 2 >= tb.Top + 1)
            {
                pts.Add(new Point(cx, Top - 2));
            }
            if (Bottom + 2 <= tb.Bottom - 1)
            {
                pts.Add(new Point(cx, Bottom + 2));
            }
            if (Left - 2 >= tb.Left + 2)
            {
                pts.Add(new Point(Left - 2, cy));
            }
            if (Right + 2 <= tb.Right - 2)
            {
                pts.Add(new Point(Right + 2, cy));
            }
            if (pts.Count == 0)
            {
                return Color.Empty;
            }
            int r = 0;
            int g = 0;
            int b = 0;
            int n = 0;
            foreach (Point p in pts)
            {
                try
                {
                    using (Bitmap bmp = new Bitmap(1, 1))
                    {
                        using (Graphics gr = Graphics.FromImage(bmp))
                        {
                            gr.CopyFromScreen(p.X, p.Y, 0, 0, new Size(1, 1));
                        }
                        Color c = bmp.GetPixel(0, 0);
                        r += c.R;
                        g += c.G;
                        b += c.B;
                        n++;
                    }
                }
                catch
                {
                    // 锁屏/息屏/休眠唤醒时屏幕 DC 可能不可用（句柄无效），跳过该采样点
                }
            }
            if (n == 0)
            {
                return Color.Empty;
            }
            return Color.FromArgb(r / n, g / n, b / n);
        }

        /// <summary>
        /// 计算并应用贴靠位置：固定在托盘抽屉箭头左侧 TRAY_GAP 处，
        /// 宽度贴合四宫格内容（分辨率/DPI 自适应），高度贴合任务栏带。
        /// </summary>
        private void ApplyDock(bool resetSize)
        {
            Rectangle tb = GetTaskbarRect();
            if (tb.IsEmpty)
            {
                return;
            }
            int bandH = tb.Height - 6;
            if (bandH < 30)
            {
                bandH = 30;
            }
            Size compact = _stockControl.MeasureCompactSize();
            int w = compact.Width;
            if (w > tb.Width - 8)
            {
                w = tb.Width - 8;
            }
            if (w < 100)
            {
                w = 100;
            }
            if (resetSize || w != ClientSize.Width || bandH != ClientSize.Height)
            {
                ClientSize = new Size(w, bandH);
            }
            int x = GetTrayLeft(tb) - TRAY_GAP - Width;
            if (x < tb.Left)
            {
                x = tb.Left + 2;
            }
            int y = tb.Top + (tb.Height - Height) / 2;
            Location = new Point(x, y);
            RaiseTopMost();
        }

        /// <summary>
        /// 获取托盘通知区（含抽屉箭头）的左边缘 X；
        /// 找不到时按 DPI 缩放的回退保留宽度估算。
        /// </summary>
        private int GetTrayLeft(Rectangle tb)
        {
            IntPtr shell = Native.FindWindow("Shell_TrayWnd", null);
            if (shell != IntPtr.Zero)
            {
                IntPtr tray = Native.FindWindowEx(shell, IntPtr.Zero, "TrayNotifyWnd", null);
                if (tray != IntPtr.Zero)
                {
                    Native.RECT tr;
                    if (Native.GetWindowRect(tray, out tr))
                    {
                        return tr.Left;
                    }
                }
            }
            float scale = 1f;
            try
            {
                using (Graphics g = CreateGraphics())
                {
                    scale = g.DpiX / 96f;
                }
            }
            catch { }
            return tb.Right - (int)(TRAY_RESERVE_DP * scale);
        }

        /// <summary>
        /// 获取当前窗口所在显示器的任务栏矩形。
        /// </summary>
        private Rectangle GetTaskbarRect()
        {
            Screen scr = Screen.FromPoint(new Point(Left + Width / 2, Top + Height / 2));
            Rectangle[] candidates = new Rectangle[2];
            int n = 0;
            IntPtr h = Native.FindWindow("Shell_TrayWnd", null);
            Native.RECT nr;
            if (h != IntPtr.Zero && Native.GetWindowRect(h, out nr))
            {
                candidates[n++] = new Rectangle(nr.Left, nr.Top, nr.Right - nr.Left, nr.Bottom - nr.Top);
            }
            h = Native.FindWindow("Shell_SecondaryTrayWnd", null);
            if (h != IntPtr.Zero && Native.GetWindowRect(h, out nr))
            {
                candidates[n++] = new Rectangle(nr.Left, nr.Top, nr.Right - nr.Left, nr.Bottom - nr.Top);
            }
            Rectangle best = Rectangle.Empty;
            long bestArea = -1;
            for (int i = 0; i < n; i++)
            {
                Rectangle inter = Rectangle.Intersect(candidates[i], scr.Bounds);
                long area = inter.Width * (long)inter.Height;
                if (area > bestArea)
                {
                    bestArea = area;
                    best = candidates[i];
                }
            }
            if (best != Rectangle.Empty)
            {
                return best;
            }
            // 回退：按该显示器工作区底部带计算（假设任务栏在底部）
            Rectangle wa = scr.WorkingArea;
            int bandH = scr.Bounds.Bottom - wa.Bottom;
            if (bandH <= 0)
            {
                bandH = 48;
            }
            return new Rectangle(scr.Bounds.Left, scr.Bounds.Bottom - bandH, scr.Bounds.Width, bandH);
        }

        private void RaiseTopMost()
        {
            // 窗口隐藏时不执行：SWP_SHOWWINDOW 会把已隐藏的窗口重新显示出来
            if (Handle == IntPtr.Zero || !Visible)
            {
                return;
            }
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        #endregion

        #region 边缘拖拽伸缩

        private const int WM_NCHITTEST = 0x84;
        private const int WM_WINDOWPOSCHANGED = 0x0047;
        private const int WM_DPICHANGED = 0x02E0;
        private const int HTCLIENT = 1;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST)
            {
                // 已移除伸缩交互：整窗一律返回 HTCLIENT，
                // 即使像素是透明键色也可拖动/右键/双击，视觉透明不影响操作。
                m.Result = new IntPtr(HTCLIENT);
                return;
            }
            if (m.Msg == WM_DPICHANGED)
            {
                // 分辨率/DPI 变化：重新贴合内容尺寸与布局
                base.WndProc(ref m);
                if (!_dockMode)
                {
                    ApplyCompactSize();
                }
                else
                {
                    ApplyDock(true);
                }
                return;
            }
            if (m.Msg == WM_WINDOWPOSCHANGED)
            {
                base.WndProc(ref m);
                // 任务栏/其他置顶窗口抢占 Z 序后立即夺回顶层（防窗口"消失"、点击穿透）
                if (_dockMode && !_dragging && !_dockPaused && Visible && !_inTopMostReassert)
                {
                    _inTopMostReassert = true;
                    try
                    {
                        RaiseTopMost();
                    }
                    finally
                    {
                        _inTopMostReassert = false;
                    }
                }
                return;
            }
            base.WndProc(ref m);
        }

        #endregion

        private GraphicsPath GetRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        #region 拖动

        private void HookDrag(Control c)
        {
            c.MouseDown += new MouseEventHandler(Any_MouseDown);
            c.MouseMove += new MouseEventHandler(Any_MouseMove);
            c.MouseUp += new MouseEventHandler(Any_MouseUp);
        }

        private void Any_MouseDown(object sender, MouseEventArgs e)
        {
            // 贴靠模式位置固定（自动锚定托盘箭头旁），不可拖动；悬浮模式可拖动
            if (e.Button == MouseButtons.Left && !_dockMode)
            {
                _dragging = true;
                _dragStartScreenOffset = new Point(MousePosition.X - Location.X, MousePosition.Y - Location.Y);
            }
        }

        private void Any_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
            {
                return;
            }
            Location = new Point(MousePosition.X - _dragStartScreenOffset.X, MousePosition.Y - _dragStartScreenOffset.Y);
        }

        private void Form_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (_stockControl != null)
            {
                _stockControl.ShowDetail();
            }
        }

        /// <summary>
        /// 悬浮模式下行情变化时，窗口尺寸重新贴合内容（贴靠模式由定时器处理）。
        /// </summary>
        private void StockControl_StockUpdated(StockModel m)
        {
            if (_dockMode || _dragging)
            {
                return;
            }
            if (InvokeRequired)
            {
                BeginInvoke(new MethodInvoker(ApplyCompactSize));
                return;
            }
            ApplyCompactSize();
        }

        private void ApplyCompactSize()
        {
            Size compact = _stockControl.MeasureCompactSize();
            if (compact.Width != ClientSize.Width || compact.Height != ClientSize.Height)
            {
                ClientSize = compact;
            }
        }

        private void Any_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                // 右键弹出置顶菜单（不会被悬浮窗遮挡），按点击位置定位
                _dragging = false;
                Control c = sender as Control;
                Point screenPos = c != null ? c.PointToScreen(e.Location) : MousePosition;
                ShowContextMenu(screenPos);
                return;
            }
            if (!_dragging || e.Button != MouseButtons.Left)
            {
                return;
            }
            _dragging = false;
            StockConfig.SaveWindowPosition(Location);
        }

        #endregion

        #region 右键菜单

        private TopMostDropDown _dropDown;

        /// <summary>
        /// 在指定屏幕坐标弹出右键菜单（置顶菜单，不会被悬浮窗遮挡）。
        /// </summary>
        private void ShowContextMenu(Point screenPos)
        {
            if (_dropDown == null)
            {
                _dropDown = new TopMostDropDown();
                _dropDown.Items.Add(new ToolStripMenuItem("设置", null, MiSetting_Click));
                _dropDown.Items.Add(new ToolStripMenuItem("立即刷新", null, MiRefresh_Click));
                _dropDown.Items.Add(new ToolStripSeparator());
                _dropDown.Items.Add(new ToolStripMenuItem("隐藏", null, MiHide_Click));
                _dropDown.Items.Add(new ToolStripMenuItem("退出", null, MiExit_Click));
            }
            _dropDown.Show(this, PointToClient(screenPos));
        }

        private void MiSetting_Click(object sender, EventArgs e)
        {
            // 弹窗期间暂停贴靠定时循环，避免置顶重排关闭下拉列表
            SetDockPaused(true);
            try
            {
                frmSetting form = new frmSetting(_stockControl);
                form.ShowDialog();
            }
            finally
            {
                SetDockPaused(false);
            }
        }

        private void MiRefresh_Click(object sender, EventArgs e)
        {
            _stockControl.RefreshNow();
        }

        private void MiHide_Click(object sender, EventArgs e)
        {
            Hide();
        }

        private void MiExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        #endregion
    }

    /// <summary>
    /// 任务栏贴靠所需的 Win32 API。
    /// </summary>
    internal static class Native
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }

    /// <summary>
    /// 置顶下拉菜单：带 WS_EX_TOPMOST 样式，
    /// 保证浮在 TopMost 悬浮窗之上，不被遮挡。
    /// </summary>
    internal sealed class TopMostDropDown : ToolStripDropDown
    {
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000008; // WS_EX_TOPMOST
                return cp;
            }
        }
    }
}
