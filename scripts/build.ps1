# AVProZoom 构建脚本（Windows；需要 .NET SDK 与游戏 Managed 程序集）
# 来源：limit-x | https://github.com/limit-x/AVProZoom
param(
    [Parameter(Position = 0)]
    [string]$GameDir = ''
)

$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'common.ps1')

$Root = Split-Path -Parent $PSScriptRoot
$BepInExZipName = 'BepInEx_win_x64_5.4.23.6.zip'
$BepInExZipSha256 = '6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755'

try {
    $dir = Resolve-GameDirInteractive $GameDir $Root
    if (-not (Test-GameRoot $dir)) {
        throw "目录不是受支持的 Mono + AVProVideo 游戏目录：$dir"
    }
    $dataDir = Get-GameDataDir $dir
    $managedDir = Join-Path $dataDir 'Managed'
    Write-Host ("游戏目录：" + $dir)
    Write-Host ("Managed 目录：" + $managedDir)

    $buildRoot = Join-Path $Root '.build'
    $bepRoot = Join-Path $buildRoot 'bepinex'
    $bepCore = Join-Path $bepRoot 'BepInEx\core'
    if (-not (Test-Path -LiteralPath (Join-Path $bepCore 'BepInEx.dll') -PathType Leaf)) {
        $zip = Join-Path $Root ('third_party\' + $BepInExZipName)
        if (-not (Test-Path -LiteralPath $zip -PathType Leaf)) { throw ("缺少 BepInEx 压缩包：" + $zip) }
        $sha = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($sha -ne $BepInExZipSha256) { throw ("BepInEx 压缩包 SHA256 校验失败：" + $sha) }
        New-Item -ItemType Directory -Path $bepRoot -Force | Out-Null
        Expand-Archive -LiteralPath $zip -DestinationPath $bepRoot -Force
    }

    $dist = Join-Path $Root 'dist'
    New-Item -ItemType Directory -Path $dist -Force | Out-Null
    $proj = Join-Path $Root 'src\AVProZoom.csproj'

    Write-Host '正在编译（dotnet build）...'
    & dotnet build $proj -c Release -o $dist "-p:BepInExDir=$bepCore" "-p:UnityManagedDir=$managedDir" --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw ("dotnet build 失败，退出码 " + $LASTEXITCODE) }

    foreach ($extra in @('AVProZoom.deps.json', 'AVProZoom.pdb', 'AVProZoom.xml')) {
        $p = Join-Path $dist $extra
        if (Test-Path -LiteralPath $p -PathType Leaf) { Remove-Item -LiteralPath $p -Force }
    }

    $dll = Join-Path $dist 'AVProZoom.dll'
    if (-not (Test-DllWatermark $dll)) { throw '构建产物缺失或未包含水印字符串。' }
    $hash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash.ToLowerInvariant()
    $size = (Get-Item -LiteralPath $dll).Length
    Write-Host ''
    Write-Host ("构建成功：" + $dll)
    Write-Host ("大小：" + $size + " 字节 | SHA256：" + $hash)
    exit 0
} catch {
    Write-Host ''
    Write-Host ("错误：" + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
