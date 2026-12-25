# Compila src/ + tests/ em um executavel de console e roda os testes.
# Usa apenas pastas temporarias; nao le nem altera os dados do aplicativo instalado.
$ErrorActionPreference = "Stop"

$rootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outDir = Join-Path $rootDir "dist\tests"
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$testExe = Join-Path $outDir "ContasAPagar.Tests.exe"

$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$sources = @(Get-ChildItem -Path (Join-Path $rootDir "src"), (Join-Path $rootDir "tests") -Filter *.cs | ForEach-Object { $_.FullName })

& $csc /nologo /target:exe /main:ContasAPagar.Tests.TestRunner /codepage:65001 /utf8output /out:$testExe `
    /r:System.dll `
    /r:System.Core.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    /r:System.Runtime.Serialization.dll `
    /r:System.Xml.dll `
    /r:System.IO.Compression.dll `
    /r:System.IO.Compression.FileSystem.dll `
    /r:Microsoft.CSharp.dll `
    $sources
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar os testes (codigo $LASTEXITCODE)" }

& $testExe
if ($LASTEXITCODE -ne 0) { throw "Ha testes falhando" }
