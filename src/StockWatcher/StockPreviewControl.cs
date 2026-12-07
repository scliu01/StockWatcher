using System;
using System.Drawing;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StockWatcher
{
    public partial class StockPreviewControl : UserControl
    {
        private Timer timer = null;
        private static int currentIndex = -1;
        private static int maxIndex = -1;
        private int errorCount = 0;
        private bool _lightBackground = false;
        private StockColor _currentStockColor = StockColor.Disabled;
        private StockModel _currentModel = null;
        private string _statusText = "正在加载行情";

        /// <summary>
        /// 每次成功刷新行情后触发（model 为 null 表示当前无监视对象）。
        /// </summary>
        public event Action<StockModel> StockUpdated;

        public StockPreviewControl()
        {
            CheckForIllegalCrossThreadCalls = false;

            InitializeComponent();
            LayoutGrid();

            ResetTimer();
        }

        public void ResetTimer()
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Tick -= Timer_Tick;
                timer.Dispose();
                currentIndex = maxIndex = -1;
                timer = null;
            }
            timer = new Timer()
            {
                Interval = StockConfig.RefreshInterval,
                Enabled = true
            };
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        /// <summary>
        /// 立即刷新一次行情（不等待定时器）。
        /// </summary>
        public void RefreshNow()
        {
            Timer_Tick(null, EventArgs.Empty);
        }

        /// <summary>
        /// 贴靠模式：控件自身背景改为透明键色（窗口本体透明，真实任务栏透出）。
        /// </summary>
        public void SetTransparent(bool transparent)
        {
            BackColor = transparent ? frmFloat.TRANSPARENT_KEY : Color.Black;
        }

        /// <summary>
        /// 设置文字衬底色：贴靠模式下同步任务栏当前底色，
        /// 衬底仅紧贴文字，颜色与任务栏一致从而视觉隐形（等效纯透明），
        /// 同时保证文字抗锯齿清晰无毛边。
        /// </summary>
        public void SetTextBackground(Color bg)
        {
            // 等值短路：避免每轮采样都触发重绘（闪烁来源之一）
            if (lblName.BackColor.ToArgb() == bg.ToArgb())
            {
                return;
            }
            lblName.BackColor = bg;
            lblPrice.BackColor = bg;
            lblPct.BackColor = bg;
            lblAmt.BackColor = bg;
            lblStatus.BackColor = bg;
        }

        /// <summary>
        /// 按背景亮度切换文字配色（深底白字/浅底深字）。
        /// </summary>
        public void SetTextTheme(bool light)
        {
            if (_lightBackground == light)
            {
                return;
            }
            _lightBackground = light;
            Color fc = GetForeColor(_currentStockColor);
            lblName.ForeColor = fc;
            lblPrice.ForeColor = fc;
            lblPct.ForeColor = fc;
            lblAmt.ForeColor = fc;
            lblStatus.ForeColor = fc;
        }

        /// <summary>
        /// 查看当前股票详情（双击盘面）：代码、名称、现价、成本价、
        /// 持仓数量、盈亏额、盈亏比、盈亏总额（成本价/持仓数量为设置中选填）。
        /// </summary>
        public void ShowDetail()
        {
            StockModel model = _currentModel;
            if (model == null)
            {
                return;
            }
            string text = "代码：" + model.Code + "\r\n" +
                          "名称：" + model.Name + "\r\n" +
                          "现价：" + model.CurrentPrice.ToString("F2");
            if (model.CostPrice > 0)
            {
                float profitAmount = model.CurrentPrice - model.CostPrice;
                float profitPercent = (model.CurrentPrice - model.CostPrice) / model.CostPrice * 100f;
                text += "\r\n成本价：" + model.CostPrice.ToString("F2") +
                        "\r\n盈亏额：" + profitAmount.ToString("F2") +
                        "\r\n盈亏比：" + profitPercent.ToString("F2") + "%";
            }
            else
            {
                text += "\r\n成本价：未设置（设置中可填 代码:成本价:持仓数量）" +
                        "\r\n盈亏额：--" +
                        "\r\n盈亏比：--";
            }
            if (model.Shares > 0)
            {
                text += "\r\n持仓数量：" + model.Shares.ToString("0.###");
                if (model.CostPrice > 0)
                {
                    float profitTotal = (model.CurrentPrice - model.CostPrice) * model.Shares;
                    text += "\r\n盈亏总额：" + profitTotal.ToString("F2");
                }
                else
                {
                    text += "\r\n盈亏总额：--";
                }
            }
            else
            {
                text += "\r\n持仓数量：未设置" +
                        "\r\n盈亏总额：--";
            }
            Util.Info(text, "查看详情");
        }

        private void GridLabel_DoubleClick(object sender, EventArgs e)
        {
            ShowDetail();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutGrid();
        }

        /// <summary>
        /// 紧凑四宫格布局（无分隔线、留白小）：
        /// ┌────┬────┐
        /// │名称│现价│
        /// │涨跌│涨额│
        /// └────┴────┘
        /// 两列宽度贴合内容，各格内容在格内居中，整体在窗口内居中；
        /// 间距按 DPI 缩放（文字为点值字体，随分辨率自动缩放）。
        /// </summary>
        private void LayoutGrid()
        {
            GridMetrics m = GetGridMetrics();
            int contentW = m.Col1 + m.Gap + m.Col2 + m.PadH;
            int contentH = m.RowH * 2 + m.RowGap + m.PadV;
            int xOff = (ClientSize.Width - contentW) / 2;
            if (xOff < 0) xOff = 0;
            int yOff = (ClientSize.Height - contentH) / 2;
            if (yOff < 0) yOff = 0;
            int x1 = xOff + m.PadH / 2;
            int x2 = x1 + m.Col1 + m.Gap;
            int y1 = yOff + m.PadV / 2;
            int y2 = y1 + m.RowH + m.RowGap;
            PlaceLabel(lblName, new Rectangle(x1, y1, m.Col1, m.RowH));
            PlaceLabel(lblPrice, new Rectangle(x2, y1, m.Col2, m.RowH));
            PlaceLabel(lblPct, new Rectangle(x1, y2, m.Col1, m.RowH));
            PlaceLabel(lblAmt, new Rectangle(x2, y2, m.Col2, m.RowH));
            lblStatus.Location = new Point((ClientSize.Width - lblStatus.Width) / 2,
                                           (ClientSize.Height - lblStatus.Height) / 2);
        }

        private void PlaceLabel(Label l, Rectangle cell)
        {
            l.Location = new Point(cell.X + (cell.Width - l.Width) / 2, cell.Y + (cell.Height - l.Height) / 2);
        }

        /// <summary>
        /// 测量四宫格内容的紧凑尺寸（DPI 自适应）：窗口按此贴合内容。
        /// </summary>
        public Size MeasureCompactSize()
        {
            GridMetrics m = GetGridMetrics();
            int w = m.Col1 + m.Gap + m.Col2 + m.PadH;
            int h = m.RowH * 2 + m.RowGap + m.PadV;
            if (w < 100) w = 100;
            if (h < 30) h = 30;
            return new Size(w, h);
        }

        private struct GridMetrics
        {
            public int Col1;
            public int Col2;
            public int RowH;
            public int Gap;
            public int PadH;
            public int RowGap;
            public int PadV;
        }

        private GridMetrics GetGridMetrics()
        {
            GridMetrics m = new GridMetrics();
            float s = GetDpiScale();
            // 列宽固定预留长数值余地（等宽字体实测）：
            //   左列容纳 名称缩写(≤4字符)/涨跌幅(≤6字符，如 10.05%)
            //   右列容纳 现价(≤7字符，如 9999.99)/涨跌额(≤6字符)
            // 窗口尺寸因此恒定，行情切换不会引起跳动，数据永远落在同一格位。
            m.Col1 = TextRenderer.MeasureText("00.00%", lblName.Font).Width;
            m.Col2 = TextRenderer.MeasureText("0000000", lblPrice.Font).Width;
            m.RowH = Math.Max(TextRenderer.MeasureText("0", lblName.Font).Height, 14);
            m.Gap = (int)(6 * s);
            m.PadH = (int)(4 * s);
            m.RowGap = (int)(2 * s);
            m.PadV = (int)(2 * s);
            return m;
        }

        private float GetDpiScale()
        {
            try
            {
                using (Graphics g = CreateGraphics())
                {
                    return g.DpiX / 96f;
                }
            }
            catch
            {
                return 1f;
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            LoadSetting();
            if (currentIndex == -1)
            {
                UpdateStatus("暂无监视对象");
                if (StockUpdated != null)
                {
                    StockUpdated(null);
                }
            }
            else
            {
                string currentCode = StockConfig.StockList[currentIndex];
                Task.Run(async () =>
                {
                    StockModel stockModel = await GetStockInfo(currentCode);
                    if (stockModel == null)
                    {
                        UpdateStatus("查询" + currentCode + "失败");
                    }
                    else
                    {
                        // 关联设置里选填的成本价与持仓数量（未填为 0）
                        stockModel.CostPrice = StockConfig.GetCost(currentCode);
                        stockModel.Shares = StockConfig.GetShares(currentCode);
                        _currentModel = stockModel;
                        UpdateStatus("", stockModel.IsUp ? StockColor.Red : StockColor.Green);
                        if (StockUpdated != null)
                        {
                            StockUpdated(stockModel);
                        }
                    }
                });
            }
        }

        private void UpdateStatus(string text, StockColor color = StockColor.Disabled)
        {
            _currentStockColor = color;
            Color fc = GetForeColor(color);
            if (color == StockColor.Disabled)
            {
                _currentModel = null;
                _statusText = text;
                lblName.Text = "";
                lblPrice.Text = "";
                lblPct.Text = "";
                lblAmt.Text = "";
                lblStatus.Text = _statusText;
                lblStatus.ForeColor = fc;
                lblStatus.Visible = true;
            }
            else
            {
                lblStatus.Visible = false;
                StockModel m = _currentModel;
                if (m != null)
                {
                    string name = Util.GetPinyinInitials(m.Name);
                    if (string.IsNullOrEmpty(name))
                    {
                        name = m.Name;
                    }
                    if (name.Length > 4)
                    {
                        name = name.Substring(0, 4);
                    }
                    lblName.Text = name;
                    lblPrice.Text = m.CurrentPrice.ToString("F2");
                    // 无 +/- 符号：涨跌仅靠颜色区分（红涨绿跌）
                    lblPct.Text = Math.Abs(m.PricePercent).ToString("F2") + "%";
                    lblAmt.Text = Math.Abs(m.ChangesAmount).ToString("F2");
                    lblName.ForeColor = fc;
                    lblPrice.ForeColor = fc;
                    lblPct.ForeColor = fc;
                    lblAmt.ForeColor = fc;
                }
            }
            LayoutGrid();
        }

        private Color GetForeColor(StockColor color)
        {
            if (_lightBackground)
            {
                switch (color)
                {
                    case StockColor.Green:
                        return Color.FromArgb(0, 140, 0);
                    case StockColor.Red:
                        return Color.FromArgb(200, 0, 0);
                    default:
                        return Color.FromArgb(25, 25, 25);
                }
            }
            switch (color)
            {
                case StockColor.Green:
                    return Color.FromArgb(0, 170, 0);
                case StockColor.Red:
                    return Color.FromArgb(255, 80, 80);
                default:
                    return Color.White;
            }
        }

        private void LoadSetting()
        {
            StockConfig.LoadSetting();
            maxIndex = StockConfig.StockList.Count - 1;
            if (maxIndex < 0)
            {
                currentIndex = -1;
            }
            else if (currentIndex < 0 || currentIndex >= maxIndex)
            {
                currentIndex = 0;
            }
            else
            {
                ++currentIndex;
            }
        }

        private async Task<StockModel> GetStockInfo(string code)
        {
            try
            {
                // 首选腾讯源，失败/数据异常自动切换新浪备用源
                StockModel model = await FetchTencent(code);
                if (model == null)
                {
                    model = await FetchSina(code);
                }
                return model;
            }
            catch (Exception ex)
            {
                errorCount++;
                if (errorCount < 10)
                {
                    Util.Log("查询股票【" + code + "】信息出错！", ex);
                }

                return null;
            }
        }

        /// <summary>
        /// 腾讯行情源：v_s_sh600498="1~烽火通信~600498~32.00~0.71~2.xx~..."
        /// 字段以 ~ 分隔：[1]名称 [2]代码 [3]现价 [4]涨跌额 [5]涨跌比。
        /// </summary>
        private async Task<StockModel> FetchTencent(string code)
        {
            string res = await HttpGet("http://qt.gtimg.cn/q=s_" + code);
            if (string.IsNullOrEmpty(res))
            {
                return null;
            }
            string result = ExtractQuoted(res);
            if (string.IsNullOrEmpty(result))
            {
                return null;
            }
            string[] arr = result.Split('~');
            if (arr.Length < 6 || string.IsNullOrEmpty(arr[3]))
            {
                return null;
            }
            return new StockModel()
            {
                Name = arr[1],
                Code = arr[2],
                CurrentPrice = ParseFloat(arr[3]),
                ChangesAmount = ParseFloat(arr[4]),
                PricePercent = ParseFloat(arr[5])
            };
        }

        /// <summary>
        /// 新浪备用源：var hq_str_sh600498="烽火通信,今开,昨收,现价,最高,最低,..."
        /// 字段以 , 分隔：[0]名称 [2]昨收 [3]现价；涨跌额=现价-昨收，涨跌比=(现价-昨收)/昨收。
        /// </summary>
        private async Task<StockModel> FetchSina(string code)
        {
            string res = await HttpGet("https://hq.sinajs.cn/list=" + code);
            if (string.IsNullOrEmpty(res))
            {
                return null;
            }
            string result = ExtractQuoted(res);
            if (string.IsNullOrEmpty(result))
            {
                return null;
            }
            string[] arr = result.Split(',');
            if (arr.Length < 4 || string.IsNullOrEmpty(arr[0]) || string.IsNullOrEmpty(arr[3]))
            {
                return null;
            }
            float price = ParseFloat(arr[3]);
            float prevClose = ParseFloat(arr[2]);
            float changes = price - prevClose;
            float pct = prevClose != 0 ? changes / prevClose * 100f : 0f;
            return new StockModel()
            {
                Name = arr[0],
                Code = code,
                CurrentPrice = price,
                ChangesAmount = changes,
                PricePercent = pct
            };
        }

        /// <summary>
        /// 提取响应中第一对引号内的内容；无引号或空时返回空串（防御接口超时返回空串导致的解析越界）。
        /// </summary>
        private string ExtractQuoted(string res)
        {
            int s = res.IndexOf('"');
            int e = res.LastIndexOf('"');
            if (s < 0 || e <= s)
            {
                return "";
            }
            return res.Substring(s + 1, e - s - 1);
        }

        private float ParseFloat(string s)
        {
            float v = 0f;
            float.TryParse(s, out v);
            return v;
        }

        private async Task<string> HttpGet(string url)
        {
            try
            {
                using (var client = new HttpClient()
                {
                    Timeout = TimeSpan.FromSeconds(5),
                })
                {
                    client.DefaultRequestHeaders.Add("Referer", "http://finance.sina.com.cn");
                    return await client.GetStringAsync(url);
                }
            }
            catch (Exception ex)
            {
                Util.Log("请求API【" + url + "】出错！", ex);
                return "";
            }
        }
    }

    public class StockModel
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public float CurrentPrice { get; set; }
        public float ChangesAmount { get; set; }
        public float PricePercent { get; set; }
        /// <summary>成本价（设置中选填，0 表示未填写）。</summary>
        public float CostPrice { get; set; }
        /// <summary>持仓数量（设置中选填，0 表示未填写）。</summary>
        public float Shares { get; set; }
        public bool IsUp
        {
            get
            {
                return ChangesAmount > 0;
            }
        }
    }

    enum StockColor
    {
        Green,
        Red,
        Disabled
    }
}
