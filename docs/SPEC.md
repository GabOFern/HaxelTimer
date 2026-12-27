# HaxelTimer — SPEC (V1 — entregue)

Aplicação desktop Windows em C# no estilo de um programa padrão do Windows atual (Fluent). Relógio com funções de tempo e rotinas configuráveis. Cada função permite **N configurações salvas** e execução imediata.

**Princípios:** SOLID, DRY, KISS. Reutilizar/estender antes de criar. Toda feature segue Spec → Implement → Unitários → Regressões existentes → Novas regressões.

**Backlog / próximo ciclo:** ver [`SPEC-V2.md`](SPEC-V2.md) (listas “+” por aba, ADHD com N janelas, relógio, repetições na rotina, etc.).

**V2-M5 Rotina repetições:** campo `repeat` opcional por passo no OptionsJson; expansão via `RoutineExpansion.Expand` antes do `RoutineRunner.Load` — critérios em [`SPEC-V2.md`](SPEC-V2.md) §4.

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

**Resumo do card (V2):** `PresetSummaryFormatter.Format(SavedConfig)` — ver [`SPEC-V2.md`](SPEC-V2.md) §1.4.1 (OptionsJson → string; regressões `PresetSummary_*`).

---

## 2. Funções extras

### 2.1 ADHD (manter foco)

**Problema**  
Sair da janela principal sem perceber e perder foco.

**Solução**  
Define **aplicação (processo)** de foco a partir de uma janela escolhida. Enquanto ativo e fora de qualquer janela desse processo, conta ausência. Se passar do limite: som + notificação para voltar. Ao recuperar foco (qualquer janela do mesmo processo), **reinicia** contagem de ausência. `IFocusMonitor` injetável. Matching via `FocusWindowMatching.IsOnFocusTarget` (igualdade exata **ou** mesmo nome de processo, `OrdinalIgnoreCase`).

**Critérios de aceite**

- [x] Desativado: sem contagem/alerta.
- [x] Ativo + FG no processo alvo: ausência = 0 (mesmo com título diferente).
- [x] Perde foco (outro processo): contagem inicia e avança com tempo injetado.
- [x] Recupera foco antes do limite: reinicia; sem som/notificação.
- [x] Ultrapassa limite: um ciclo de alerta (sem spam por tick); rearme após novo ciclo de ausência.
- [x] Testável com `IFocusMonitor` fake.
- [x] Limite ≤ 0 rejeitado; janela inválida impede Start.
- [x] `FocusWindowMatching`: target `process` ou `process:title` casa com FG do mesmo processo; processo diferente → false; null → false.

**Contratos:** `IFocusMonitor`, `IAdhdFocusSession`, `IUserNotifier`, `ISoundPlayer`, `IClock`, `FocusWindowMatching`, `WindowIdFormatter`, `OpenWindowInfo`, `IOpenWindowEnumerator`.

#### 2.1.1 Monitor Win32 + enumerador + notificador sem UI

**Problema**  
No Windows real, `AdhdFocusSession` precisa ler a janela em foreground; a App precisa listar janelas abertas para o usuário escolher (sem capturar o próprio HaxelTimer ao clicar); notificar sem acoplar Core a WPF/`MessageBox`.

**Solução**

- `WindowIdFormatter.Format(processName, title)` (Core): `{processName}:{title}` quando título não vazio; senão `{processName}`.
- `Win32FocusMonitor` (Infrastructure): P/Invoke `GetForegroundWindow` + processo/título; id via `WindowIdFormatter`. Poll ao vivo. `[SupportedOSPlatform("windows")]`.
- `IOpenWindowEnumerator` / `Win32OpenWindowEnumerator`: `EnumWindows`; inclui top-level visíveis com título não vazio, sem owner (`GW_OWNER==0`), sem `WS_EX_TOOLWINDOW`; ordena por `ProcessName` então `Title`; `OpenWindowInfo` com `WindowId`, `ProcessName`, `Title`, `Display` (ex. `"chrome — YouTube"`).
- Matching de foco: por **nome de processo** (não título exato). Ver §9.2.
- `ActionUserNotifier` (Core/Focus): encaminha para `Action<string, TimeSpan>`.

**Critérios de aceite**

- **Given** `ActionUserNotifier` com callback **When** `NotifyReturnToFocus("x", 5s)` **Then** callback recebe `("x", 5s)` uma vez.
- **Given** Windows **When** `Win32FocusMonitor.GetFocusedWindowId()` **Then** não lança (retorno `string?`; pode ser null se sem FG).
- **Given** Windows **When** `IOpenWindowEnumerator.ListOpenWindows()` **Then** não lança; cada item tem `WindowId` no formato documentado, título não vazio, e lista ordenada por processo/título.
- **Given** target `"notepad:Doc"` e FG `"notepad:Other"` **When** `AdhdFocusSession.Tick` **Then** ausência permanece 0 (regressão `Adhd_ProcessMatch_SameProcessDifferentTitle_NoAlert`).
- **Given** ADHD com `FakeFocusMonitor` **When** ausência > limite **Then** alerta (regressão `Adhd_WithFakeMonitor_StillAlerts`).
- **Assert** id documentado: `{processName}` ou `{processName}:{title}` via `WindowIdFormatter`.

**Contratos:** `Win32FocusMonitor`, `Win32OpenWindowEnumerator`, `IOpenWindowEnumerator`, `ActionUserNotifier`; registro de `IFocusMonitor` + `IOpenWindowEnumerator` em `AddHaxelTimerInfrastructure` (Windows).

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
Cada aba cria/usa a sessão Core correspondente com `SystemClock` + `DispatcherTimer` (Tick ~100 ms). Labels em português; code-behind KISS (sem MVVM). Som via `MediaSoundPlayer` (V2-M6 volume-aware) em Contagem/Pomodoro/Alarme.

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
| M4 Áudio real | **Feito** (`MediaSoundPlayer` volume-aware; `BeepSoundPlayer` fallback; cues Contagem/Pomodoro/Alarme/Rotina) |
| M5 Rotina + cues | **Feito** (domínio + testes + UI aba Rotina §9.1) |
| M6 ADHD | **Feito** (domínio + Win32FocusMonitor + ActionUserNotifier + UI aba ADHD §9.2) |
| M5/M6 Presets UI | **Feito** (aba Presets §9.3 — Countdown/Pomodoro/Alarm/Routine/Adhd via OptionsJson §10.3) |
| M7 Hotkeys / polimento | **Feito** (tray §10.1; balloon ADHD §10.2; presets ADHD §10.3; F8/F9 §10.4) |
| Presets ADHD (`FeatureType.Adhd`) | **Feito** (Salvar/Run/Delete + OptionsJson `{ awaySeconds, windowId }` + regressão round-trip §10.3) |
| Hotkey F9 (Cronômetro) | **Feito** (PreviewKeyDown: Running↔Paused; hint na aba Cronômetro §10.4) |

**Política Rotina (último passo):** ao zerar o último passo, estado = `AwaitingAdvance`; `Advance()` confirma e vai para `Completed` (mesmo fluxo de “Prosseguir”).

---

## 9. Shell UI — Rotina, ADHD e Presets

**Problema**  
Domínio de Rotina (M5) e ADHD (M6) está pronto e testado, mas o shell ainda não expõe execução/edição na UI; presets salvos também não têm superfície mínima para listar/salvar/rodar/apagar a partir das abas.

**Solução**  
Abas/seções WPF finas (KISS, code-behind) que orquestram `RoutineRunner`, sessão ADHD e `IConfigRepository`/`JsonConfigRepository`, sem regras de negócio na UI. Som via `MediaSoundPlayer`; alertas ADHD via `IUserNotifier` + som.

### 9.1 Rotina UI

**Comportamento**

- Usuário pode adicionar **N** passos (nome + minutos + segundos), listá-los e remover o selecionado.
- Botões: **Start**, **Stop**, **Prosseguir**.
- **Prosseguir** habilitado **somente** quando o estado for `AwaitingAdvance`.
- Display: nome/índice do passo atual, tempo restante, estado da sessão.
- Orquestra `RoutineRunner` + `MediaSoundPlayer` (cues NearEnd / início de passo conforme §2.2–2.3).
- **Hotkey M7 (Prosseguir):** default `F8`, configurável via `HotkeySettings` / aba Ajustes ([`SPEC-V2.md`](SPEC-V2.md) §8). Mesmo `Advance()` do botão Prosseguir; só age quando `RoutineRunner.State == AwaitingAdvance`.
  - **Janela:** `PreviewKeyDown` / `KeyDown` com app em foco (tecla = `RoutineAdvanceKey`).
  - **Global:** `RegisterHotKey` com VK da tecla configurada enquanto rotina está `RunningStep` ou `AwaitingAdvance`; `UnregisterHotKey` em Stop / `Completed` / fechar janela.
  - Hint na aba Rotina reflete a tecla atual.

**Critérios de aceite**

- **Given** lista vazia **When** adiciona passo "Aquecimento" 0:01:00 **Then** lista contém 1 item com nome e duração; Start ainda respeita validação de rotina não vazia/durações > 0.
- **Given** N passos na lista **When** seleciona um e remove **Then** aquele passo some; os demais permanecem na ordem.
- **Given** rotina válida (N≥1, durações > 0) **When** Start **Then** sessão `Running`, display mostra passo índice 1 (ou 0-based documentado), nome do passo e restante ≈ duração do 1º passo.
- **Given** passo em andamento (`Running`) **When** Stop **Then** sessão para (`Idle`/`Cancelled` conforme Core); Prosseguir desabilitado.
- **Given** fim de um passo (`AwaitingAdvance`) **When** observa UI **Then** Prosseguir está habilitado; Start/Stop conforme política da sessão.
- **Given** `AwaitingAdvance` **When** clique em Prosseguir **Then** chama `Advance()`; próximo passo inicia (ou `Completed` se for o último, conforme política §8).
- **Given** estado ≠ `AwaitingAdvance` **When** observa UI **Then** Prosseguir está desabilitado.
- **Given** `AwaitingAdvance` **When** F8 (janela focada ou hotkey global registrada) **Then** mesmo efeito que Prosseguir (`Advance()`).
- **Given** estado ≠ `AwaitingAdvance` **When** F8 **Then** nenhum `Advance()` (no-op; não lança erro na UI).
- **Given** rotina `RunningStep`/`AwaitingAdvance` **When** hotkey global ativa **Then** F8 pode Prosseguir sem foco no app; **When** Stop/`Completed`/fechar **Then** hotkey desregistrada.
- **Assert** ticks/cues usam `RoutineRunner` + `MediaSoundPlayer` (sem lógica de tempo na UI).
- **Assert** contrato domínio: `Advance()` só válido em `AwaitingAdvance` (unit/regressão existentes; Win32 não unitado).

### 9.2 ADHD UI

**Problema**  
"Usar janela em foco agora" captura o próprio HaxelTimer ao clicar; o usuário não vê a lista de apps abertos. O alvo deve ser a **aplicação (processo)**: qualquer janela desse processo conta como em foco.

**Comportamento**

- Input: limite de ausência em **segundos** (`away limit`).
- **Primário:** `ComboBox`/`lista` de janelas top-level abertas (`DisplayMemberPath=Display`), alimentada por `IOpenWindowEnumerator.ListOpenWindows()`.
- Botão **"Atualizar lista"** reinspeciona e rebinda a lista.
- Ao selecionar um item, define o alvo (`WindowId` / texto associado) usado no Start.
- Start usa o `OpenWindowInfo.WindowId` selecionado (formato `process` ou `process:title`); matching no domínio compara por **processo** (`FocusWindowMatching`).
- Opcional secundário: botão **"Capturar FG"** (`IFocusMonitor.GetFocusedWindowId`) — só se útil; UX principal é lista + atualizar.
- Ao abrir a aba / após init: refresh da lista uma vez.
- Botões: **Iniciar**, **Parar**.
- Display: ativo?, ausência atual, limite; no alerta: som + `IUserNotifier`.

**Critérios de aceite**

- **Given** limite ≤ 0 **When** Start **Then** rejeita (sem sessão ativa); display continua inativo.
- **Given** limite válido e item selecionado na lista **When** Start **Then** sessão inicia com `WindowId` do item; ativo=true; ausência≈0; limite = input.
- **Given** UI após init / "Atualizar lista" **When** observa ComboBox **Then** itens = retorno de `IOpenWindowEnumerator` (Display visível); lista refreshável.
- **Given** item com processo `notepad` selecionado e FG `notepad:OutroTitulo` **When** Tick **Then** ausência = 0 (match por processo).
- **Given** FG de outro processo **When** Tick após limite **Then** alerta uma vez por ciclo.
- **Given** sessão ativa **When** Stop **Then** ativo=false; sem novos alertas.
- **Assert** UI não implementa contagem de ausência; apenas observa `IAdhdFocusSession` / portas injetadas.
- **Assert** matching documentado: `IsOnFocusTarget` — igualdade exata **ou** partes de processo iguais (`OrdinalIgnoreCase`).

### 9.3 Presets UI (mínimo)

**Comportamento**

- Nova aba ou seção **"Presets"**.
- Listagem filtrada por `FeatureType` (dropdown): nome do preset.
- Ações: **Salvar** snapshot atual simples de Countdown / Pomodoro / Alarm / Routine / **Adhd** como `OptionsJson`; **Run**; **Delete**.
- KISS: pelo menos **Countdown + Pomodoro + Alarm** com round-trip via `JsonConfigRepository` no `DefaultFilePath`.
- Preset de **Routine** pode armazenar os passos em JSON (lista de nome + duração).
- Preset de **Adhd**: ver §10.3 (`awaySeconds` + `windowId`).

**Critérios de aceite**

- **Given** dropdown `FeatureType=Countdown` e inputs da aba Contagem preenchidos **When** Salvar com nome único **Then** preset aparece na lista; `OptionsJson` contém o snapshot; arquivo em `JsonConfigRepository.DefaultFilePath` persiste.
- **Given** preset Countdown salvo **When** nova instância do repositório no mesmo path **Then** listagem inclui o preset (round-trip).
- **Given** preset Countdown na lista **When** Run **Then** sessão de Contagem inicia com os valores do snapshot (sem mutar o preset).
- **Given** preset na lista **When** Delete **Then** some da listagem e do arquivo após persistir.
- **Given** `FeatureType=Pomodoro` / `Alarm` **When** Salvar → reload → Run **Then** mesmos critérios de round-trip e execução (mínimo obrigatório).
- **Given** `FeatureType=Routine` com passos na lista da Rotina UI **When** Salvar **Then** `OptionsJson` contém os passos; Run reconstrói a lista/execução (pode ser mínimo; não bloqueia o round-trip Countdown/Pomodoro/Alarm).
- **Given** nome duplicado no mesmo `FeatureType` (case-insensitive) **When** Salvar **Then** falha com feedback; lista inalterada.
- **Assert** UI usa `IConfigRepository` / `JsonConfigRepository`; sem duplicar regras de unicidade/validação fora do Core/Infra.

---

## 10. M7 Polimento

**Problema**  
App ainda falta polimento de desktop: bandeja do sistema, notificação ADHD não bloqueante, presets ADHD na aba Presets e atalhos de teclado adicionais no nível da janela.

**Solução**  
KISS: `NotifyIcon` sempre presente enquanto o app roda; minimizar mantém a janela na barra de tarefas; abertura via tray restaura. Notificação ADHD via tray balloon / não-modal através de `IUserNotifier` (sem `MessageBox` bloqueante). Presets `FeatureType.Adhd` com `OptionsJson` tipado. Hotkeys de janela: F8 já documentado (§9.1); F9 pausa/retoma Cronômetro.

### 10.1 System tray — **status: feito**

**Comportamento (KISS)**

- `NotifyIcon` (WinForms + `UseWindowsForms`) **sempre presente** enquanto o app estiver em execução; Text `HaxelTimer`; ícone `SystemIcons.Application` (ou `.ico` se houver).
- **Minimizar** → janela minimizada permanece na barra de tarefas, sem notificação (processo continua). Ver `docs/SPEC-V2.md` §12 (V2-M11).
- **X (fechar)** → fecha o app normalmente; `Closing` dispose do `NotifyIcon`.
- Duplo clique no ícone → Abrir (`Show` + `Activate`), restaurando a janela minimizada ao estado anterior.
- Menu: **Abrir**, **Sair** (`Application.Current.Shutdown`).

**Critérios de aceite**

- [x] **Given** app em execução **When** observa bandeja **Then** ícone `NotifyIcon` está presente.
- [x] **Given** janela visível **When** Minimizar **Then** janela fica minimizada na barra de tarefas; processo continua; sem notificação.
- [x] **Given** janela minimizada **When** duplo clique / menu Abrir **Then** janela restaurada e ativa.
- [x] **Given** app em execução **When** menu → Sair **Then** processo encerra; `NotifyIcon` disposed.
- [x] **Given** janela visível **When** fecha via X **Then** app encerra (não fica só na bandeja).
- **Assert** WinForms tray não é unitado; Core/regressões existentes permanecem verdes.

### 10.2 Notificação ADHD não bloqueante — **status: feito**

**Problema**  
Alerta ADHD via `MessageBox` bloqueia a UI.

**Solução**  
Balloon tip no `NotifyIcon` via `ActionUserNotifier` (callback na App). Atualiza `AdhdLastNotifyDisplay`. Domínio: um alerta por episódio.

**Critérios de aceite**

- [x] **Given** ADHD ativo e ausência > limite **When** alerta **Then** balloon não-modal + texto em `AdhdLastNotifyDisplay` (sem `MessageBox`).
- [x] **Given** mesmo episódio já alertado **When** ticks fora do alvo **Then** sem novo alerta.
- [x] **Given** recupera foco e perde de novo além do limite **When** novo episódio **Then** novo alerta permitido.
- **Assert** Core só usa `IUserNotifier`; App troca o sink para balloon.

### 10.3 Presets ADHD — **status: feito**

**Comportamento**

- Na aba **Presets**, `FeatureType.Adhd` disponível no dropdown como os demais tipos.
- `OptionsJson` do preset ADHD: `{ "awaySeconds": 30, "windowId": "process:title" }` (ex.: `awaySeconds` = limite; `windowId` = alvo no formato documentado).
- Ações **Salvar** / **Run** / **Delete** iguais aos outros tipos (§9.3).
- **Salvar:** snapshot de `AdhdAwaySeconds` + `WindowId` da lista (ou texto `AdhdFocusWindowId`).
- **Run:** aplica `awaySeconds`, atualiza lista de janelas, tenta selecionar `windowId`, inicia ADHD e troca para `TabAdhd`.

**Critérios de aceite**

- **Given** `FeatureType=Adhd`, limite e janela/alvo válidos na UI ADHD **When** Salvar com nome único **Then** preset aparece na lista; `OptionsJson` contém `awaySeconds` e `windowId`.
- **Given** preset Adhd salvo **When** nova instância do repositório no mesmo path **Then** listagem inclui o preset (round-trip).
- **Given** preset Adhd na lista **When** Run **Then** sessão ADHD inicia com `awaySeconds` e `windowId` do snapshot (sem mutar o preset).
- **Given** preset Adhd na lista **When** Delete **Then** some da listagem e do arquivo após persistir.
- **Given** nome duplicado no mesmo `FeatureType.Adhd` (case-insensitive) **When** Salvar **Then** falha com feedback; lista inalterada.
- **Assert** UI usa `IConfigRepository` / `JsonConfigRepository`; validação de payload alinhada ao domínio ADHD.

### 10.4 Hotkeys extras (nível da janela) — **status: F8+F9 + config V2 §8**

**Comportamento (KISS — documentado)**

| Ação (default) | Config |
|----------------|--------|
| Prosseguir Rotina (`Advance`) — default **F8** | `HotkeySettings.RoutineAdvanceKey` |
| Pause/Resume **Cronômetro** — default **F9** | `HotkeySettings.StopwatchToggleKey` |

- Persistência: `%LocalAppData%\HaxelTimer\hotkeys.json` via `JsonHotkeySettingsStore` (defaults se ausente/corrupto).
- Escopo janela: `PreviewKeyDown` com teclas parseadas das settings. Global Advance: `RegisterHotKey` + `VirtualKeyMap` (F1–F12).
- Stopwatch: se `Running` → Pausar; se `Paused` → Retomar; demais → no-op.
- Hints nas abas refletem as teclas configuradas. UI: aba **Ajustes**.

**Critérios de aceite**

- **Given** Cronômetro `Running` e janela focada **When** tecla Stopwatch configurada **Then** sessão vai para `Paused`.
- **Given** Cronômetro `Paused` e janela focada **When** tecla Stopwatch **Then** sessão volta a `Running`.
- **Given** Cronômetro `Idle` **When** tecla Stopwatch **Then** no-op.
- **Given** `AwaitingAdvance` **When** tecla Advance configurada **Then** Prosseguir (`Advance`).
- **Given** settings remapeadas e salvas **When** restart / reload store **Then** valores persistem (`HotkeySettings_PersistRoundTrip`).
- Detalhes adicionais: [`SPEC-V2.md`](SPEC-V2.md) §8.
