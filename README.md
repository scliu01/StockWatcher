## StockWatcher

一个简单实用的股票看盘工具。原作者 @mrhuo。

**v1.2（2026）：Windows 11 适配版** —— Windows 11 任务栏不再支持 DeskBand 插件（提权也无法解决，属官方移除），v1.2 重构为「**贴靠任务栏** + 桌面悬浮窗 + 系统托盘」形态：

- 行情窗**紧凑固定锚定在任务栏托盘抽屉箭头左侧 8px**（随托盘区/分辨率变化自动跟随，DPI 自适应）
- 贴靠模式下**窗口本体纯透明**：任务栏真实渐变/亚克力层直接透出，文字衬底同步任务栏底色（视觉隐形），配色随深浅主题自动切换
- **固定四宫格排版**：名称拼音首字母大写 │ 现价 │ 涨跌幅 │ 涨跌额，位置定死不跳动，涨跌无符号红涨绿跌
- **右键菜单置顶显示**、无边框、托盘悬停实时股价、开机自启（免管理员）
- 绿色软件：无需安装、无需管理员权限、无需 COM 注册

### 预览

| 贴靠任务栏（Win11 实测） | 置顶右键菜单 | 背景同步 |
|:---:|:---:|:---:|
| <img src="screeshots/win11_compact2.png" width="230"> | <img src="screeshots/win11_menu.png" width="230"> | <img src="screeshots/win11_fixedgrid.png" width="230"> |

### 兼容性

| 版本 | 形态 | Windows 10 | Windows 11 |
|:---|:---|:---:|:---:|
| v1.2（`app\v1.2`，git 分支 main） | 任务栏贴靠(纯透明/四宫格) + 悬浮窗 + 托盘 | ✅ | ✅ |
| v1.1（`app\v1.1`，git 分支 v1.1） | 任务栏 DeskBand | ✅ | ❌ 任务栏已移除 DeskBand 支持 |

### 运行环境

- Windows 10 / Windows 11（64 位），.NET Framework 4.8（系统自带）
- 绿色软件：无需安装、无需管理员权限

### 使用

1、解压 `app\v1.2`，双击 `StockWatcher.exe`（同目录需保留 `NPinyin.dll` 与 `StockWatcher.exe.config`）。默认「贴靠任务栏」模式。

- 命令行：`StockWatcher.exe dock` 贴靠任务栏；`float` 桌面悬浮；`setting` 直接打开设置窗口。

2、**贴靠任务栏模式**：窗口固定在托盘抽屉箭头左侧 8px，宽度贴合内容（按数值预留、不跳动），窗口本体纯透明（任务栏渐变层透出），随分辨率/DPI 自动适配。

3、**桌面悬浮模式**：黑色半透明样式，任意拖动（位置自动记忆）。

4、两种模式下均可：双击看详情（代码/名称/现价/成本价/持仓数量/盈亏额/盈亏比/盈亏总额）；右键菜单（设置 / 立即刷新 / 隐藏 / 退出，置顶显示不被遮挡）。

5、**托盘图标**：悬停显示实时股价涨跌；双击显示/隐藏窗口；右键菜单（显示/隐藏 / 设置 / 开机自启 / 退出）。

6、设置：监控列表每行一个股票（`600498`、`600498:25.50` 或 `600498:25.50:1000`，成本价与持仓数量选填，用于详情里的盈亏额/盈亏比/盈亏总额计算），可调整刷新间隔。贴靠/悬浮模式由配置 DISPLAY_MODE 或命令行 dock/float 切换。

### 显示排版（固定四宫格）

```
┌──────┬────────┐
│ FHTX │  32.16 │
│ 9.05%│   2.67 │
└──────┴────────┘
```

左上=名称拼音首字母（大写，如 烽火通信→FHTX、贵州茅台→GZMT），右上=现价，左下=涨跌幅，右下=涨跌额；无 +/- 符号，红涨绿跌靠颜色区分；列宽按数值预留，行情轮换不跳动。

### 配置文件

- 配置：`C:\temp_stock_watcher\stock_watcher_config.ini`（自动创建；含 STOCK_LIST、REFRESH_INTERVAL、DISPLAY_MODE 等）
- 日志：`C:\temp_stock_watcher\log\`
- 详细说明见 `app\v1.2\使用说明.txt`。

### 卸载

托盘右键「退出」→ 取消「开机自启」（如勾选过）→ 删除程序目录，必要时删除 `C:\temp_stock_watcher`。

### 构建

- 方案文件：`src\StockWatcher.sln`（VS2019+ 直接生成，AnyCPU）。
- 无 VS 环境：运行 `src\StockWatcher\build-csc.ps1`（.NET Framework 4.8 自带 csc.exe，源码保持 C# 5 兼容语法）。

### 版本分支

- `main`：v1.2（本版，Win10/Win11 适配）
- `v1.1`：原版任务栏 DeskBand（Win10）

### 致谢

- 原作者 @mrhuo：https://github.com/mrhuo/StockWatcher
- v1.1 使用 CSDeskBand 框架（dsafa/CSDeskBand），完整源码见 git 分支 `v1.1`。
