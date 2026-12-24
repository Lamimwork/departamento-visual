<#
  Monta o protetor de tela Panorama: baixa o pacote do WebView2, confere as assinaturas,
  compila o Protetor.cs e grava tudo na pasta de saída.

  Exemplos:
    powershell -NoProfile -ExecutionPolicy Bypass -File montar.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File montar.ps1 -Dados C:\caminho\dados.json -Telas todas -Instalar
#>
param(
    [string]$Pagina,
    [string]$Dados,
    [string]$Saida,
    [ValidateSet('principal', 'todas')]
    [string]$Telas = 'principal',
    [switch]$Instalar
)

$ErrorActionPreference = 'Stop'
# Sem a barra de progresso o download no PowerShell 5.1 fica muito mais rápido.
$ProgressPreference = 'SilentlyContinue'

$versaoWebView2 = '1.0.2903.40'

# Transforma um caminho relativo (à pasta atual) em absoluto, exista ele ou não.
function Get-CaminhoAbsoluto([string]$caminho) {
    $completo = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($caminho)
    return [IO.Path]::GetFullPath($completo)
}

if (-not $Pagina) { $Pagina = Join-Path $PSScriptRoot '..\panorama\index.html' }
if (-not $Saida) { $Saida = Join-Path $env:LOCALAPPDATA 'PanoramaProtetor' }
$Pagina = Get-CaminhoAbsoluto $Pagina
$Saida = Get-CaminhoAbsoluto $Saida
if ($Dados) { $Dados = Get-CaminhoAbsoluto $Dados }

if (-not (Test-Path -LiteralPath $Pagina -PathType Leaf)) {
    throw "Não achei a página: $Pagina"
}
if ($Dados -and -not (Test-Path -LiteralPath $Dados -PathType Leaf)) {
    throw "Não achei o arquivo de dados: $Dados"
}

# 1. Compilador do .NET Framework 4 (64 bits)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "Não achei o compilador em $csc. É preciso o .NET Framework 4 (64 bits), que já vem no Windows 10 e 11."
}

# 2. Pacote do WebView2 (guardado em protetor\pacotes)
$pacotes = Join-Path $PSScriptRoot 'pacotes'
$nome = "Microsoft.Web.WebView2.$versaoWebView2"
$nupkg = Join-Path $pacotes "$nome.nupkg"
$extraido = Join-Path $pacotes $nome
New-Item -ItemType Directory -Force -Path $pacotes | Out-Null

if (-not (Test-Path -LiteralPath $nupkg)) {
    Write-Host "Baixando o WebView2 $versaoWebView2 do NuGet..."
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $parcial = "$nupkg.parcial"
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

# 3. Assinatura das três DLLs
$dlls = @()
foreach ($relativo in $relativos) {
    $dll = Join-Path $extraido $relativo
    if (-not (Test-Path -LiteralPath $dll)) {
        throw "O pacote baixado não tem o arquivo $relativo"
    }
    $assinatura = Get-AuthenticodeSignature -LiteralPath $dll
    if ($assinatura.Status -ne 'Valid' -or $assinatura.SignerCertificate.Subject -notlike '*Microsoft Corporation*') {
        throw "Assinatura inválida em $dll (status: $($assinatura.Status)). Apague a pasta $pacotes e rode de novo."
    }
    $dlls += $dll
}

# 4. Compilação
New-Item -ItemType Directory -Force -Path $Saida | Out-Null
$scr = Join-Path $Saida 'Panorama.scr'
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
    (Join-Path $PSScriptRoot 'Protetor.cs')
)
& $csc $argumentos
if ($LASTEXITCODE -ne 0) {
    throw "A compilação falhou (csc saiu com código $LASTEXITCODE). Se o protetor estiver rodando, feche-o e tente de novo."
}
foreach ($dll in $dlls) {
    Copy-Item -LiteralPath $dll -Destination $Saida -Force
}

# 5. config.txt
$linhas = @(
    '# Configuração do protetor de tela Panorama (chave=valor).',
    "pagina=$Pagina"
)
if ($Dados) { $linhas += "dados=$Dados" }
$linhas += "telas=$Telas"
$config = Join-Path $Saida 'config.txt'
[IO.File]::WriteAllLines($config, [string[]]$linhas, (New-Object Text.UTF8Encoding($false)))

# 6. Instalação, só a pedido: o mesmo que o "Instalar" do botão direito. O Windows abre as
#    configurações de proteção de tela com o Panorama escolhido, e a pessoa confirma lá.
#    O caminho vai sem aspas, como o próprio Windows o passa.
if ($Instalar) {
    Start-Process -FilePath (Join-Path $env:WINDIR 'System32\rundll32.exe') -ArgumentList "desk.cpl,InstallScreenSaver $scr"
}

# 7. Resumo
Write-Host ''
Write-Host "Pronto. O protetor está em: $scr"
Write-Host "Configuração: $config"
if ($Instalar) {
    Write-Host 'Abri as configurações de proteção de tela do Windows com o Panorama escolhido:'
    Write-Host 'ajuste o tempo de espera e confirme em OK.'
} else {
    Write-Host 'Para ativar: clique com o botão direito no Panorama.scr e escolha "Instalar",'
    Write-Host 'ou rode este script de novo com -Instalar.'
}
