param (
    [string]$OutputName = "AIStart_Snapshot_$(Get-Date -Format 'yyyyMMdd_HHmmss').zip"
)

$projectPath = $PSScriptRoot
$zipPath = Join-Path $projectPath $OutputName
$tempFolder = Join-Path $env:TEMP "AIStart_Snapshot_$(Get-Date -Format 'yyyyMMdd_HHmmss')"

Write-Host "Criando pasta temporaria em $tempFolder..."
New-Item -ItemType Directory -Path $tempFolder | Out-Null

Write-Host "Copiando arquivos do projeto (ignorando Library, Logs, obj, etc)..."
# robocopy copia tudo exceto as pastas /XD e arquivos /XF especificados. 
# Esperamos exit code menor que 8 (robocopy retorna 1-7 para sucesso com copias, 0 para nada copiado).
$robocopyArgs = @(
    $projectPath, $tempFolder, "/E", 
    "/XD", "Library", "Logs", "obj", "Temp", ".vs", "Builds",
    "/XF", "*.zip", 
    "/NJH", "/NJS", "/NDL", "/NFL"
)
& robocopy $robocopyArgs | Out-Null

Write-Host "Compactando snapshot em $OutputName..."
Compress-Archive -Path "$tempFolder\*" -DestinationPath $zipPath -Force

Write-Host "Limpando arquivos temporarios..."
Remove-Item -Path $tempFolder -Recurse -Force

Write-Host ""
Write-Host "============================================="
Write-Host "Snapshot concluido com sucesso!"
Write-Host "Arquivo salvo em: $zipPath"
Write-Host "============================================="
Write-Host "Pressione qualquer tecla para fechar..."
$Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown") | Out-Null
