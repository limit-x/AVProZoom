# AVProZoom 安装 / 卸载脚本（Windows PowerShell 5.1 兼容）
# 来源：limit-x | https://github.com/limit-x/AVProZoom​‌‌​‌‌​​​‌‌​‌​​‌​‌‌​‌‌​‌​‌‌​‌​​‌​‌‌‌​‌​​​​‌​‌‌​‌​‌‌‌‌​​​
# 不会修改或删除任何游戏原始文件；只额外添加 BepInEx 加载器与插件文件。
param(
    [Parameter(Position = 0)]
    [string]$GameDir = '',
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'common.ps1')

$Root = Split-Path -Parent $PSScriptRoot
$ModVersion = '1.0.0'
$BepInExZipName = 'BepInEx_win_x64_5.4.23.6.zip'
$BepInExZipSha256 = '6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755'
$DllSource = Join-Path $Root 'dist\AVProZoom.dll'

try {
    $dir = Resolve-GameDirInteractive $GameDir $Root
    if (-not (Test-GameRoot $dir)) {
        throw "目录不是受支持的 Mono + AVProVideo 游戏目录：$dir"
    }
    $item = Get-Item -LiteralPath $dir
    $dir = $item.FullName

    $running = @(Get-GameProcesses $dir)
    if ($running.Count -gt 0) {
        throw ("游戏正在运行，请先完全退出游戏再操作：" + ($running -join ', '))
    }

    $bepCore = Join-Path $dir 'BepInEx\core\BepInEx.dll'
    $pluginsRoot = Join-Path $dir 'BepInEx\plugins'
    $plugDir = Join-Path $pluginsRoot 'AVProZoom'
    $manifestPath = Join-Path $plugDir 'install_manifest.txt'

    if ($Uninstall) {
        Write-Host "== 卸载 AVProZoom =="
        Write-Host ("游戏目录：" + $dir)

        $installedByMod = $false
        if (Test-Path -LiteralPath $manifestPath -PathType Leaf) {
            foreach ($line in @(Get-Content -LiteralPath $manifestPath -Encoding UTF8)) {
                if ($line -match '^bepinex_installed_by_mod=(.+)$') {
                    $installedByMod = ($Matches[1].Trim() -ieq 'True')
                }
            }
        }

        if (Test-Path -LiteralPath $plugDir) {
            Remove-Item -LiteralPath $plugDir -Recurse -Force
            Write-Host ("已移除插件目录：" + $plugDir)
        } else {
            Write-Host '未找到 AVProZoom 插件目录（可能已卸载）。'
        }

        $cfg = Join-Path $dir 'BepInEx\config\com.limit-x.avprozoom.cfg'
        if (Test-Path -LiteralPath $cfg -PathType Leaf) {
            Remove-Item -LiteralPath $cfg -Force
            Write-Host '已移除插件配置文件。'
        }

        if ($installedByMod) {
            $remaining = @()
            if (Test-Path -LiteralPath $pluginsRoot) {
                $remaining = @(Get-ChildItem -LiteralPath $pluginsRoot -Force -ErrorAction SilentlyContinue)
            }
            $patchersRoot = Join-Path $dir 'BepInEx\patchers'
            $remainingPatchers = @()
            if (Test-Path -LiteralPath $patchersRoot) {
                $remainingPatchers = @(Get-ChildItem -LiteralPath $patchersRoot -Force -ErrorAction SilentlyContinue)
            }
            if ($remaining.Count -eq 0 -and $remainingPatchers.Count -eq 0) {
                foreach ($f in @('winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'changelog.txt')) {
                    $p = Join-Path $dir $f
                    if (Test-Path -LiteralPath $p -PathType Leaf) { Remove-Item -LiteralPath $p -Force }
                }
                $bepDir = Join-Path $dir 'BepInEx'
                if (Test-Path -LiteralPath $bepDir) { Remove-Item -LiteralPath $bepDir -Recurse -Force }
                Write-Host '已移除随本 Mod 安装的 BepInEx 加载器（未改动任何游戏原文件）。'
            } else {
                Write-Host '检测到 BepInEx 中还有其他插件/补丁，已保留 BepInEx 加载器，仅移除 AVProZoom。'
            }
        } else {
            Write-Host 'BepInEx 不是本 Mod 安装的（或不确定来源），已保留加载器。'
        }
        Write-Host '卸载完成。'
        exit 0
    }

    # ---------- 安装 ----------
    Write-Host "== 安装 AVProZoom v$ModVersion =="
    Write-Host ("游戏目录：" + $dir)

    if (-not (Test-DllWatermark $DllSource)) {
        throw "dist\AVProZoom.dll 缺失或未通过水印校验（可能不是官方构建）。"
    }

    $loaderPresent = Test-Path -LiteralPath $bepCore -PathType Leaf
    $strayLoader = (Test-Path -LiteralPath (Join-Path $dir 'winhttp.dll')) -or (Test-Path -LiteralPath (Join-Path $dir 'doorstop_config.ini'))
    if (-not $loaderPresent -and $strayLoader) {
        throw '游戏目录里已有非 BepInEx 的 winhttp.dll / doorstop_config.ini，为避免破坏原内容已中止。'
    }

    $installedByMod = $false
    if (Test-Path -LiteralPath $manifestPath -PathType Leaf) {
        foreach ($line in @(Get-Content -LiteralPath $manifestPath -Encoding UTF8)) {
            if ($line -match '^bepinex_installed_by_mod=(.+)$') {
                $installedByMod = ($Matches[1].Trim() -ieq 'True')
            }
        }
    }
    if (-not $loaderPresent) {
        $zip = Join-Path $Root ('third_party\' + $BepInExZipName)
        if (-not (Test-Path -LiteralPath $zip -PathType Leaf)) {
            throw ("缺少 BepInEx 压缩包：" + $zip)
        }
        $sha = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($sha -ne $BepInExZipSha256) {
            throw ("BepInEx 压缩包 SHA256 校验失败：" + $sha)
        }
        Expand-Archive -LiteralPath $zip -DestinationPath $dir -Force
        if (-not (Test-Path -LiteralPath $bepCore -PathType Leaf)) {
            throw 'BepInEx 解压后未找到 BepInEx\core\BepInEx.dll'
        }
        $installedByMod = $true
        Write-Host '已安装 BepInEx 5.4.23.6 加载器（新增文件，不覆盖原游戏文件）。'
    } else {
        Write-Host '检测到已安装 BepInEx：保留现有加载器，只安装 AVProZoom 插件。'
    }

    # 本游戏启动切场景时会清掉未隐藏的 BepInEx 管理器对象，必须开启 HideManagerGameObject。
    try {
        $cfgChanged = Set-BepInExHideManager $dir
        if ($cfgChanged) {
            Write-Host '已设置 BepInEx.cfg：HideManagerGameObject = true（本游戏必需，否则插件加载后会被销毁）。'
        } else {
            Write-Host 'BepInEx.cfg：HideManagerGameObject 已是 true。'
        }
    } catch {
        throw ('无法写入 BepInEx.cfg（HideManagerGameObject = true）：' + $_.Exception.Message)
    }

    New-Item -ItemType Directory -Path $plugDir -Force | Out-Null
    Copy-Item -LiteralPath $DllSource -Destination (Join-Path $plugDir 'AVProZoom.dll') -Force
    $manifest = "mod=AVProZoom`nversion=$ModVersion`nbepinex_installed_by_mod=$installedByMod`ninstalled_utc=$([DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ'))`ngame_dir=$dir`n"
    [System.IO.File]::WriteAllText($manifestPath, $manifest, (New-Object System.Text.UTF8Encoding($false)))

    Write-Host ''
    Write-Host '安装完成。'
    Write-Host ("插件：" + (Join-Path $plugDir 'AVProZoom.dll'))
    Write-Host ("配置文件（首次启动游戏后生成）：" + (Join-Path $dir 'BepInEx\config\com.limit-x.avprozoom.cfg'))
    Write-Host ("详细日志：" + (Join-Path $dir 'BepInEx\LogOutput.log'))
    Write-Host ("Mod 日志：" + (Join-Path $env:LOCALAPPDATA 'AVProZoom\zoom.log'))
    Write-Host ''
    Write-Host '使用方法：启动游戏并播放视频，鼠标滚轮放大/缩小（以鼠标位置为锚点），放大后按住左键拖动可平移画面，鼠标右键恢复 1x。'
    Write-Host '卸载方法：运行 uninstall.bat（或 install.bat -Uninstall）。'
    exit 0
} catch {
    Write-Host ''
    Write-Host ("错误：" + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
