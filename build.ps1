# Builds dist\AutoTyper.exe with the C# compiler that ships with Windows, then the installer
# AutoTyper-Setup.exe (needs Inno Setup 6).
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force "$root\dist" | Out-Null

& $csc /nologo /codepage:65001 /optimize+ /target:winexe "/out:$root\dist\AutoTyper.exe" `
    "/win32manifest:$root\src\app.manifest" "/win32icon:$root\assets\app.ico" "/resource:$root\assets\app.ico,app.ico" `
    /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "$root\src\*.cs"
if ($LASTEXITCODE -ne 0) { throw 'compile failed' }

$iscc = "$env:LOCALAPPDATA\Programs", "${env:ProgramFiles(x86)}", $env:ProgramFiles |
    ForEach-Object { "$_\Inno Setup 6\ISCC.exe" } | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 not found: https://jrsoftware.org/isdl.php' }

& $iscc /Q "$root\installer\setup.iss"
if ($LASTEXITCODE -ne 0) { throw 'installer build failed' }
Write-Host "built $root\AutoTyper-Setup.exe"
