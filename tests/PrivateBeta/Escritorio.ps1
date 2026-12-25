# PowerShell 7.4+. Solo muestras sintéticas, sin renombrar ni eliminar.
param([Parameter(Mandatory)][string]$Raiz,
 [ValidateSet('Crear','Original','Aplicado','Interrumpido')][string]$Estado='Crear')
$ErrorActionPreference='Stop'
if ($Raiz -notmatch '^[A-Za-z]:\\[\w-]+$') { throw 'Usa una carpeta nueva en la raíz de la unidad de laboratorio' }
if ($Estado -eq 'Crear') { New-Item -ItemType Directory -Path $Raiz | Out-Null }
function ComprobarRuta($ruta) {
 if ((Get-Item -LiteralPath $ruta -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Enlace no admitido' }
}
ComprobarRuta $Raiz
function Huella([string]$texto) {
 [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($texto)))
}
foreach ($grupo in 'historial','corte','testigo') {
 $n=@{historial=8;corte=2000;testigo=1}[$grupo]
 $dir=Join-Path $Raiz $grupo
 if ($Estado -eq 'Crear') { New-Item -ItemType Directory -Path $dir | Out-Null }
 ComprobarRuta $dir
 $mapa=@{}
 foreach ($i in 1..$n) {
  $nombre='{0}-{1:D4}.txt' -f $grupo,$i
  $texto="QA RaspOdex $nombre"
  if ($Estado -eq 'Crear') { New-Item -ItemType File -Path (Join-Path $dir $nombre) -Value $texto | Out-Null }
  if ($grupo -eq 'historial' -and $Estado -in 'Aplicado','Interrumpido') { $nombre="QA_$nombre" }
  $mapa[(Huella $texto)]=$nombre
 }
 $lista=@(Get-ChildItem -LiteralPath $dir -Force)
 if ($lista.Count -ne $n) { throw "Recuento inesperado en $grupo" }
 $inventario=foreach ($f in $lista) {
  ComprobarRuta $f.FullName
  if ($f.PSIsContainer) { throw 'Carpeta inesperada' }
  $hash=(Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
  if (!$mapa.ContainsKey($hash)) { throw "Contenido inesperado o duplicado en $grupo" }
  if (($Estado -ne 'Interrumpido' -or $grupo -ne 'corte') -and $f.Name -cne $mapa[$hash]) { throw "Nombre inesperado $($f.Name)" }
  $mapa.Remove($hash)
  "$hash $($f.Name)"
 }
 "$grupo $n SHA256 del inventario $(Huella (($inventario | Sort-Object) -join "`n"))"
}
