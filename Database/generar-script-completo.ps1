# Genera Database\FORJA_completo.sql concatenando, en orden, todos los scripts de Database\Scripts.
# Uso (desde cualquier carpeta):  powershell -ExecutionPolicy Bypass -File "Database\generar-script-completo.ps1"
# No edites FORJA_completo.sql a mano: edita los scripts numerados y vuelve a generarlo.

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$scriptsDir = Join-Path $root 'Scripts'
$output = Join-Path $root 'FORJA_completo.sql'

$scripts = Get-ChildItem -Path $scriptsDir -Filter '*.sql' | Where-Object { $_.Name -match '^\d{3}_.+\.sql$' } | Sort-Object Name
if ($scripts.Count -eq 0) { throw "No hay scripts en $scriptsDir" }

$names = ($scripts | ForEach-Object { '     · ' + $_.Name }) -join "`r`n"
$header = @"
/* =============================================================================
   FORJA · Script COMPLETO
   -----------------------------------------------------------------------------
   Aplica todos los scripts de base de datos en orden. Todos son idempotentes:
   los pasos ya aplicados se saltan, así que es seguro ejecutarlo sobre una base
   de datos vacía o sobre una que ya tenga parte (o todo) aplicado.

   Incluye:
$names

   Para ver qué hay aplicado:  SELECT * FROM dbo.SchemaVersions ORDER BY Version;

   ARCHIVO GENERADO por generar-script-completo.ps1. No editar a mano.
   ============================================================================= */

"@

$builder = New-Object System.Text.StringBuilder
[void]$builder.Append($header)
foreach ($script in $scripts) {
    $content = [System.IO.File]::ReadAllText($script.FullName, [System.Text.Encoding]::UTF8)
    [void]$builder.Append("`r`n-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> $($script.Name) >>>>>>>>>>>>>>>>>>>>>>>>>>>>`r`n")
    [void]$builder.Append($content.TrimEnd())
    [void]$builder.Append("`r`n")
}
[void]$builder.Append("`r`nPRINT N'== Script completo terminado. Versiones aplicadas: ==';`r`nGO`r`nIF OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NOT NULL SELECT Version, Description, AppliedAt, AppliedBy FROM dbo.SchemaVersions ORDER BY Version;`r`nGO`r`n")

$text = $builder.ToString() -replace "(?<!`r)`n", "`r`n"
[System.IO.File]::WriteAllText($output, $text, (New-Object System.Text.UTF8Encoding($true)))
Write-Output "Generado $output con $($scripts.Count) script(s)."
