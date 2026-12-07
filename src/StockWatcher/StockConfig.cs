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
            _entries = ParseEntries(stockListStr);
            SyncCacheFromEntries();
            var refreshIntervalStr = INIHelper.Read(CONFIG_PATH, INI_PROPERTY_REFRESH_INTERVAL, DEFAULT_REFRESH_INTERVAL);
            int refreshInterval = 3;
            if (!int.TryParse(refreshIntervalStr, out refreshInterval))
            {
                INIHelper.Write(CONFIG_PATH, INI_PROPERTY_REFRESH_INTERVAL, DEFAULT_REFRESH_INTERVAL);
            }
            _RefreshInterval = refreshInterval;
        }

        /// <summary>
        /// 解析 STOCK_LIST 原始文本：项格式 代码[:成本价[:持仓数量]]，逗号分隔。
        /// 例：600498、600498:25.50、600498:25.50:1000、600498::1000。
        /// </summary>
        private static List<StockEntry> ParseEntries(string raw)
        {
            var list = new List<StockEntry>();
            if (string.IsNullOrEmpty(raw))
            {
                return list;
            }
            foreach (var item in raw.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var part = item.Trim();
                if (part.Length == 0)
                {
                    continue;
                }
                var entry = new StockEntry();
                string[] segs = part.Split(':');
                entry.Code = segs[0].Trim();
                if (segs.Length > 1 && segs[1].Trim().Length > 0)
                {
                    float cost;
                    if (float.TryParse(segs[1].Trim(), out cost))
                    {
                        entry.Cost = cost;
                    }
                }
                if (segs.Length > 2 && segs[2].Trim().Length > 0)
                {
                    float shares;
                    if (float.TryParse(segs[2].Trim(), out shares))
                    {
                        entry.Shares = shares;
                    }
                }
                if (entry.Code.Length > 0)
                {
                    list.Add(entry);
                }
            }
            return list;
        }

        private static void SyncCacheFromEntries()
        {
            if (_StockList == null)
            {
                _StockList = new List<string>();
            }
            _StockList.Clear();
            _costMap.Clear();
            _sharesMap.Clear();
            foreach (var entry in _entries)
            {
                _StockList.Add(entry.Code);
                if (entry.Cost > 0)
                {
                    _costMap[entry.Code] = entry.Cost;
                }
                if (entry.Shares > 0)
                {
                    _sharesMap[entry.Code] = entry.Shares;
                }
            }
        }

        /// <summary>
        /// 读取监控列表（含可选成本价/持仓数量），供设置窗口回显。
        /// </summary>
        public static List<StockEntry> LoadEntries()
        {
            var copy = new List<StockEntry>();
            foreach (var entry in _entries)
            {
                var e = new StockEntry();
                e.Code = entry.Code;
                e.Cost = entry.Cost;
                e.Shares = entry.Shares;
                copy.Add(e);
            }
            return copy;
        }

        /// <summary>
        /// 保存监控列表（含可选成本价/持仓数量），写回配置文件并更新缓存。
        /// </summary>
        public static void SaveEntries(List<StockEntry> entries)
        {
            _entries = new List<StockEntry>();
            var parts = new List<string>();
            var seen = new HashSet<string>();
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.Code) || seen.Contains(entry.Code))
                    {
                        continue;
                    }
                    seen.Add(entry.Code);
                    _entries.Add(entry);
                    parts.Add(FormatEntry(entry));
                }
            }
            if (parts.Count == 0)
            {
                parts.Add(CODE_SH_STOCK);
                parts.Add(CODE_SZ_STOCK);
            }
            SyncCacheFromEntries();
            INIHelper.Write(CONFIG_PATH, INI_PROPERTY_STOCK_LIST, string.Join(",", parts.ToArray()));
        }

        private static string FormatEntry(StockEntry entry)
        {
            string item = entry.Code;
            if (entry.Cost > 0 || entry.Shares > 0)
            {
                item += ":" + (entry.Cost > 0 ? entry.Cost.ToString("0.###") : "");
            }
            if (entry.Shares > 0)
            {
                item += ":" + entry.Shares.ToString("0.###");
            }
            return item;
        }

        /// <summary>
        /// 查询指定股票的成本价；未填写时返回 0。
        /// </summary>
        public static float GetCost(string code)
        {
            float cost;
            if (_costMap.TryGetValue(code, out cost))
            {
                return cost;
            }
            return 0f;
        }

        /// <summary>
        /// 查询指定股票的持仓数量；未填写时返回 0。
        /// </summary>
        public static float GetShares(string code)
        {
            float shares;
            if (_sharesMap.TryGetValue(code, out shares))
            {
                return shares;
            }
            return 0f;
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

        private static List<string> _StockList = new List<string>();
        private static List<StockEntry> _entries = new List<StockEntry>();
        private static readonly Dictionary<string, float> _costMap = new Dictionary<string, float>();
        private static readonly Dictionary<string, float> _sharesMap = new Dictionary<string, float>();

        public static List<string> StockList
        {
            get
            {
                return _StockList;
            }
            set
            {
                var codes = value ?? new List<string>();
                // 保留已有成本价，重新组织后写回配置文件
                var entries = new List<StockEntry>();
                foreach (var code in codes)
                {
                    if (string.IsNullOrEmpty(code))
                    {
                        continue;
                    }
                    var entry = new StockEntry();
                    entry.Code = code;
                    entry.Cost = GetCost(code);
                    entries.Add(entry);
                }
                SaveEntries(entries);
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

    /// <summary>
    /// 监控项：股票代码 + 可选成本价 + 可选持仓数量（0 表示未填写）。
    /// </summary>
    public class StockEntry
    {
        public string Code;
        public float Cost;
        public float Shares;
    }
}
