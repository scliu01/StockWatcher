using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace StockWatcher
{
    public partial class frmSetting : Form
    {
        private readonly StockPreviewControl userControl;
        public frmSetting(StockPreviewControl userControl)
        {
            InitializeComponent();
            this.userControl = userControl;
        }

        private void LoadStockList()
        {
            var entries = StockConfig.LoadEntries();
            var lines = new List<string>();
            foreach (var entry in entries)
            {
                string code = entry.Code.Length >= 6 ? entry.Code.Substring(entry.Code.Length - 6) : entry.Code;
                string line = code;
                if (entry.Cost > 0 || entry.Shares > 0)
                {
                    line += ":" + (entry.Cost > 0 ? entry.Cost.ToString("0.###") : "");
                }
                if (entry.Shares > 0)
                {
                    line += ":" + entry.Shares.ToString("0.###");
                }
                lines.Add(line);
            }
            this.textBoxStockList.Text = string.Join("\r\n", lines);
        }

        private void buttonForAddStock_Click(object sender, EventArgs e)
        {
            var input = Util.Input("请输入正确的股票代码：");
            var stockCode = Util.ReturnFixStockCode(input);
            if (stockCode == null)
            {
                Util.Error("您输入的股票代码【" + input + "】不是正确的股票代码或已存在！");
                return;
            }
            if (StockConfig.AddStock(stockCode))
            {
                LoadStockList();
            }
        }

        private void frmSetting_Load(object sender, EventArgs e)
        {
            // 下拉框健壮性：显式字体与项高，避免缩放/主题导致的渲染异常
            this.comboBoxForRefresh.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.comboBoxForRefresh.ItemHeight = 24;
            this.comboBoxForRefresh.DropDownHeight = 24 * 5 + 4;

            var defaultInterval = (StockConfig.RefreshInterval / 1000).ToString();
            int idx = this.comboBoxForRefresh.Items.IndexOf(defaultInterval);
            this.comboBoxForRefresh.SelectedIndex = idx >= 0 ? idx : 0;

            LoadStockList();
        }

        private void buttonSave_Click(object sender, EventArgs e)
        {
            if (this.comboBoxForRefresh.SelectedItem == null)
            {
                Util.Alert("请选择刷新间隔！");
                return;
            }
            var refreshInterval = int.Parse(this.comboBoxForRefresh.SelectedItem.ToString());
            var stockList = this.textBoxStockList.Text.Trim();
            var arr = stockList.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var entries = new List<StockEntry>();
            foreach (var item in arr)
            {
                var line = item.Trim();
                if (line.Length == 0)
                {
                    continue;
                }
                // 支持格式：代码 或 代码:成本价 或 代码:成本价:持仓数量（兼容逗号/全角分隔）
                string normalized = line.Replace('：', ':').Replace('，', ':').Replace(',', ':');
                string[] segs = normalized.Split(':');
                string codePart = segs[0].Trim();
                var _code = Util.ReturnFixStockCode(codePart);
                if (string.IsNullOrEmpty(_code))
                {
                    Util.Alert("您输入的股票代码【" + codePart + "】不是正确的代码，请检查！");
                    return;
                }
                var entry = new StockEntry();
                entry.Code = _code;
                entry.Cost = 0f;
                entry.Shares = 0f;
                if (segs.Length > 1 && segs[1].Trim().Length > 0)
                {
                    float cost;
                    if (!float.TryParse(segs[1].Trim(), out cost) || cost <= 0)
                    {
                        Util.Alert("【" + line + "】的成本价格式不正确（示例：600498:25.50:1000），请检查！");
                        return;
                    }
                    entry.Cost = cost;
                }
                if (segs.Length > 2 && segs[2].Trim().Length > 0)
                {
                    float shares;
                    if (!float.TryParse(segs[2].Trim(), out shares) || shares <= 0)
                    {
                        Util.Alert("【" + line + "】的持仓数量格式不正确（示例：600498:25.50:1000），请检查！");
                        return;
                    }
                    entry.Shares = shares;
                }
                entries.Add(entry);
            }
            StockConfig.RefreshInterval = refreshInterval;
            StockConfig.SaveEntries(entries);
            userControl.ResetTimer();
            Util.Alert("保存成功！");
            this.Close();
        }
    }
}
