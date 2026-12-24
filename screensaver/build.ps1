<#
  Builds the Panorama screensaver: downloads the WebView2 package, checks the signatures,
  compiles Screensaver.cs and writes everything to the output folder.

  Examples:
    powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Data C:\path\my-data.json -Screens all -Install
#>
param(
    [string]$Page,
    [string]$Data,
    [string]$Output,
    [ValidateSet('primary', 'all')]
    [string]$Screens = 'primary',
    [switch]$Install
)

$ErrorActionPreference = 'Stop'
# Without the progress bar, downloads in PowerShell 5.1 are much faster.
$ProgressPreference = 'SilentlyContinue'

$versaoWebView2 = '1.0.2903.40'

# Turns a path relative to the current folder into an absolute one, whether it exists or not.
function Get-CaminhoAbsoluto([string]$caminho) {
    $completo = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($caminho)
    return [IO.Path]::GetFullPath($completo)
}

if (-not $Page) { $Page = Join-Path $PSScriptRoot '..\panorama\index.html' }
if (-not $Output) { $Output = Join-Path $env:LOCALAPPDATA 'PanoramaScreensaver' }
$Page = Get-CaminhoAbsoluto $Page
$Output = Get-CaminhoAbsoluto $Output
if ($Data) { $Data = Get-CaminhoAbsoluto $Data }

if (-not (Test-Path -LiteralPath $Page -PathType Leaf)) {
    throw "Page not found: $Page"
}
if ($Data -and -not (Test-Path -LiteralPath $Data -PathType Leaf)) {
    throw "Data file not found: $Data"
}

# 1. .NET Framework 4 compiler (64-bit)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "Compiler not found at $csc. It needs .NET Framework 4 (64-bit), which comes with Windows 10 and 11."
}

# 2. WebView2 package (kept in screensaver\packages)
$pacotes = Join-Path $PSScriptRoot 'packages'
$nome = "Microsoft.Web.WebView2.$versaoWebView2"
$nupkg = Join-Path $pacotes "$nome.nupkg"
$extraido = Join-Path $pacotes $nome
New-Item -ItemType Directory -Force -Path $pacotes | Out-Null

if (-not (Test-Path -LiteralPath $nupkg)) {
    Write-Host "Downloading WebView2 $versaoWebView2 from NuGet..."
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $parcial = "$nupkg.partial"
    Invoke-WebRequest -UseBasicParsing -Uri "https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2/$versaoWebView2" -OutFile $parcial
    Move-Item -LiteralPath $parcial -Destination $nupkg -Force
}

$relativos = @(
    'lib\net462\Microsoft.Web.WebView2.Core.dll',
    'lib\net462\Microsoft.Web.WebView2.WinForms.dll',
    'runtimes\win-x64\native\WebView2Loader.dll'
)
$faltando = @($relativos | Where-Object { -not (Test-Path -LiteralPath (Join-Path $extraido $_)) })
if ($faltando.Count -gt 0) {
    $zip = Join-Path $pacotes "$nome.zip"
    Copy-Item -LiteralPath $nupkg -Destination $zip -Force
    Expand-Archive -LiteralPath $zip -DestinationPath $extraido -Force
    Remove-Item -LiteralPath $zip -Force
}

# 3. Signature of the three DLLs
$dlls = @()
foreach ($relativo in $relativos) {
    $dll = Join-Path $extraido $relativo
    if (-not (Test-Path -LiteralPath $dll)) {
        throw "The downloaded package does not have the file $relativo"
    }
    $assinatura = Get-AuthenticodeSignature -LiteralPath $dll
    if ($assinatura.Status -ne 'Valid' -or $assinatura.SignerCertificate.Subject -notlike '*Microsoft Corporation*') {
        throw "Invalid signature on $dll (status: $($assinatura.Status)). Delete the folder $pacotes and run again."
    }
    $dlls += $dll
}

# 4. Compile
New-Item -ItemType Directory -Force -Path $Output | Out-Null
$scr = Join-Path $Output 'Panorama.scr'
$argumentos = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    '/codepage:65001',
    "/out:$scr",
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Drawing.dll',
    "/reference:$($dlls[0])",
    "/reference:$($dlls[1])",
    (Join-Path $PSScriptRoot 'Screensaver.cs')
)
& $csc $argumentos
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed (csc exited with code $LASTEXITCODE). If the screensaver is running, close it and try again."
}
foreach ($dll in $dlls) {
    Copy-Item -LiteralPath $dll -Destination $Output -Force
}

# 5. config.txt
$linhas = @(
    '# Settings of the Panorama screensaver (key=value).',
    "page=$Page"
)
if ($Data) { $linhas += "data=$Data" }
$linhas += "screens=$Screens"
$config = Join-Path $Output 'config.txt'
[IO.File]::WriteAllLines($config, [string[]]$linhas, (New-Object Text.UTF8Encoding($false)))

# 6. Install, only on request: the same as "Install" in the right-click menu. Windows opens the
#    screen saver settings with Panorama selected, and the person confirms there.
#    The path goes without quotes, as Windows itself passes it.
if ($Install) {
    Start-Process -FilePath (Join-Path $env:WINDIR 'System32\rundll32.exe') -ArgumentList "desk.cpl,InstallScreenSaver $scr"
}

# 7. Summary
Write-Host ''
Write-Host "Done. The screensaver is at: $scr"
Write-Host "Settings: $config"
if ($Install) {
    Write-Host 'I opened the Windows screen saver settings with Panorama selected:'
    Write-Host 'set the wait time and confirm with OK.'
} else {
    Write-Host 'To turn it on: right-click Panorama.scr and choose "Install",'
    Write-Host 'or run this script again with -Install.'
}
