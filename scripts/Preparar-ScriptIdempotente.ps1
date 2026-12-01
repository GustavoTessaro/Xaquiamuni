param(
    [Parameter(Mandatory = $true)][string]$Entrada,
    [Parameter(Mandatory = $true)][string]$Saida
)

$ErrorActionPreference = 'Stop'
$sql = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $Entrada).Path)
if ($sql -match '(?im)^\s*(BEGIN TRANSACTION|COMMIT)\b') {
    throw 'Gere o script idempotente com --no-transactions para preservar os lotes.'
}

# Mantém os testes do histórico no lote externo. Cada corpo EF só é compilado se precisar rodar.
# Isso permite CREATE TRIGGER no seu próprio lote e evita compilar DDL legado quando a migration já existe.
$guardado = [regex]'(?ms)\A(?<inicio>\s*IF NOT EXISTS \(\r?\n[ \t]+SELECT \* FROM \[__EFMigrationsHistory\]\r?\n[ \t]+WHERE \[MigrationId\] = N''[A-Za-z0-9_]+''\r?\n\)\r?\nBEGIN\r?\n)(?<corpo>.*?)(?<fim>\r?\nEND;\s*)\z'
$lotes = [regex]::Split($sql, '(?im)^GO[ \t]*\r?$')
$quantidade = 0
for ($i = 0; $i -lt $lotes.Length; $i++) {
    $lote = $lotes[$i]
    if ($lote -notmatch '\S' -or $lote -match '\A\s*IF OBJECT_ID\(N''\[__EFMigrationsHistory\]''\) IS NULL') {
        continue
    }
    $match = $guardado.Match($lote)
    if (-not $match.Success) {
        throw 'Lote fora do formato EF esperado. Revise o artefato antes de prosseguir.'
    }
    $corpo = $match.Groups['corpo'].Value.Replace("'", "''")
    $lotes[$i] = $match.Groups['inicio'].Value + "    EXEC sys.sp_executesql N'$corpo';" + $match.Groups['fim'].Value
    $quantidade++
}

if ($quantidade -eq 0) { throw 'Nenhum lote de migration reconhecido.' }
[IO.File]::WriteAllText([IO.Path]::GetFullPath($Saida), ($lotes -join 'GO'), [Text.UTF8Encoding]::new($false))
