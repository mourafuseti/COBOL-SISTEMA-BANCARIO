# COBOL Sistema Bancario — Fuseti ATM

Simulador de caixa eletrônico bancário com **back-end em COBOL** (GnuCOBOL) e **interface gráfica em C# WPF** (.NET).

---

## Visão Geral

O projeto é dividido em duas camadas que se comunicam via arquivos de texto:

| Camada | Tecnologia | Arquivo principal |
|--------|-----------|------------------|
| Back-end | GnuCOBOL | `cobol/ATM-PROC.cbl` |
| Front-end | C# WPF (.NET) | `MainWindow.xaml.cs` |
| Ponte | C# | `CobolBridge.cs` |

O front-end envia uma requisição gravando em `dados/request.dat`, executa o binário COBOL e lê a resposta de `dados/response.dat`.

---

## Operações suportadas

| Código | Operação |
|--------|----------|
| 1 | Autenticação (cartão + senha) |
| 2 | Consulta de saldo |
| 3 | Saque (com limite noturno entre 22h–06h: máx R$ 500) |
| 4 | Extrato (últimas 5 transações) |
| 5 | Depósito |
| 6 | Transferência entre contas |
| 7 | Troca de senha |

---

## Estrutura do projeto

```
ATM-CS/
├── cobol/
│   └── ATM-PROC.cbl        # Back-end COBOL (toda a lógica bancária)
├── dados/
│   ├── contas.dat           # Base de contas (gerada pelo seed)
│   ├── request.dat          # Requisição C# → COBOL
│   ├── response.dat         # Resposta COBOL → C#
│   └── transacoes.dat       # Histórico de transações
├── App.xaml / App.xaml.cs   # Entrypoint WPF
├── MainWindow.xaml          # Layout da tela do ATM
├── MainWindow.xaml.cs       # Lógica de UI e fluxo de telas
├── CobolBridge.cs           # Ponte entre C# e COBOL
├── ATM-CS.csproj            # Projeto .NET
└── build.ps1                # Script de build completo
```

---

## Pré-requisitos

- [.NET 8+ SDK](https://dotnet.microsoft.com/download)
- [GnuCOBOL via Chocolatey](https://community.chocolatey.org/packages/gnucobol)

```powershell
choco install gnucobol
```

---

## Como compilar e executar

Execute o script de build que compila o COBOL e o C# em sequência:

```powershell
cd ATM-CS
.\build.ps1
```

Ou manualmente:

```powershell
# 1. Compilar o back-end COBOL
cd cobol
cobc -x ATM-PROC.cbl -o ATM-PROC.exe

# 2. Compilar e executar o front-end C#
cd ..
dotnet run --project ATM-CS.csproj
```

---

## Conta de teste

| Campo | Valor |
|-------|-------|
| Número do cartão | `4111111111111111` |
| Senha | `1234` |

---

## Protocolo de comunicação (request/response)

**request.dat** — linha única com campos fixos:

```
[OPER 1][CARTAO 16][SENHA 4][VALOR 9]
```

**response.dat** — campos separados por `|`:

```
RETORNO|SALDO|NOME|EXT1|EXT2|EXT3|EXT4|EXT5
```

### Códigos de retorno

| Código | Significado |
|--------|-------------|
| 00 | Sucesso |
| 01 | Conta não encontrada |
| 02 | Senha incorreta |
| 03 | Cartão bloqueado |
| 04 | Saldo insuficiente |
| 05 | Acima do limite diário |
| 09 | Erro interno |
| 10 | Valor inválido |
| 11 | Conta destino não encontrada |

---

## Funcionalidades da interface

- Teclado numérico integrado com animações
- Tela de processamento com spinner animado
- Dispensa visual de cédulas (R$ 20, R$ 50, R$ 100) ao sacar
- Impressão de recibo com scroll animado no extrato
- Bloqueio de cartão após 3 tentativas de senha erradas
- Relógio em tempo real
- Sessão com timeout automático

---

## Tecnologias

- **GnuCOBOL** — lógica de negócio bancária
- **C# / WPF / .NET** — interface gráfica nativa Windows
- **PowerShell** — script de build

---

> Projeto educacional — Fuseti Banco
