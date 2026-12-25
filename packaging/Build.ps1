param(
    [Parameter(Mandatory)][string]$Dotnet,
    [Parameter(Mandatory)][string]$MakeAppx,
    [string]$Identity,
    [string]$Publisher,
    [string]$PublisherName,
    [string]$Version = '1.5.0.0'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$assets = Join-Path $root 'Entrega'
$build = Join-Path $root ('artifacts\' + [guid]::NewGuid().ToString('N'))
$stage = Join-Path $build 'app'
$project = Join-Path $root 'src\Renombra'
& $Dotnet publish "$project\Renombra.csproj" -p:StoreBuild=true -c Release -r win-x64 --self-contained true -p:DebugType=None -o $stage
if ($LASTEXITCODE) { throw 'Fallo de compilación' }
foreach ($name in 'IA','data') { Copy-Item -LiteralPath "$assets\$name" -Destination $stage -Recurse }
foreach ($name in 'LICENSE','PRIVACIDAD.md') { Copy-Item -LiteralPath "$root\$name" -Destination $stage }
Copy-Item "$PSScriptRoot\TERCEROS.md" $stage
Copy-Item "$PSScriptRoot\MIT-EFCore.txt" $stage
foreach ($line in Get-Content "$stage\IA\LEEME.txt") {
    if ($line -match '^([\w.-]+\.gguf) SHA256 ([a-f0-9]{64})$') {
        if ((Get-FileHash -LiteralPath "$stage\IA\$($Matches[1])").Hash -ne $Matches[2]) { throw 'Modelo de IA alterado' }
    }
}
foreach ($name in 'dotnet-runtime','windowsdesktop') {
    $package = if ($name -eq 'dotnet-runtime') { 'microsoft.netcore.app.runtime.win-x64' } else { 'microsoft.windowsdesktop.app.runtime.win-x64' }
    $runtime = (Get-Content "$stage\RaspOdex.runtimeconfig.json" -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks[0].version
    $dir = Join-Path $env:USERPROFILE ".nuget\packages\$package\$runtime"
    foreach ($notice in 'LICENSE','LICENSE.TXT','THIRD-PARTY-NOTICES.TXT') {
        if (Test-Path "$dir\$notice") { Copy-Item "$dir\$notice" "$stage\$name-$notice" }
    }
}
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory "$stage\Assets" | Out-Null
$image = [Drawing.Image]::FromFile("$project\RaspOdex.png")
try {
    foreach ($logo in @{StoreLogo=50;Tile=150;Icon=44}.GetEnumerator()) {
        $bitmap = [Drawing.Bitmap]::new($image,$logo.Value,$logo.Value)
        try { $bitmap.Save("$stage\Assets\$($logo.Key).png",[Drawing.Imaging.ImageFormat]::Png) }
        finally { $bitmap.Dispose() }
    }
} finally { $image.Dispose() }
[xml]$manifest = Get-Content "$PSScriptRoot\AppxManifest.xml" -Raw
$manifest.Package.Identity.Version = $Version
if ($Identity -or $Publisher -or $PublisherName) {
    if (!$Identity -or !$Publisher -or !$PublisherName) { throw 'Faltan datos de Partner Center' }
    $manifest.Package.Identity.Name = $Identity
    $manifest.Package.Identity.Publisher = $Publisher
    $manifest.Package.Properties.PublisherDisplayName = $PublisherName
}
$manifest.Save("$stage\AppxManifest.xml")
$packagePath = "$build\RaspOdex-$Version-x64.msix"
& $MakeAppx pack /d $stage /p $packagePath /o | Set-Content "$build\makeappx.log"
if ($LASTEXITCODE) { Get-Content "$build\makeappx.log" -Tail 10; throw 'Error MSIX' }
Get-FileHash -LiteralPath $packagePath | Format-List Path,Hash
