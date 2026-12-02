using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace StockWatcher
{
    static class StockConfig
    {
        internal const string CODE_SH_STOCK_NUMBER = "000001";
        internal const string CODE_SZ_STOCK_NUMBER = "399001";
        internal const string CODE_SH_STOCK = "sh" + CODE_SH_STOCK_NUMBER;
        internal const string CODE_SZ_STOCK = "sz" + CODE_SZ_STOCK_NUMBER;

        internal static string LOG_PATH;

        private static string CONFIG_PATH;
        private const string DEFAULT_REFRESH_INTERVAL = "5";
        private const string DEFAULT_SETTING =
            INI_PROPERTY_REFRESH_INTERVAL + "=" + DEFAULT_REFRESH_INTERVAL + "\r\n" +
            INI_PROPERTY_STOCK_LIST + "=" + CODE_SH_STOCK + "," + CODE_SZ_STOCK;
        private const string INI_PROPERTY_STOCK_LIST = "STOCK_LIST";
        private const string INI_PROPERTY_REFRESH_INTERVAL = "REFRESH_INTERVAL";
        private const string INI_PROPERTY_WINDOW_X = "WINDOW_X";
        private const string INI_PROPERTY_WINDOW_Y = "WINDOW_Y";
        private const string INI_PROPERTY_DISPLAY_MODE = "DISPLAY_MODE";

        static StockConfig()
        {
            var configDir = @"c:\temp_stock_watcher\";
            if (!Directory.Exists(configDir))
            {
                Directory.CreateDirectory(configDir);
            }
            var logDir = @"c:\temp_stock_watcher\log\";
            if (!Directory.Exists(logDir))
            {
                Directory.CreateDirectory(logDir);
            }
            CONFIG_PATH = Path.Combine(configDir, "stock_watcher_config.ini");
            LOG_PATH = Path.Combine(logDir, DateTime.Now.ToString("yyyy-MM-dd") + ".log");
            LoadSetting();
        }

        private static void CheckSettingFile()
        {
            if (!File.Exists(CONFIG_PATH) || File.ReadAllText(CONFIG_PATH) == string.Empty)
            {
                File.WriteAllText(CONFIG_PATH, DEFAULT_SETTING);
            }
        }

        public static void LoadSetting()
        {
            CheckSettingFile();
            var stockListStr = INIHelper.Read(CONFIG_PATH, INI_PROPERTY_STOCK_LIST, CODE_SH_STOCK + "," + CODE_SZ_STOCK);
            if (_StockList == null)
            {
                _StockList = new List<string>();
            }
            _StockList.Clear();
            if (!string.IsNullOrEmpty(stockListStr))
            {
                _StockList.AddRange(from a in stockListStr.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                    select a.Trim());
            }
            var refreshIntervalStr = INIHelper.Read(CONFIG_PATH, INI_PROPERTY_REFRESH_INTERVAL, DEFAULT_REFRESH_INTERVAL);
            int refreshInterval = 3;
            if (!int.TryParse(refreshIntervalStr, out refreshInterval))
            {
                INIHelper.Write(CONFIG_PATH, INI_PROPERTY_REFRESH_INTERVAL, DEFAULT_REFRESH_INTERVAL);
            }
            _RefreshInterval = refreshInterval;
        }

        /// <summary>
        /// 读取悬浮窗上次保存的位置；未保存过时返回 (-100000, -100000)。
        /// </summary>
        public static Point LoadWindowPosition()
        {
            Point p = new Point(-100000, -100000);
            string xStr = INIHelper.Read(CONFIG_PATH, INI_PROPERTY_WINDOW_X, "");
            string yStr = INIHelper.Read(CONFIG_PATH, INI_PROPERTY_WINDOW_Y, "");
            int x, y;
            if (int.TryParse(xStr, out x) && int.TryParse(yStr, out y))
            {
                p = new Point(x, y);
            }
            return p;
        }

        public static void SaveWindowPosition(Point p)
        {
            INIHelper.Write(CONFIG_PATH, INI_PROPERTY_WINDOW_X, "" + p.X);
            INIHelper.Write(CONFIG_PATH, INI_PROPERTY_WINDOW_Y, "" + p.Y);
        }

        /// <summary>
        /// 显示模式：FLOAT=桌面悬浮，DOCK=贴靠任务栏。
        /// </summary>
        public static string DisplayMode
        {
            get
            {
                string mode = INIHelper.Read(CONFIG_PATH, INI_PROPERTY_DISPLAY_MODE, "DOCK");
                if (string.IsNullOrEmpty(mode))
                {
                    mode = "DOCK";
                }
                return mode.ToUpper();
            }
            set
            {
                INIHelper.Write(CONFIG_PATH, INI_PROPERTY_DISPLAY_MODE, (value ?? "DOCK").ToUpper());
            }
        }

        private static List<string> _StockList = null;
        public static List<string> StockList
        {
            get
            {
                return _StockList;
            }
            set
            {
                if (value == null)
                {
                    _StockList = new List<string>();
                }
                else
                {
                    _StockList = value;
                }
                var codeList = string.Join(",", _StockList.Where(p => !string.IsNullOrEmpty(p)).Distinct().ToArray());
                if (string.IsNullOrEmpty(codeList))
                {
                    codeList = CODE_SH_STOCK + "," + CODE_SZ_STOCK;
                }
                INIHelper.Write(CONFIG_PATH, INI_PROPERTY_STOCK_LIST, codeList);
            }
        }

        public static bool AddStock(string code)
        {
            var stockList = new List<string>(StockList);
            if (stockList.Contains(code))
            {
                return false;
            }
            stockList.Add(code);
            StockList = new List<string>(stockList);
            return true;
        }

        private static int _RefreshInterval = 3;
        public static int RefreshInterval
        {
            get
            {
                return _RefreshInterval * 1000;
            }
            set
            {
                if (value <= 0)
                {
                    _RefreshInterval = 3;
                }
                else
                {
                    _RefreshInterval = value;
                }
                INIHelper.Write(CONFIG_PATH, INI_PROPERTY_REFRESH_INTERVAL, "" + _RefreshInterval);
            }
        }
    }
}
