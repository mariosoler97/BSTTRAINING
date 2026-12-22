# Nombres de ejercicios y de material activos, uno por línea. Solo lectura (un SELECT).
# -Production: lee la conexión de connectionStrings.Release.config (secreto) y nunca la muestra.
param([switch]$Production)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
$root = Split-Path (Split-Path $PSScriptRoot)
if ($Production) {
    [xml]$xml = Get-Content -LiteralPath (Join-Path $root 'connectionStrings.Release.config') -Raw -Encoding UTF8
    $text = ($xml.connectionStrings.add | Where-Object { $_.name -eq 'ForjaDb' }).connectionString
} else {
    [xml]$xml = Get-Content -LiteralPath (Join-Path $root 'Web.config') -Raw -Encoding UTF8
    $text = ($xml.configuration.connectionStrings.add | Where-Object { $_.name -eq 'ForjaDb' }).connectionString
}
try {
    $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder $text
    # Desde fuera del hosting, el servidor es el público.
    if ($Production) { $builder['Data Source'] = 'db79281.public.databaseasp.net' }
    $builder['Connect Timeout'] = 15
    $connection = New-Object System.Data.SqlClient.SqlConnection $builder.ConnectionString
    $connection.Open()
    $command = $connection.CreateCommand()
    $command.CommandText = 'SELECT Name FROM dbo.Exercises WHERE IsActive = 1 UNION SELECT Name FROM dbo.Equipment WHERE IsActive = 1'
    $reader = $command.ExecuteReader()
    while ($reader.Read()) { $reader.GetString(0) }
    $connection.Close()
} catch {
    [Console]::Error.WriteLine('No se pudo leer la lista: ' + $_.Exception.GetBaseException().GetType().Name)
    exit 1
}
