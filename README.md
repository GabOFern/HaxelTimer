# HaxelTimer

Aplicação desktop para Windows que reúne, num só lugar, as funções de um relógio moderno: **alarme**, **cronômetro**, **pomodoro**, **contagem regressiva**, **rotinas sequenciais** e **modo ADHD de foco**.

Feita em **C# / .NET 10** com **WPF**, domínio testável e UI no estilo flat minimalista (preto, branco e cinza, com ações em azul escuro).

---

## Objetivos

| Problema | O que o HaxelTimer resolve |
|----------|----------------------------|
| Vários apps só para alarme, timer e pomodoro | Um único app nativo Windows com todos os modos |
| Treinos e checklists não cabem em pomodoro fixo | Rotinas com passos, cues sonoros e confirmação para avançar |
| Perder o foco sem perceber (ADHD / estudo) | Monitor de janelas permitidas + alerta por ausência |
| Reconfigurar tudo a cada uso | N presets nomeados por tipo, com Play / Editar / Excluir |

Princípios de código: **SOLID**, **DRY**, **KISS**. Toda feature segue **Spec → Implement → Testes unitários → Regressões**.

---

## Descrição geral

A interface segue o padrão do Relógio do Windows: **barra lateral com ícones** (hamburger para recolher rótulos), conteúdo focado à direita, e **grade de presets** por seção. O **+** abre um editor; ações principais usam ícones (Play / Editar / Excluir / controles de sessão).

Há também:

- Relógio de parede (hora e data) no topo da área de conteúdo
- Minimizar mantém a janela na barra de tarefas, sem notificação; ícone na bandeja para alertas e acesso rápido
- Áudio real nas conclusões, alarmes e cues de rotina
- Atalhos configuráveis (padrão F8 / F9)
- Tema flat com cards translúcidos, cantos arredondados e animações leves nos editores

---

## Features

### Cronômetro

- Iniciar, pausar, retomar e zerar
- Display com dias quando o tempo passa de 24h
- Atalho configurável (padrão **F9**) para pausar / retomar

### Contagem regressiva

- Duração em horas / minutos / segundos
- N presets; Play inicia a contagem
- Som ao chegar em zero
- Pausar, retomar e cancelar

### Pomodoro

- Foco, pausa curta e pausa longa (a cada N focos)
- Avanço automático opcional; se desligado, pede confirmação da próxima fase
- N presets com resumo no card

### Alarme

- Horário absoluto (`HH:mm`) e volume 0–100
- Dispara na próxima ocorrência (se o horário já passou, no dia seguinte)
- Cancelar antes; silenciar depois do disparo

### Rotina

- Lista ordenada de passos (nome, duração, repetições)
- Ao fim de cada passo: estado **Aguardando avanço** até **Prosseguir** ou hotkey
- Sinais sonoros nos últimos 3s e antes do próximo passo
- Atalho configurável (padrão **F8**) — também funciona como hotkey global quando a rotina está ativa

### ADHD (foco)

- Allow-list de **várias janelas / processos** permitidos
- Conta tempo fora do foco; ao ultrapassar o limite: som + notificação na bandeja
- Voltar a uma janela permitida zera a ausência
- Capturar janela em primeiro plano ou escolher na lista de janelas abertas

### Ajustes

- Remapear atalhos de rotina e cronômetro
- Persistidos em JSON local

---

## Como funciona

### Fluxo do usuário

1. Abra a aba da feature (Contagem, Pomodoro, Alarme, Rotina, ADHD…).
2. Veja o **grid** de presets (ou empty state com incentivo ao **+**).
3. **+** → editor em card central → **Salvar** / **Cancelar**.
4. **Play** no card → sessão começa; controles de execução ficam na própria aba.
5. Minimizar → app permanece na **barra de tarefas**, sem notificação; fechar pelo **X** encerra de verdade.

### Arquitetura

```
HaxelTimer.App  →  UI WPF (shell, cards, editores, tray, hotkeys)
       ↓
HaxelTimer.Infrastructure  →  JSON, áudio, foco Win32
       ↓
HaxelTimer.Core  →  domínio puro (IClock, sessões, matching ADHD, rotina…)
```

| Projeto | Papel |
|---------|--------|
| `src/HaxelTimer.Core` | Regras de negócio, portas (`IClock`, `ISoundPlayer`, `IFocusMonitor`…), sem UI |
| `src/HaxelTimer.Infrastructure` | Persistência JSON, `MediaSoundPlayer`, monitores Win32 |
| `src/HaxelTimer.App` | Janela principal, tema, bandeja, registro de hotkeys |
| `tests/HaxelTimer.Core.UnitTests` | Unitários do domínio |
| `tests/HaxelTimer.RegressionTests` | Cenários nomeados `Feature_Scenario_ExpectedOutcome` |
| `tests/HaxelTimer.App.Tests` | Testes da janela WPF: minimizar, restaurar, bandeja e fechamento |

Tempo de parede e durações passam por **`IClock`**, o que permite testes determinísticos (sem `DateTime.Now` direto no Core).

### Persistência

Dados do usuário ficam em `%LocalAppData%\HaxelTimer\`:

| Arquivo | Conteúdo |
|---------|----------|
| `configs.json` | Presets (alarme, contagem, pomodoro, rotina, ADHD) |
| `hotkeys.json` | Atalhos (defaults F8 / F9 se o arquivo não existir ou estiver inválido) |

---

## Requisitos

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (target `net10.0-windows`)
- WPF + Windows Forms (bandeja) — incluídos no SDK Windows

---

## Como rodar

Na raiz do repositório:

```bash
# Restaurar e compilar
dotnet build

# Executar a aplicação
dotnet run --project src/HaxelTimer.App

# Release
dotnet run --project src/HaxelTimer.App -c Release
```

Ou abra `src/HaxelTimer.App/HaxelTimer.App.csproj` no Visual Studio / Rider / VS Code e rode o projeto **HaxelTimer.App**.

### Testes

```bash
dotnet test
```

Isso cobre unitários, regressões e testes da janela WPF, que abrem e fecham janelas durante a execução no Windows. O fluxo de desenvolvimento exige atualizar `docs/SPEC.md` / `docs/SPEC-V2.md` com critérios testáveis antes de implementar features novas.

### Gerar instalador (Inno Setup)

Requer [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`):

```powershell
.\installer\build-installer.ps1
# ou informando versão:
.\installer\build-installer.ps1 -Version 1.0.0
```

O script publica o app (`win-x64`, self-contained) e gera `artifacts/installer/HaxelTimer-Setup-1.0.0.exe`. Ao instalar, é criado o atalho no Menu Iniciar — permitindo abrir o **HaxelTimer** direto pelo **Pesquisar do Windows**.

---

## Documentação

| Arquivo | Conteúdo |
|---------|----------|
| [`docs/SPEC.md`](docs/SPEC.md) | SPEC V1 — visão, critérios e o que já foi entregue |
| [`docs/SPEC-V2.md`](docs/SPEC-V2.md) | SPEC V2 — UX em grid por aba, ADHD multi-janela, hotkeys, visual |

Regra do projeto (também em `.cursor/rules`): feature sem **SPEC + unitários + regressão** não está pronta.

---

## Atalhos padrão

| Tecla | Ação |
|-------|------|
| **F8** | Prosseguir rotina (quando aguardando avanço) |
| **F9** | Pausar / retomar cronômetro |

Remapeie na aba **Ajustes** com nomes de tecla WPF (`F7`, `F12`, etc.).

---

## Licença / uso

Projeto pessoal / em evolução. Use e adapte conforme a necessidade do seu fluxo de estudo, treino ou foco.
