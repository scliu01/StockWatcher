using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StockWatcher
{
    /// <summary>
    /// StockWatcher v1.5 - Win11 适配版（系统托盘 + 桌面悬浮窗/任务栏贴靠）
    /// 托盘图标悬停提示实时显示行情；悬浮窗可贴靠任务栏、可边缘拖拽伸缩；
    /// 贴靠模式下窗口背景自动同步任务栏当前区域底色。
    /// 无需管理员权限，无需 COM 注册。
    /// 命令行参数：dock=启动即贴靠任务栏，float=启动即桌面悬浮。
    /// </summary>
    public class Program
    {
        private static Mutex _mutex;
        private static NotifyIcon _trayIcon;
        private static Icon _trayIconImage;
        private static frmFloat _floatForm;
        private static ToolStripMenuItem _miAutoStart;
        private static bool _openSettingOnStart = false;

        private const string RUN_KEY_PATH = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RUN_VALUE_NAME = "StockWatcher";
        private const string APP_VERSION = "1.2";

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew = false;
            _mutex = new Mutex(true, "StockWatcher_Tray_Singleton_v" + APP_VERSION, out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("StockWatcher 已经在运行中。\r\n请查看屏幕右下角系统托盘中的股票图标。",
                    "StockWatcher", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // 命令行参数可覆盖显示模式
            if (args != null && args.Length > 0)
            {
                if (string.Equals(args[0], "dock", StringComparison.OrdinalIgnoreCase))
                {
                    StockConfig.DisplayMode = "DOCK";
                }
                else if (string.Equals(args[0], "float", StringComparison.OrdinalIgnoreCase))
                {
                    StockConfig.DisplayMode = "FLOAT";
                }
                else if (string.Equals(args[0], "setting", StringComparison.OrdinalIgnoreCase))
                {
                    // 启动后直接打开设置窗口
                    _openSettingOnStart = true;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 全局异常兜底：UI 线程未处理异常记录日志后忽略（不弹 .NET 崩溃框、不退出）；
            // 非 UI 线程未处理异常也记录日志便于排查。
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += new System.Threading.ThreadExceptionEventHandler(Application_ThreadException);
            AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);

            _floatForm = new frmFloat();
            _floatForm.StockControl.StockUpdated += new Action<StockModel>(StockControl_StockUpdated);
            _trayIcon = CreateTrayIcon();

            Util.Log("StockWatcher v" + APP_VERSION + " 托盘版启动，系统：" + Environment.OSVersion.VersionString);

            _floatForm.Show();

            if (_openSettingOnStart)
            {
                ShowSettingWindow();
            }

            Application.ApplicationExit += new EventHandler(Application_ApplicationExit);
            Application.Run();
        }

        /// <summary>
        /// UI 线程未处理异常：记录日志后忽略，避免弹出 .NET 异常对话框/进程退出。
        /// </summary>
        private static void Application_ThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            try
            {
                Util.Log("UI未处理异常（已忽略）", e.Exception);
            }
            catch { }
        }

        /// <summary>
        /// 非 UI 线程未处理异常：仅记录日志。
        /// </summary>
        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            try
            {
                Util.Log("非UI线程未处理异常", e.ExceptionObject as Exception);
            }
            catch { }
        }

        /// <summary>
        /// 打开设置窗口（托盘菜单/命令行 setting 共用）。
        /// 弹窗期间暂停悬浮窗的贴靠定时循环，避免置顶重排
        /// 导致设置窗口下拉列表被自动收回。
        /// </summary>
        private static void ShowSettingWindow()
        {
            if (_floatForm == null)
            {
                return;
            }
            _floatForm.SetDockPaused(true);
            try
            {
                frmSetting form = new frmSetting(_floatForm.StockControl);
                form.ShowDialog();
            }
            finally
            {
                _floatForm.SetDockPaused(false);
            }
        }

        private static void Application_ApplicationExit(object sender, EventArgs e)
        {
            try
            {
                if (_floatForm != null && !_floatForm.DockMode)
                {
                    _floatForm.SaveWindowPosition();
                }
            }
            catch { }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_trayIconImage != null && !object.ReferenceEquals(_trayIconImage, SystemIcons.Application))
            {
                _trayIconImage.Dispose();
                _trayIconImage = null;
            }
            if (_mutex != null)
            {
                _mutex.ReleaseMutex();
                _mutex.Dispose();
                _mutex = null;
            }
            Util.Log("StockWatcher 退出。");
        }

        private static void StockControl_StockUpdated(StockModel model)
        {
            if (_trayIcon == null)
            {
                return;
            }
            if (model == null)
            {
                _trayIcon.Text = "StockWatcher 股票看盘 v" + APP_VERSION;
                return;
            }
            // 托盘图标悬停提示实时行情
            string tip = model.Name + " " + model.CurrentPrice.ToString("F2") + " " + (model.PricePercent + "%");
            if (tip.Length > 60)
            {
                tip = tip.Substring(0, 60);
            }
            _trayIcon.Text = tip;
        }

        private static NotifyIcon CreateTrayIcon()
        {
            _trayIconImage = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (_trayIconImage == null)
            {
                _trayIconImage = SystemIcons.Application;
            }

            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem miToggle = new ToolStripMenuItem("显示/隐藏悬浮窗");
            miToggle.Click += new EventHandler(MiToggle_Click);
            ToolStripMenuItem miSetting = new ToolStripMenuItem("设置");
            miSetting.Click += new EventHandler(MiSetting_Click);
            _miAutoStart = new ToolStripMenuItem("开机自启");
            _miAutoStart.Checked = IsAutoStart();
            _miAutoStart.Click += new EventHandler(MiAutoStart_Click);
            ToolStripMenuItem miExit = new ToolStripMenuItem("退出");
            miExit.Click += new EventHandler(MiExit_Click);

            menu.Items.Add(miToggle);
            menu.Items.Add(miSetting);
            menu.Items.Add(_miAutoStart);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);
            menu.Opening += new System.ComponentModel.CancelEventHandler(Menu_Opening);

            NotifyIcon trayIcon = new NotifyIcon();
            trayIcon.Icon = _trayIconImage;
            trayIcon.Text = "StockWatcher 股票看盘 v" + APP_VERSION;
            trayIcon.Visible = true;
            trayIcon.ContextMenuStrip = menu;
            trayIcon.DoubleClick += new EventHandler(MiToggle_Click);
            return trayIcon;
        }

        private static void Menu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_miAutoStart != null)
            {
                _miAutoStart.Checked = IsAutoStart();
            }
        }

        private static void ToggleFloat()
        {
            if (_floatForm == null)
            {
                return;
            }
            if (_floatForm.Visible)
            {
                _floatForm.Hide();
            }
            else
            {
                _floatForm.Show();
            }
        }

        private static void MiToggle_Click(object sender, EventArgs e)
        {
            ToggleFloat();
        }

        private static void MiSetting_Click(object sender, EventArgs e)
        {
            ShowSettingWindow();
        }

        private static void MiAutoStart_Click(object sender, EventArgs e)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RUN_KEY_PATH, true))
                {
                    if (key == null)
                    {
                        Util.Error("无法打开注册表项：" + RUN_KEY_PATH);
                        return;
                    }
                    bool exists = key.GetValue(RUN_VALUE_NAME) != null;
                    if (exists)
                    {
                        key.DeleteValue(RUN_VALUE_NAME, false);
                    }
                    else
                    {
                        key.SetValue(RUN_VALUE_NAME, Application.ExecutablePath);
                    }
                }
            }
            catch (Exception ex)
            {
                Util.Error("设置开机自启失败：" + ex.Message);
            }
        }

        private static void MiExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private static bool IsAutoStart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RUN_KEY_PATH, false))
                {
                    if (key != null)
                    {
                        return key.GetValue(RUN_VALUE_NAME) != null;
                    }
                }
            }
            catch { }
            return false;
        }
    }
}
