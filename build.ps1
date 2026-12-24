param([switch]$Test,[switch]$Publish,[string]$Version='1.3.1')
$ErrorActionPreference='Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$csc = Join-Path $fx 'csc.exe'
$refs = @("System.dll","System.Core.dll","System.Drawing.dll","System.Windows.Forms.dll","System.Xaml.dll","WPF/WindowsBase.dll","WPF/PresentationCore.dll","WPF/PresentationFramework.dll") | ForEach-Object { "/reference:$(Join-Path $fx $_)" }
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path build | Out-Null
    $resources = @('/resource:assets/companion.bin,companion.bin','/resource:src/Lake.xaml,Lake.xaml','/win32manifest:src/Lake.manifest')
    foreach ($scene in 'bud','spring','summer','autumn','bare','winter') {
        $resources += "/resource:assets/$scene.png,$scene.png"
    }
    $sources = Get-ChildItem src -Filter *.cs | Where-Object Name -ne Canopy.cs | ForEach-Object FullName
    $flags = @('/nologo','/codepage:65001','/optimize+','/platform:anycpu','/warn:4')
    $resources += '/win32icon:assets/Sunset.ico'
    & $csc @flags @refs @resources /target:winexe /out:build/Lakeside.exe @sources
    if ($LASTEXITCODE) { throw '应用编译失败' }
    if ($Test) {
        & $csc @flags @refs @resources /target:exe /main:Lakeside.Checks /out:build/Checks.exe @sources tests\Checks.cs tests\Preview.cs tests\MonthChecks.cs tests\AudioChecks.cs
        if ($LASTEXITCODE) { throw '测试编译失败' }
        & $csc @flags @refs "/reference:$fx/WPF/UIAutomationProvider.dll" "/reference:$fx/WPF/UIAutomationTypes.dll" /win32manifest:src/Lake.manifest /win32icon:build/Lake.ico /target:exe /out:build/ReleaseCheck.exe tests\ReleaseCheck.cs
        if ($LASTEXITCODE) { throw '正式版窗口验证程序编译失败' }
        & .\build\Checks.exe
        if ($LASTEXITCODE) { throw '验证未通过' }
        & .\build\Checks.exe cat
        if ($LASTEXITCODE) { throw '白猫动作验证未通过' }
    }
    if ($Publish) {
        if (!$Test) { throw '发布需同时指定 -Test' }
        $folder = Join-Path $PSScriptRoot "dist/PurrSeasons-$Version"
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        $dst = Join-Path $folder '猫见四季.exe'
        Copy-Item -LiteralPath build/Lakeside.exe -Destination $dst
        $hash = (Get-FileHash -LiteralPath $dst).Hash
        if ($hash -ne (Get-FileHash build/Lakeside.exe).Hash) { throw '交付副本不一致' }
        "$hash  猫见四季.exe" | Set-Content -LiteralPath "$dst.sha256" -Encoding utf8
        $zip = Join-Path $PSScriptRoot "dist/PurrSeasons-v$Version-Windows.zip"
        if (Test-Path $zip) { Remove-Item $zip }
        Compress-Archive -LiteralPath $dst -DestinationPath $zip
        Get-Item -LiteralPath $dst, $zip
    }
} finally {
    Pop-Location
}
