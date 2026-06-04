# Build completo: COBOL + C# WPF
$cobMain = "C:\ProgramData\chocolatey\lib\gnucobol\tools\"
$env:COB_CONFIG_DIR   = "${cobMain}config"
$env:COB_COPY_DIR     = "${cobMain}copy"
$env:COB_CFLAGS       = "-I`"${cobMain}include`""
$env:COB_LDFLAGS      = "-L`"${cobMain}lib`""
$env:COB_LIBRARY_PATH = "${cobMain}extras"
$env:PATH             = "${cobMain}bin;" + $env:PATH

$base = "C:\Users\Usuario\Desktop\cobol\ATM-CS"

Write-Host "=== BUILD FUSETI ATM (C# + COBOL) ===" -ForegroundColor Cyan

# 1. Compilar o COBOL back-end
Write-Host ""
Write-Host "[1/3] Compilando back-end COBOL..." -ForegroundColor Yellow
Set-Location "$base\cobol"
cobc -x ATM-PROC.cbl -o ATM-PROC.exe
if ($LASTEXITCODE -ne 0) { Write-Host "FALHOU: COBOL" -ForegroundColor Red; exit 1 }
Write-Host "      OK: ATM-PROC.exe" -ForegroundColor Green

# 2. Criar contas de teste (reusar seed do ATM-ITAU)
Write-Host ""
Write-Host "[2/3] Criando contas de teste..." -ForegroundColor Yellow
$seedExe = "C:\Users\Usuario\Desktop\cobol\ATM-ITAU\programas\ATM-SEED.exe"
if (Test-Path $seedExe) {
    # Roda o seed do ATM-ITAU e copia os dados para ATM-CS/dados
    Push-Location "C:\Users\Usuario\Desktop\cobol\ATM-ITAU\programas"
    & $seedExe | Out-Null
    Pop-Location
    Copy-Item "C:\Users\Usuario\Desktop\cobol\ATM-ITAU\dados\contas.dat" "$base\dados\" -Force
    Write-Host "      OK: contas.dat copiado" -ForegroundColor Green
} else {
    Write-Host "      AVISO: seed nao encontrado, crie contas.dat manualmente" -ForegroundColor Yellow
}

# 3. Compilar o C# WPF
Write-Host ""
Write-Host "[3/3] Compilando front-end C# WPF..." -ForegroundColor Yellow
Set-Location $base
dotnet build ATM-CS.csproj -c Release --nologo -v quiet
if ($LASTEXITCODE -ne 0) { Write-Host "FALHOU: C#" -ForegroundColor Red; exit 1 }
Write-Host "      OK: FusetiATM.exe" -ForegroundColor Green

Write-Host ""
Write-Host "BUILD COMPLETO!" -ForegroundColor Green
Write-Host ""
Write-Host "Executar: dotnet run --project ATM-CS.csproj"
Write-Host "      ou: .\bin\Release\net8.0-windows\FusetiATM.exe"
