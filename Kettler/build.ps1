param([switch]$Rebuild,[switch]$Test,[switch]$Package,[string]$Mods=$env:FTG_MODS)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$deps = '..\artifacts\bin\Release'
if ($Rebuild -or !(Test-Path "$deps\EU2Edit.dll") -or (Get-Item ..\EU2\Map\Lightmap.cs).LastWriteTime -gt (Get-Item "$deps\EU2Data.dll").LastWriteTime) {
    & ..\build.ps1 -Configuration Release
    Set-Location -LiteralPath $PSScriptRoot
}
New-Item -ItemType Directory -Force bin | Out-Null
$libraries = 'EU2Data.dll','EU2Edit.dll','ICSharpCode.SharpZipLib.dll'
foreach ($lib in $libraries) { Copy-Item "$deps\$lib" bin -Force }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:bin\Kettler.exe /r:bin\EU2Data.dll,bin\EU2Edit.dll,System.Windows.Forms.dll,System.Drawing.dll *.cs
if ($LASTEXITCODE) { throw 'Kettler build failed' }
if ($Test) {
    & $compiler /nologo /define:TEST /target:exe /platform:x64 /optimize+ /codepage:65001 /out:bin\Checks.exe /r:bin\EU2Data.dll,bin\EU2Edit.dll,System.Windows.Forms.dll,System.Drawing.dll *.cs
    if ($LASTEXITCODE) { throw 'Test build failed' }
    if (!$Mods) { throw 'Set FTG_MODS or pass -Mods with the FTG Mods directory for the integration tests.' }
    $output = Join-Path $PSScriptRoot ('..\artifacts\kettler-tests\' + [guid]::NewGuid().ToString('N'))
    foreach ($case in @('scenario','export','classic','map')) {
        $mod = if ($case -eq 'classic') { 'Gloriana_1337' } else { 'Gloriana_WatK4' }
        $path = if ($case -eq 'map') { 'map' } else { Join-Path $output $case }
        & .\bin\Checks.exe --check (Join-Path $mods $mod) $path $case
        if ($LASTEXITCODE) { throw "Kettler check failed ($case)" }
    }
    Write-Host "Results in $output"
}
if ($Package) {
    $release = '..\artifacts\Kettler-1.2-preview-windows-x64'
    New-Item -ItemType Directory -Force $release | Out-Null
    $files = @('Kettler.exe') + $libraries
    foreach ($file in $files) { Copy-Item "bin\$file" -Destination $release -Force }
    Copy-Item 'README.md' -Destination "$release\README.pl.md" -Force
    Copy-Item 'README.en.md','START-HERE.txt' -Destination $release -Force
    [IO.File]::WriteAllText((Join-Path (Resolve-Path $release).Path 'Kettler.lang'), 'en')
    $files += 'README.pl.md','README.en.md','START-HERE.txt','Kettler.lang'
    $paths = $files | ForEach-Object {Join-Path $release $_}
    Compress-Archive -LiteralPath ($paths + (Join-Path $PSScriptRoot 'screenshots')) -DestinationPath "$release.zip" -Force
    Write-Host "Portable ZIP: $release.zip"
}
