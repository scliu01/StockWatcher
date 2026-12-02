# StockWatcher v1.2 无 VS 构建脚本
# 使用 .NET Framework 4.8 自带 csc.exe 编译（源码已保持 C# 5 兼容语法）
$ErrorActionPreference = "Stop"
$proj = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
if (-not (Test-Path (Join-Path $fw "csc.exe"))) { throw "未找到 $fw\csc.exe（需要 .NET Framework 4.8）" }

$outDir = Join-Path $proj "bin\Release"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$src = @("Program.cs","frmFloat.cs","frmSetting.cs","frmSetting.Designer.cs","INIHelper.cs",
         "StockConfig.cs","StockPreviewControl.cs","StockPreviewControl.Designer.cs","Util.cs",
         "Properties\AssemblyInfo.cs")
$refs = @("System.dll","System.Core.dll","System.Data.dll","System.Drawing.dll","System.Windows.Forms.dll",
          "System.Net.Http.dll","System.Xml.dll","System.Xml.Linq.dll","System.Data.DataSetExtensions.dll",
          "Microsoft.VisualBasic.dll")

$args = @("/nologo","/target:winexe","/platform:anycpu","/optimize+",
          "/win32icon:Resources\stock.ico","/win32manifest:app.manifest",
          "/out:bin\Release\StockWatcher.exe")
$args += $refs | ForEach-Object { "/r:" + (Join-Path $fw $_) }
$args += "/r:libs\NPinyin.dll"
$args += $src

Push-Location $proj
& (Join-Path $fw "csc.exe") @args
if ($LASTEXITCODE -ne 0) { Pop-Location; exit $LASTEXITCODE }
Copy-Item (Join-Path $proj "libs\NPinyin.dll") (Join-Path $outDir "NPinyin.dll") -Force
Copy-Item (Join-Path $proj "app.config") (Join-Path $outDir "StockWatcher.exe.config") -Force
Pop-Location
Write-Host "构建完成：$outDir"
