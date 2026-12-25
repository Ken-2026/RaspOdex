param(
 [Parameter(Mandatory)][string]$Compiler,
 [Parameter(Mandatory)][string]$Assets
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$build=Join-Path $root ('artifacts\setup-'+[guid]::NewGuid().ToString('N'))
$stage=Join-Path $build 'app'
$project=Join-Path $root 'src\Renombra'
foreach($file in 'IA\LEEME.txt','IA\motor\llama-server.exe','IA\Qwen3.5-0.8B-Q4_K_M.gguf','IA\mmproj-F16.gguf','data\GeoNames\geonames.sqlite'){
 if(!(Test-Path -LiteralPath (Join-Path $Assets $file))){throw "Falta $file"}
}
& dotnet publish "$project\Renombra.csproj" -p:StoreBuild=true -c Release -r win-x64 --self-contained true -p:DebugType=None -o $stage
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
Copy-Item "$root\docs\BETA-1.5.md" $stage
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:"$project\RaspOdex.ico" /out:"$stage\RaspOdexMenu.exe" "$PSScriptRoot\Menu.cs"
if ($LASTEXITCODE) {throw 'Error al compilar el menú'}
& $Compiler /Qp "/DBuildRoot=$build" "$PSScriptRoot\RaspOdex.iss"
if ($LASTEXITCODE) {throw 'Error al generar el instalador'}
$exe=Get-ChildItem "$build\output\*.exe"
(Get-FileHash $exe.FullName).Hash+'  '+$exe.Name | Set-Content ($exe.FullName+'.sha256') -Encoding ascii
$exe.FullName
