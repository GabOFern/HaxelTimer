# HaxelTimer

Aplicação desktop Windows (WPF / .NET 10) no estilo Fluent: relógio com alarme, cronômetro, pomodoro, contagem regressiva, rotinas sequenciais e modo ADHD de foco. N presets salvos por tipo.

## Estrutura

- `src/HaxelTimer.App` — UI WPF
- `src/HaxelTimer.Core` — domínio testável (`IClock`, timers, rotina, ADHD, presets)
- `src/HaxelTimer.Infrastructure` — adapters (JSON/áudio/foco — em evolução)
- `tests/HaxelTimer.Core.UnitTests` / `tests/HaxelTimer.RegressionTests`
- `docs/SPEC.md` — V1 entregue (M1–M7)
- `docs/SPEC-V2.md` — backlog (listas “+”, ADHD multi-janela, relógio, etc.)

## Fluxo Spec → Implement → Test

Obrigatório em toda feature (também em `.cursor/rules` e skill pessoal `spec-implement-test`).

## Comandos

```bash
dotnet build
dotnet test
dotnet run --project src/HaxelTimer.App
```
