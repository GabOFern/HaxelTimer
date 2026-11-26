# HaxelTimer — SPEC

Aplicação desktop Windows em C# no estilo de um programa padrão do Windows atual (Fluent). Relógio com funções de tempo e rotinas configuráveis. Cada função permite **N configurações salvas** e execução imediata.

**Princípios:** SOLID, DRY, KISS. Reutilizar/estender antes de criar. Toda feature segue Spec → Implement → Unitários → Regressões existentes → Novas regressões.

---

## 0. Visão e problema

| Problema | Solução |
|----------|---------|
| Usuário precisa de alarmes, cronômetros, pomodoros e countdowns em um só lugar nativo Windows | Modos de tempo no Core, UI Fluent fina |
| Treinos/rotinas personalizadas não cabem em pomodoro fixo | Rotina: lista sequencial de passos com cues sonoros e confirmação para avançar |
| Perda de foco (ADHD) sem feedback | Monitor de janela de foco + limite de ausência + som/notificação |

---

## 1. Funções padrão

Funções de tempo do HaxelTimer. Cada uma é um *modo* independente, acionável a partir de uma configuração nomeada. O domínio não conhece UI; a UI apenas inicia, pausa, retoma, cancela e observa estado. Tempo de parede e duração usam `IClock` para testes determinísticos.

### 1.1 Alarme

**Problema**  
Avisar em horário absoluto, com som e volume configurável, sem depender de foco na tela.

**Solução**  
Agenda disparo em `TimeOnly` (próxima ocorrência). Ao atingir o horário: estado `Fired`, som no volume (0–100). Cancelável antes; silenciável depois.

**Critérios de aceite**

- **Given** alarme 10:00 volume 70, `IClock` em 09:59:59 **When** avança para 10:00:00 **Then** `Fired`, som uma vez, volume 70.
- **Given** alarme ativo **When** cancela antes **Then** `Cancelled`, nenhum som às 10:00.
- **Given** disparado com som **When** silencia **Then** áudio para; estado `Fired`/`Acknowledged`.
- **Given** volume 0 **When** dispara **Then** `Fired` e player com volume 0 (ou skip documentado).
- **Given** horário já passado no dia **When** agenda **Then** dispara no dia seguinte no mesmo `TimeOnly`.

**Contratos:** `IClock`, `IAlarmScheduler`, `AlarmConfig`, `AlarmSession`, `ISoundPlayer`, evento `AlarmFired`.

### 1.2 Cronômetro

**Problema**  
Medir tempo decorrido desde o início (s/min/h/dias).

**Solução**  
Acumula via `IClock`; pausar/retomar/zerar; display `d.hh:mm:ss` (dias se > 0).

**Critérios de aceite**

- **Given** idle 00:00:00 **When** inicia + 90s **Then** 00:01:30, `Running`.
- **Given** `Running` 00:01:00 **When** pausa + 30s **Then** permanece 00:01:00, `Paused`.
- **Given** `Paused` 00:01:00 **When** retoma + 15s **Then** 00:01:15, `Running`.
- **Given** elapsed > 0 **When** zera **Then** 00:00:00, `Idle`.
- **Given** rodando **When** +26h **Then** inclui 1 dia e 2h.
- **Assert** elapsed só via `IClock` (nunca `DateTime.Now` direto).

**Contratos:** `StopwatchSession`, `ElapsedTime`, `IClock`; reutilizar acumulador se compartilhado.

### 1.3 Pomodoro

**Problema**  
Ciclos produtivos/pausa com durações configuráveis.

**Solução**  
`Focus → Break → …` (opcional long break a cada N). Cada fase é countdown; `AutoAdvance` opcional; som de transição opcional. Reutiliza `ICountdownEngine`.

**Critérios de aceite**

- **Given** Focus=25, Break=5, AutoAdvance=true **When** inicia **Then** fase `Focus`, 25:00, `Running`.
- **Given** Focus com 1s e AutoAdvance **When** +1s **Then** fase `Break`, 05:00 (+ som se habilitado).
- **Given** LongBreakEvery=2 **When** 2 focos completos **Then** próxima pausa é `LongBreak`.
- **Given** `Running` **When** pausa/retoma **Then** restante congela/continua sem resetar fase.
- **Given** AutoAdvance=false e Focus zera **Then** `WaitingNextPhase` até confirmar.
- **Given** minutos ≤ 0 **When** valida **Then** rejeita.

**Contratos:** `PomodoroConfig`, `IPomodoroSession`, `PomodoroPhase`, `IPhasePlanner`, `ICountdownEngine`.

### 1.4 Contagem regressiva

**Problema**  
Duração definida; alertar com som em zero.

**Solução**  
Decrementa até `00:00` → `Completed` + som. Pausar/retomar/cancelar.

**Critérios de aceite**

- **Given** 10s **When** +10s **Then** `Completed`, som uma vez.
- **Given** `Running` 30s **When** pausa +20s **Then** permanece 30s.
- **Given** `Paused` **When** retoma até zero **Then** `Completed`.
- **Given** `Running` **When** cancela **Then** `Cancelled`, sem som.
- **Given** duração 0 **When** Start **Then** validação falha.
- **Assert** após `Completed`, novo Start exige nova sessão/reset explícito.

**Contratos:** `CountdownConfig`, `CountdownSession` / `ICountdownEngine`, `CountdownCompleted`, `IClock`.

### 1.5 Configurações salvas (N por tipo)

**Problema**  
Não reconfigurar campos toda vez — N presets nomeados por tipo e “Executar”.

**Solução**  
Repositório tipado: `Id`, `Name`, `FeatureType`, payload. Run instancia sessão sem mutar preset. Nomes únicos por tipo (case-insensitive).

**Critérios de aceite**

- CRUD por tipo; listagem isolada por `FeatureType`.
- `Run(presetId)` cria sessão nova; editar sessão não altera preset.
- Nome duplicado no mesmo tipo falha.
- Persistência: N presets sobrevivem a reload.
- Validação do payload antes de salvar e antes de Run.

**Contratos:** `FeatureType`, `SavedConfig<T>`, `IConfigRepository`, `IFeatureRunner`, `ITimerSession`.

---

## 2. Funções extras

### 2.1 ADHD (manter foco)

**Problema**  
Sair da janela principal sem perceber e perder foco.

**Solução**  
Define janela de foco. Enquanto ativo e fora dela, conta ausência. Se passar do limite: som + notificação para voltar. Ao recuperar foco, **reinicia** contagem de ausência. `IFocusMonitor` injetável.

**Critérios de aceite**

- [ ] Desativado: sem contagem/alerta.
- [ ] Ativo + foco na janela: ausência = 0.
- [ ] Perde foco: contagem inicia e avança com tempo injetado.
- [ ] Recupera foco antes do limite: reinicia; sem som/notificação.
- [ ] Ultrapassa limite: um ciclo de alerta (sem spam por tick); rearme após novo ciclo de ausência.
- [ ] Testável com `IFocusMonitor` fake.
- [ ] Limite ≤ 0 rejeitado; janela inválida impede Start.

**Contratos:** `IFocusMonitor`, `IAdhdFocusSession`, `IUserNotifier`, `ISoundPlayer`, `IClock`.

### 2.2 Rotina (sequência)

**Problema**  
Vários passos sequenciais (treino, mira, etc.) sem reconfigurar timer a cada passo.

**Solução**  
Lista ordenada de countdowns. Ao fim do passo: estado `AwaitingAdvance` até “Prosseguir” ou hotkey. Antes do próximo: sinal de começar. Nos últimos 3s: BIPs de quase fim. N rotinas salvas.

**Critérios de aceite**

- [ ] N passos na ordem; avança só após `Advance()`.
- [ ] Duração ≤ 0 rejeitada; rotina vazia não inicia.
- [ ] Fim do passo → `AwaitingAdvance`; próximo não inicia sozinho.
- [ ] `Advance()` só válido em `AwaitingAdvance`.
- [ ] Após `Advance()`, sinal de começar uma vez, depois inicia próximo.
- [ ] Últimos 3s: cues NearEnd uma vez cada (ver 2.3).
- [ ] CRUD de N rotinas; hotkey e clique → mesmo `Advance()`.
- [ ] Último passo concluído → `Completed`.

**Contratos:** `RoutineStep`, `RoutineDefinition`, `IRoutineRunner`, `IRoutineRepository`, `IHotkeyService`.

### 2.3 Sinais sonoros da Rotina

| Momento | Comportamento |
|---------|----------------|
| Últimos 3s | BIP/s nos segundos 3, 2, 1; o do 1 é **mais grave** |
| Antes do próximo passo | 3 BIPs; o 3º é **mais agudo e mais longo** |

**Critérios:** ordem/pitch/duração assertáveis via `ISoundPlayer` fake; passo &lt; 3s emite só segundos existentes; ADHD e Rotina compartilham `ISoundPlayer`.

**Contratos:** `SoundCue`, `ISoundPlayer`, `RoutineSoundCues`.

---

## 3. Arquitetura

### Stack

- **.NET 8+** / C#
- **WPF + visual Fluent** (WinUI 3 preferível quando workload disponível; neste ambiente: WPF)
- xUnit para unitários e regressão

### Projetos

| Projeto | Responsabilidade |
|---------|------------------|
| `HaxelTimer.Core` | Domínio puro, portas, sem UI/I/O |
| `HaxelTimer.Infrastructure` | JSON, áudio, foco Win32 |
| `HaxelTimer.App` | Shell WPF Fluent, DI, ViewModels |
| `HaxelTimer.Core.UnitTests` | Unitários do Core |
| `HaxelTimer.RegressionTests` | Regressões `Feature_Scenario_ExpectedOutcome` |

### Dependências

```
App → Core
App → Infrastructure → Core
UnitTests → Core
RegressionTests → Core (+ Infrastructure só se o cenário exigir)
```

### Persistência

JSON em `%LocalAppData%\HaxelTimer\configs.json` com campo `version` no schema.

**Critérios testáveis (M2 JSON)**

- **Given** presets salvos via `IConfigRepository` **When** nova instância no mesmo path **Then** listagem/get idênticos (round-trip).
- **Given** arquivo ausente ou JSON corrompido **When** abrir repositório **Then** inicia vazio, sem exceção.
- **Given** nome duplicado no mesmo `FeatureType` (case-insensitive) **When** `AddAsync` **Then** falha com `InvalidOperationException` (mesma regra in-memory).
- Path injetável (ctor); default = `%LocalAppData%\HaxelTimer\configs.json`.

### UI

Fluent / tema do sistema; UI fina sem regras de negócio.

---

## 4. Estratégia de testes

- **Unitários:** estados, tempo via `IClock`, validações, cues via fakes.
- **Regressão:** comportamentos aceitos nomeados por feature; determinísticos.
- **Convenção:** feature nova = critérios SPEC + unitários + ≥1 regressão.

---

## 5. Fluxo de implementação obrigatório

1. Analisar problema / solução  
2. Atualizar esta SPEC (testável)  
3. Implementar  
4. Unitários  
5. Rodar regressões existentes  
6. Novas regressões  

---

## 6. MVP / ordem de entrega

| Marco | Entrega |
|-------|---------|
| **M1** | Core: `IClock`, Stopwatch, Countdown, Alarm, Pomodoro + unitários + regressões |
| **M2** | Presets (`IConfigRepository`) + JSON |
| **M3** | Shell WPF Fluent mínimo (executar presets) |
| **M4** | Áudio real + portas |
| **M5** | Rotina + cues sonoros |
| **M6** | ADHD + focus monitor |
| **M7** | Polimento (hotkeys, tema, atalhos) |

Cada marco: SPEC atualizada + unitários + regressões verdes antes do próximo.

---

## 7. Shell WPF — abas de timers (M3)

**Problema**  
Domínio M1 pronto, mas Contagem/Pomodoro/Alarme na UI ainda eram placeholders; só Cronômetro executava sessão.

**Solução**  
Cada aba cria/usa a sessão Core correspondente com `SystemClock` + `DispatcherTimer` (Tick ~100 ms). Labels em português; code-behind KISS (sem MVVM). Som via `BeepSoundPlayer` (M4) em Contagem/Pomodoro/Alarme.

### 7.1 Contagem

- Inputs: horas, minutos, segundos (inteiros ≥ 0; duração total > 0).
- Display: restante `hh:mm:ss` via `ElapsedTime.ToDisplayString`.
- Botões: Iniciar, Pausar, Retomar, Cancelar → `CountdownSession`.
- **Given** duração 0:01:05 **When** Iniciar **Then** restante ≈ 00:01:05, `Running`.
- **Given** `Running` **When** Pausar / Retomar / Cancelar **Then** estados `Paused` / `Running` / `Cancelled`.
- **Given** sessão `Completed`/`Cancelled` **When** Iniciar de novo **Then** nova sessão com duração dos inputs.

### 7.2 Pomodoro

- Inputs: Focus (min), Break (min), checkbox AutoAdvance; LongBreakMinutes=15, LongBreakEvery=4 (defaults Core).
- Display: fase atual (Foco/Pausa/Pausa longa) + restante.
- Botões: Iniciar, Pausar, Retomar, Cancelar; **Confirmar próxima fase** visível só em `WaitingNextPhase`.
- **Given** Focus=25, Break=5, AutoAdvance **When** Iniciar **Then** fase Foco, restante 25:00.
- **Given** AutoAdvance=false e fase zera **Then** botão Confirmar visível; clique chama `ConfirmNextPhase`.

### 7.3 Alarme

- Inputs: horário `HH:mm`, volume 0–100.
- Botões: Agendar, Cancelar, Silenciar → `AlarmSession.Schedule` / `Cancel` / `Silence`.
- Display: estado + `ScheduledAt` (local).
- Timer UI chama `Tick()`/`Check()` a cada tick.
- **Given** horário futuro **When** Agendar **Then** `Running` e `ScheduledAt` preenchido.
- **Given** `Fired` **When** Silenciar **Then** `Acknowledged`.

### 7.4 Cronômetro

Mantém comportamento existente (Iniciar/Pausar/Retomar/Zerar + display).

---

## 8. Status de implementação (vivo)

| Item | Status |
|------|--------|
| M1 Domínio timers (Alarm/Stopwatch/Countdown/Pomodoro) | **Feito** + unitários + regressões |
| M2 Presets (`IConfigRepository` + JSON) | **Feito** (in-memory + `JsonConfigRepository`) + unitários + regressões |
| M3 Shell WPF Fluent | **Feito** (Cronômetro + Contagem + Pomodoro + Alarme) |
| M4 Áudio real | **Feito** (`BeepSoundPlayer` + cues na UI Contagem/Pomodoro/Alarme) |
| M5 Rotina + cues | **Domínio feito** + testes |
| M6 ADHD | **Domínio feito** + testes |
| M7 Hotkeys / polimento | Pendente |

**Política Rotina (último passo):** ao zerar o último passo, estado = `AwaitingAdvance`; `Advance()` confirma e vai para `Completed` (mesmo fluxo de “Prosseguir”).
