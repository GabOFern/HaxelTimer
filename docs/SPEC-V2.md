# HaxelTimer — SPEC V2 (backlog)

**Escopo:** o que ainda falta em relação ao pedido original + UX de **listas/presets com “+”** por feature + **ADHD com listas de janelas permitidas**.

**Relação com V1:** `docs/SPEC.md` permanece a fonte do que já foi entregue (M1–M7). Esta V2 **não substitui** a V1; ela define o próximo ciclo. Toda entrega aqui segue Spec → Implement → Unitários → Regressões existentes → Novas regressões.

**Princípios:** SOLID, DRY, KISS. Reutilizar `IConfigRepository` / `SavedConfig` / `JsonConfigRepository` / `FocusWindowMatching` / sessões Core — estender, não duplicar.

---

## 0. Problema geral que a V2 resolve

| Gap | Por quê importa |
|-----|-----------------|
| Aba Presets global + formulário sempre aberto | UX deve ser **igual ao Relógio do Windows**: grid de salvos por aba, Play/Editar/Excluir no card, **+** abre tela de criar; **sem** aba Presets |
| ADHD aceita **um** processo | Estudo real usa **várias** apps ao mesmo tempo (Obsidian + Edge, VS Code + browser, etc.) |
| Sem relógio de parede | O produto foi pedido como app de “relógio” |
| Pomodoro long break só no Core | Usuário não configura pausa longa / a cada N na UI |
| Rotina só linear | Exemplo do treino “2min + 1min × 3” exige repetir passos à mão |
| Visual / áudio / hotkeys fixos | Abaixo do “programa Windows atual” e do volume/atalhos configuráveis |

---

## 1. Navegação por aba estilo Relógio do Windows (grid + tela de criar/editar)

### 1.1 Problema

A aba **Presets** genérica e formulários “sempre abertos” não batem com o Relógio do Windows: em cada modo o usuário espera **ver os salvos em grade**, com play/editar/excluir por card, e um **+** que abre a **tela de criação**.

### 1.2 Solução (UX obrigatória)

**Remover a aba `Presets` global.** CRUD vive **somente** dentro de cada aba de feature.

| Aba (header) | FeatureType | Resumo no card |
|--------------|-------------|----------------|
| Contagem (Regressão) | `Countdown` | nome + duração `hh:mm:ss` |
| Alarme | `Alarm` | nome + horário + volume |
| Pomodoro | `Pomodoro` | nome + foco/pausa (e long break quando §5) |
| Rotina | `Routine` | nome + N passos / duração total |
| ADHD | `Adhd` | nome + limite + qtd. de janelas na allow-list (§2) |
| Cronômetro | — | **sem** grid de presets nesta V2 (continua tela direta de sessão) |

#### 1.2.1 Vista Lista (default ao abrir a aba)

- Layout em **grid** (`WrapPanel` / `UniformGrid` / `ItemsControl` em grade) — **não** lista vertical única estilo ListBox puro.
- Cada **card** mostra no mínimo:
  - **Nome** do salvo
  - **Tempo / resumo** (duração, horário, etc.)
  - Botões: **Play** (executar), **Editar**, **Excluir**
- Botão **+** (canto superior da aba) → navega para a **Vista Editor** em modo criar.
- Estado vazio: mensagem curta + incentivo ao **+** (“Nenhuma contagem salva”).
- Dados: `IConfigRepository.ListByTypeAsync(FeatureType)` filtrado por aba.

#### 1.2.2 Vista Editor (criar / editar)

- Aberta via **+** (criar, campos default) ou **Editar** (campos preenchidos do `SavedConfig`).
- Contém o formulário da feature (duração, passos, allow-list ADHD, etc.).
- Ações: **Salvar** (`AddAsync` ou `UpdateAsync`), **Cancelar** (volta à Vista Lista sem persistir).
- Em modo editar, Salvar atualiza o mesmo `Id`.
- Após Salvar com sucesso → volta à Vista Lista e refresca o grid.

#### 1.2.3 Play

- **Play** no card: carrega OptionsJson e **inicia** a sessão imediatamente (contagem/alarme/pomodoro/rotina/ADHD).
- Pode permanecer na lista ou mostrar um overlay/painel “Em execução” mínimo (KISS: iniciar e, se útil, trocar para um painel Running na mesma aba — documentar escolha na implementação; default = iniciar + opcionalmente destacar card ativo).

#### 1.2.4 Persistência

- Continua `JsonConfigRepository` / `%LocalAppData%\HaxelTimer\configs.json`.
- Nomes únicos por `FeatureType` (case-insensitive), regra já no Core.

### 1.3 Critérios de aceite (testáveis)

- **Given** aba Contagem **When** abre **Then** mostra Vista Lista em grid (não formulário solto como tela principal).
- **Given** 0 presets Countdown **When** abre Contagem **Then** empty state visível; grid sem cards.
- **Given** Vista Lista **When** clica **+** **Then** Vista Editor (criar) com campos editáveis; lista some/oculta.
- **Given** Editor criar, nome “Foco 25”, duração 25:00 **When** Salvar **Then** `AddAsync` Countdown; volta à Lista; card com nome + `00:25:00` (ou formato documentado).
- **Given** card na grade **When** Play **Then** sessão inicia com OptionsJson daquele preset (sem mutar o salvo).
- **Given** card **When** Editar → altera → Salvar **Then** `UpdateAsync`; card na grade reflete novo resumo.
- **Given** card **When** Excluir (confirma) **Then** `DeleteAsync`; card some; JSON sem o id após reload.
- **Given** aba Alarme / Pomodoro / Rotina / ADHD **When** mesmos fluxos **Then** idênticos (CRUD + Play), payloads específicos.
- **Given** app **When** inspeciona tabs **Then** **não existe** aba `Presets`.
- **Given** N Countdown e M Alarm **When** grade Contagem **Then** só os N Countdown.
- **Assert** parsing de resumo do card é testável (helper puro OptionsJson → string de resumo).

### 1.4 Contratos / implementação

- Reutilizar: `IConfigRepository`, `SavedConfig`, `FeatureType`, OptionsJson existentes (+ ADHD allow-list §2).
- Novo helper testável: `PresetSummaryFormatter.Format(SavedConfig) → string` (duração/horário/etc.).
- UI: por aba, `ListView`/`ItemsControl` + `DataTemplate` de card; troca `Visibility` Lista ↔ Editor (ou `ContentControl`).
- Remover handlers/UI da aba Presets global.
- Regressões: `PresetSummary_Countdown_FormatsDuration`, `PresetSummary_Alarm_FormatsTimeAndVolume`, `PresetSummary_Adhd_CountsAllowedWindows`; integração repo já coberta — `Config_SaveAndListByType_ReturnsOnlyThatType` já existe.

#### 1.4.1 `PresetSummaryFormatter.Format` (OptionsJson → resumo do card)

Parsing: `System.Text.Json`, camelCase, case-insensitive. JSON inválido / tipo sem snapshot / campos ausentes → `"—"`.

| FeatureType | Formato | Exemplo |
|-------------|---------|---------|
| `Countdown` | `h:mm:ss` se hours>0; senão `mm:ss` | `1:05:00`, `25:00` |
| `Alarm` | `{time} · vol {volume}` | `07:00 · vol 70` |
| `Pomodoro` | `{focus}m foco / {break}m pausa` (+ ` / {long}m longa` se `longBreakMinutes` no JSON) | `25m foco / 5m pausa` |
| `Routine` | `{n} passos` (+ ` · total Xm` se steps tiverem minutes/seconds) | `2 passos · total 3m` |
| `Adhd` | `allowedWindowIds` → `{awaySeconds}s · {n} apps`; senão `windowId` → `{awaySeconds}s · 1 app` | `30s · 3 apps`, `30s · 1 app` |
| Outros / inválido | `—` | `—` |

**Critérios de aceite (testáveis)**

- **Given** Countdown `{"hours":0,"minutes":25,"seconds":0}` **When** Format **Then** `"25:00"`.
- **Given** Countdown `{"hours":1,"minutes":5,"seconds":0}` **When** Format **Then** `"1:05:00"`.
- **Given** Alarm `{"time":"07:00","volume":70}` **When** Format **Then** `"07:00 · vol 70"`.
- **Given** Pomodoro `{"focusMinutes":25,"breakMinutes":5}` **When** Format **Then** `"25m foco / 5m pausa"`.
- **Given** Pomodoro com `longBreakMinutes":15` **When** Format **Then** contém `/ 15m longa`.
- **Given** Routine com 2 steps (2m + 1m) **When** Format **Then** `"2 passos · total 3m"`.
- **Given** Adhd `allowedWindowIds` com 3 ids **When** Format **Then** `"30s · 3 apps"`.
- **Given** Adhd V1 só `windowId` **When** Format **Then** `"30s · 1 app"`.
- **Given** JSON inválido **When** Format **Then** `"—"`.

---

## 2. ADHD — listas de janelas em foco (allow-list)

### 2.1 Problema

Um único processo não cobre fluxos reais: anotar no Obsidian **e** ler PDF no Edge; codar no VS Code **e** consultar docs no browser. O usuário precisa de **presets ADHD** cujo alvo é uma **lista** de janelas/apps permitidas.

### 2.2 Solução

#### 2.2.1 Modelo

- `AdhdFocusList` (preset ADHD):
  - `Name` (via `SavedConfig.Name`)
  - `AwayLimit` (segundos)
  - `AllowedWindowIds` — `IReadOnlyList<string>` (cada id no formato `process` ou `process:title`; matching por **processo** como hoje, via `FocusWindowMatching`)
- Em foco = FG atual faz match com **qualquer** id da lista.
- Fora de foco = FG não casa com **nenhum** → conta ausência.
- CRUD da lista de janelas **dentro** do editor do preset ADHD: adicionar da ComboBox de janelas abertas, remover selecionada.
- Presets ADHD N salvos: lista “+” na aba ADHD (§1).

#### 2.2.2 Sessão

Estender `AdhdFocusSession` (ou `Start(IReadOnlyList<string> allowedIds, TimeSpan awayLimit)`):

- Rejeitar lista vazia / limite ≤ 0.
- `IsOnFocus` ⇔ `allowedIds.Any(id => FocusWindowMatching.IsOnFocusTarget(focusedId, id))`.
- Manter: 1 alerta por episódio; reset ao voltar a qualquer app da lista.

#### 2.2.3 OptionsJson (Adhd V2)

```json
{
  "awaySeconds": 30,
  "allowedWindowIds": ["Obsidian", "msedge", "Code"]
}
```

- Migrar preset V1 `{ "awaySeconds", "windowId" }`: se `windowId` presente e `allowedWindowIds` ausente → tratar como lista de 1 item (compat).

### 2.3 Critérios de aceite

- **Given** lista `[Obsidian, msedge]` e FG = Obsidian **When** Tick **Then** ausência = 0.
- **Given** mesma lista e FG = msedge **When** Tick **Then** ausência = 0.
- **Given** mesma lista e FG = Discord **When** avança além do limite **Then** 1 alerta; volta ao Obsidian → rearme.
- **Given** lista vazia **When** Start **Then** rejeita.
- **Given** UI **When** adiciona 2 apps da lista aberta e salva preset “Estudo” **Then** OptionsJson contém 2 ids; reload → Executar restaura lista e inicia.
- **Given** preset V1 só com `windowId` **When** carregar **Then** vira allow-list de 1 item (sem perder dados).
- **Assert** matching continua no Core (`FocusWindowMatching`); UI só edita a lista.

### 2.4 Contratos

- `AdhdFocusSession.Start(IReadOnlyList<string> allowedWindowIds, TimeSpan awayLimit)`
- `AdhdFocusListOptions` / DTO de serialização
- Testes unitários do match multi-id + regressão `Adhd_AllowList_AnyAllowedProcess_NoAway`
- UI: ListBox das permitidas + botões Adicionar/Remover + lista de presets “+”

---

## 3. Relógio de parede

### 3.1 Problema

O app foi pedido como “relógio”; falta mostrar a hora atual.

### 3.2 Solução

- Header sempre visível: hora local `HH:mm:ss` (e data opcional `dd/MM/yyyy`).
- Atualização via `DispatcherTimer` + `IClock`/`SystemClock`.
- Formatador puro testável: `WallClockFormatter.Format(DateTimeOffset) => "HH:mm:ss"`; `FormatDate` → `dd/MM/yyyy`.

### 3.3 Critérios

- **Given** `IClock` em 14:30:00 **When** refresh **Then** display mostra 14:30:00 (formato documentado).
- **Given** avança 1s no clock **When** tick UI **Then** display atualiza.
- Não substitui cronômetro/alarme; é só leitura de parede.
- Regressão: `WallClock_FormatsLocalTime_HHmmss`.

---

## 4. Rotina — blocos repetíveis

### 4.1 Problema

“2 min exercício + 1 min descanso × 3, depois descanso longo” exige 7 passos manuais.

### 4.2 Solução (MVP KISS — V2-M5)

- UI editor: campo **Repetições** (default `1`) ao adicionar passo. `RoutineStepItem` guarda `Repeat`; Display mostra `Name — mm:ss ×N` se `Repeat > 1`.
- **Não** expandir na ObservableCollection do editor: persistir o passo lógico com `repeat`.
- Antes de `RoutineRunner.Load` / Start: expandir via `RoutineExpansion.Expand` → lista plana de `RoutineStep` (runner **inalterado**).
- OptionsJson mantém `steps[]`; cada step pode ter `"repeat": N` opcional (default `1` se ausente):

```json
{
  "name": "Treino",
  "steps": [
    { "name": "Work", "minutes": 2, "seconds": 0, "repeat": 3 },
    { "name": "Rest", "minutes": 1, "seconds": 0 }
  ]
}
```

- Salvar da UI: serializa com campo `repeat`.
- `PresetSummaryFormatter` (Routine): conta passos e total **após expansão** (ex.: 1 step com `repeat:3` → `"3 passos · total …"`).

### 4.3 Critérios (testáveis)

- **Given** passo “Work” 2min com `repeat=3` **When** `RoutineExpansion.Expand` **Then** 3× `RoutineStep("Work", 2min)` sequenciais.
- **Given** `repeat < 1` **When** Expand **Then** rejeita (`ArgumentOutOfRangeException`).
- **Given** passo “Work” 2min com repetições 3 **When** Load+Start no runner (lista expandida) **Then** índices 0..2 são Work antes do próximo passo distinto.
- **Given** UI Repetições ≤ 0 **When** Adicionar passo **Then** rejeita.
- **Given** OptionsJson com `"repeat":3` **When** reload + Play **Then** mesma sequência expandida.
- **Given** OptionsJson sem `repeat` **When** Expand/Format **Then** trata como `1` (compat).
- **Given** 1 step 2min `repeat:3` **When** `PresetSummaryFormatter.Format` **Then** `"3 passos · total 6m"`.
- Unitários: `RoutineExpansionTests`. Regressão: `Routine_RepeatCount_ExpandsBeforeRun`.

---

## 5. Pomodoro completo na UI

### 5.1 Problema

`LongBreakMinutes` / `LongBreakEvery` só no Core.

### 5.2 Solução

- Campos na aba Pomodoro: Pausa longa (min), A cada N focos.
- Entrar no snapshot de preset Pomodoro OptionsJson.
- Defaults: 15 e 4 (já no Core).

### 5.3 Critérios

- **Given** UI LongBreak=10, Every=2 **When** Start e completa 2 focos **Then** próxima pausa é LongBreak 10:00.
- **Given** preset com esses campos **When** Executar **Then** sessão usa os valores.
- Unitários Core já cobrem a regra; regressão UI/snapshot OptionsJson.

---

## 6. Áudio e volume reais

### 6.1 Problema

`Console.Beep` ignora volume de forma útil; não é “som de alarme” de app Windows.

### 6.2 Solução (incremental)

1. `SoundVolume.Normalize(0–100)` → amplitude `0.0–1.0`; `Volume <= 0` → silêncio (skip).
2. `MediaSoundPlayer` (Windows): gera WAV PCM em memória (senoide na freq. de `BeepFrequency`, amplitude = volume) e toca via WinMM `PlaySound(SND_MEMORY)` — sem NuGet, volume real, pitch de rotina preservado.
3. Manter `ISoundPlayer`; DI/App usam `MediaSoundPlayer`. `BeepSoundPlayer` permanece como fallback (também faz skip em volume 0; `Console.Beep` ignora amplitude).
4. Volume do alarme e cues de rotina usam o mesmo contrato `SoundCue.Volume`.

### 6.3 Critérios

- **Given** volume 0 **When** `MediaSoundPlayer.Play` **Then** não emite áudio (skip; sem `PlaySound`).
- **Given** volume 100 vs 50 **When** `WavToneGenerator` **Then** pico de amostra |amp100| > |amp50| (amplitudes distintas).
- **Given** cues NearEnd/StartSequence **When** `BeepFrequency.FromCue` **Then** pitch relativo inalterado (regressões Beep_* verdes).
- Unitários: `SoundVolume`, `WavToneGenerator`, skip volume 0.
- Regressão: `Alarm_VolumeZero_DoesNotPlayAudible`.

---

## 7. Visual Fluent / Windows atual — **status: feito (V2-M7)**

### 7.1 Problema

UI WPF genérica, longe de app inbox Windows 11.

### 7.2 Solução (MVP visual — KISS, sem WPF-UI)

- Estilos em `App.xaml` com `DynamicResource` / `SystemColors` (fundo, botões, tabs) — claro/escuro seguem o sistema.
- Tipografia Segoe UI Variable; espaçamento um pouco maior; cards de preset com style `PresetCard` (CornerRadius 8, padding, borda leve).
- Ícone próprio `Assets/app.ico`: `ApplicationIcon` no csproj, `Window.Icon`, Resource + Content `CopyToOutputDirectory`; bandeja carrega via `AppIconPaths.ResolveRelativeToBase(AppContext.BaseDirectory)` (não `SystemIcons.Application`).
- Mica (Windows 11): `Dwm/MicaHelper.TryApply` via `DwmSetWindowAttribute` (`DWMWA_SYSTEMBACKDROP_TYPE=38`, Mica=2); falha silenciosa em OS antigo / hwnd inválido; fundo translúcido se aplicado.

### 7.3 Critérios (testáveis)

- **Given** baseDirectory `C:\App` **When** `AppIconPaths.ResolveRelativeToBase` **Then** path combina `Assets` + `app.ico` sob a base (separador OS).
- **Given** baseDirectory com trailing separator **When** Resolve **Then** path ainda termina com `Assets` + `app.ico`.
- **Assert** `MicaHelper.TryApply(IntPtr.Zero)` retorna `false` sem lançar (contrato do helper; smoke OS antigo = no-op).
- Checklist manual / smoke: tema sistema; ícone custom na janela e bandeja; Mica quando Win11.
- Não quebrar abas existentes (regressões de domínio verdes).
- Unitários: `AppIconPathsTests`. Regressão: `Fluent_AppIconPath_ResolvesUnderAssets`.

---

## 8. Hotkeys configuráveis — **status: feito (V2-M7)**

### 8.1 Problema

F8/F9 fixos; pedido original falava em “configurar pra ir pro próximo via tecla”.

### 8.2 Solução (MVP KISS)

- `HotkeySettings` record (`RoutineAdvanceKey`, `StopwatchToggleKey`; defaults `"F8"` / `"F9"`).
- `JsonHotkeySettingsStore` em `%LocalAppData%\HaxelTimer\hotkeys.json` (load defaults se ausente/corrupto).
- UI: aba **Ajustes** com TextBox + Salvar → persiste JSON e re-registra hotkey global de Advance.
- `PreviewKeyDown` e `RegisterHotKey` usam teclas parseadas das settings (`Enum.TryParse<Key>` + `VirtualKeyMap.FromWpfKey` para F1–F12).
- Hints nas abas Cronômetro/Rotina refletem as teclas configuradas.
- Visual Fluent / Mica / ícone: ver §7 (mesmo marco V2-M7).

### 8.3 Critérios

- **Given** arquivo `hotkeys.json` ausente ou JSON inválido **When** `Load` **Then** retorna defaults F8/F9 sem lançar.
- **Given** settings salvos com Advance=`F7`, Stopwatch=`F10` **When** novo store no mesmo path **Then** `Load` devolve exatamente esses valores (round-trip).
- **Given** Advance remapeado para F7 **When** AwaitingAdvance e F7 **Then** Advance; F8 não avança (contrato UI / PreviewKeyDown).
- Persistência sobrevive restart do app.
- Regressão nomeada: `HotkeySettings_PersistRoundTrip`.
- Hints Cronômetro/Rotina exibem as teclas atuais após Salvar.

---

## 9. Navegação lateral (NavigationView) — **V2-M8**

### 9.1 Problema

Abas horizontais (`TabControl`) ocupam foco visual no topo e competem com o conteúdo; o Relógio do Windows usa **barra lateral** com ícone + rótulo, conteúdo em tela cheia à direita, e ações com **ícones** em vez de botões textuais densos.

### 9.2 Solução

- Shell: coluna esquerda (`NavPane`) + coluna direita (header mínimo + página ativa).
- Itens de navegação definidos no Core via `AppNavigationCatalog` / `AppNavItem` (seção, título, glyph Segoe MDL2) — testável sem UI.
- Primary (topo): Cronômetro, Contagem, Pomodoro, Alarme, Rotina, ADHD.
- Footer (base): Ajustes.
- Seleção mostra **uma** página (`Page*`); demais `Collapsed`.
- Hamburger colapsa a barra para **só ícones** (largura compacta) sem perder navegação.
- Cards e controles principais: Play / Editar / Excluir / + / Iniciar / Pausar etc. como **botões-ícone** (`ToolTip` com o texto).

### 9.3 Critérios

- **Given** catálogo **When** `PrimaryItems` **Then** contém exatamente as 6 seções primary na ordem: Stopwatch, Countdown, Pomodoro, Alarm, Routine, Adhd; cada uma com `Title` não vazio e `Glyph` não vazio.
- **Given** catálogo **When** `FooterItems` **Then** contém só `Settings` com título “Ajustes”.
- **Given** `AppSection.Countdown` **When** `Find(section)` **Then** retorna item com título “Contagem”.
- **Given** seção inexistente no catálogo (não aplicável — enum fechado) **Assert** `AllItems` cobre todos os valores de `AppSection`.
- **Given** UI **When** seleciona item da nav **Then** só a página correspondente fica `Visible` (checklist smoke).
- **Given** nav expandida **When** hamburger **Then** labels ocultos / largura compacta; ícones continuam clicáveis (smoke).
- Regressão: `Navigation_PrimaryOrder_MatchesClockStyleSections`.
- Unitários: `AppNavigationCatalogTests`.

---

## 10. Instalador Windows (Inno Setup) — **V2-M9**

### 10.1 Problema

Rodar via `dotnet run` ou pasta solta não integra o app ao Windows: o usuário não encontra o **HaxelTimer** no **Pesquisar do Windows** / Menu Iniciar, nem tem instalação/desinstalação padrão.

### 10.2 Solução

- Script Inno Setup em `installer/HaxelTimer.iss`:
  - `AppId` GUID fixo para upgrades limpos.
  - `PrivilegesRequired=lowest` com `PrivilegesRequiredOverridesAllowed=dialog` (instala por usuário sem exigir admin, ou para todos os usuários).
  - Cria atalho no Menu Iniciar (`{autoprograms}\HaxelTimer`) apontando para `{app}\HaxelTimer.App.exe` (indexado pelo **Pesquisar do Windows**).
  - Tarefa opcional para atalho na Área de Trabalho.
  - Ícone próprio (`Assets\app.ico`) no instalador e no desinstalador.
  - Idioma `brazilianportuguese` (default) e `english`.
- Script de build `installer/build-installer.ps1`:
  - Publica `HaxelTimer.App` (`win-x64`, `Release`, `--self-contained true` por padrão) em `artifacts/publish/win-x64`.
  - Localiza `ISCC.exe` (PATH ou Inno Setup 6 padrão) e gera `artifacts/installer/HaxelTimer-Setup-{version}.exe`.

### 10.3 Critérios

- **Given** `installer/HaxelTimer.iss` **When** inspecionado **Then** define `AppId`, `AppName=HaxelTimer`, atalho em `{autoprograms}` para `{app}\HaxelTimer.App.exe` e ícone `app.ico`.
- **Given** `dotnet publish` em `HaxelTimer.App` (`win-x64`) **When** executado **Then** gera `HaxelTimer.App.exe` e `Assets\app.ico` sem erros.
- **Given** `ISCC.exe` instalado **When** roda `installer/build-installer.ps1` **Then** gera `HaxelTimer-Setup-*.exe` em `artifacts/installer/`.
- Regressão: `Installer_InnoScript_DefinesStartMenuShortcutForWindowsSearch`.

---

## 11. Botão único Play/Pause — **V2-M10**

### 11.1 Problema

Cronômetro, Contagem e Pomodoro exibem botões separados de **Pausar** e **Retomar** (e o Cronômetro ainda tem **Iniciar**). Os dois ficam clicáveis ao mesmo tempo, então é possível clicar em **Pausar** com a sessão já pausada (ou em **Retomar** com ela rodando): ações sem efeito, mais ruído visual e controles que contradizem o estado atual.

### 11.2 Solução

- Um **único botão de alternância** por tela, cujo ícone, tooltip e ação seguem o estado da sessão:
  - `Running` → ícone **Pause** (`\uE769`), tooltip “Pausar”; clique **pausa**.
  - `Paused` → ícone **Play** (`\uE768`), tooltip “Retomar”; clique **retoma**.
  - `Idle` com início permitido na tela (Cronômetro) → ícone **Play**, tooltip “Iniciar”; clique **inicia**.
  - Qualquer outro estado (sem sessão, `Idle` sem início direto, `Completed`, `Cancelled`, `WaitingNextPhase`, etc.) → ícone **Play**, botão **desabilitado**.
- Contagem e Pomodoro **não** iniciam pelo botão de alternância: o início continua pelo **Play do card** (preset), porque a duração vem do preset.
- Regra pura no Core: `PlayPauseToggle.Describe(SessionState? state, bool canStartFromIdle)` → `PlayPauseView(Action, Glyph, ToolTip, IsEnabled)`; `PlayPauseAction` ∈ { `None`, `Start`, `Pause`, `Resume` }.
- A UI só aplica a view e executa a ação; o atalho do Cronômetro (F9 / configurável) usa a mesma regra com `canStartFromIdle: false` (mantém pausar/retomar, sem iniciar).
- Botões **Zerar** / **Cancelar** permanecem separados.

### 11.3 Critérios

- **Given** estado `Running` **When** `Describe(state, *)` **Then** `Action=Pause`, glyph Pause, tooltip “Pausar”, habilitado.
- **Given** estado `Paused` **When** `Describe(state, *)` **Then** `Action=Resume`, glyph Play, tooltip “Retomar”, habilitado.
- **Given** estado `Idle` e `canStartFromIdle=true` **When** `Describe` **Then** `Action=Start`, glyph Play, tooltip “Iniciar”, habilitado.
- **Given** estado `Idle` e `canStartFromIdle=false` **When** `Describe` **Then** `Action=None`, desabilitado.
- **Given** sessão inexistente (`null`) **When** `Describe` **Then** `Action=None`, glyph Play, desabilitado.
- **Given** `Completed`, `Cancelled`, `Fired`, `Acknowledged` ou `WaitingNextPhase` **When** `Describe` **Then** `Action=None`, desabilitado.
- **Assert** em nenhum estado o botão oferece **Pause** para uma sessão já pausada, nem **Resume** para uma sessão rodando.
- **Given** UI das telas Cronômetro, Contagem e Pomodoro **When** inspecionada **Then** há um único botão de alternância (sem botões Pausar e Retomar separados) — checklist smoke.
- Unitários: `PlayPauseToggleTests`.
- Regressão: `PlayPause_StopwatchCycle_TogglesStartPauseResume`.

---

## 12. Minimizar para a barra de tarefas — **V2-M11**

**Status:** implementada e validada por testes automatizados.

### 12.1 Problema e evidência

O usuário relatou que, ao minimizar, o HaxelTimer some da barra de tarefas e exibe uma notificação. A causa está em `MainWindow_StateChanged` (`src/HaxelTimer.App/MainWindow.xaml.cs`): ao entrar em `WindowState.Minimized`, a janela executa `Hide()` e `ShowBalloonTip(...)` com a mensagem “HaxelTimer na bandeja”. Isso ocorre a cada minimização e obriga o usuário a reabrir o app pela bandeja.

### 12.2 Solução e reuso

- Usar o comportamento nativo do WPF/Windows. Remover o handler `MainWindow_StateChanged` e sua ligação `StateChanged` em `MainWindow.xaml`.
- Declarar `ShowInTaskbar="True"` na janela principal para deixar explícito o padrão do WPF.
- Manter o `NotifyIcon` existente, pois ele emite os alertas do foco ADHD e oferece os menus **Abrir** e **Sair**.
- KISS: remover o código que interfere na minimização, sem criar uma nova abstração no Core apenas para testar comportamento nativo.
- Atualizar `docs/SPEC.md` §10 e §10.1 e o `README.md` para refletir o novo comportamento.
- Fora de escopo: opção configurável para minimizar na bandeja, remoção do ícone da bandeja, alteração do fechamento pelo **X** e persistência.

### 12.3 Requisitos

| ID | Requisito | Critério de aceite |
|---|---|---|
| MIN-01 | Minimizar para a barra de tarefas | A partir de uma janela normal ou maximizada, ao minimizar, a janela fica minimizada, continua visível para o Windows (`Visibility.Visible`) e permanece na barra de tarefas (`ShowInTaskbar=true`). |
| MIN-02 | Silêncio ao minimizar | A ação de minimizar, inclusive repetida, não gera notificação. Alertas independentes, como os do foco ADHD, continuam permitidos com a janela minimizada. |
| MIN-03 | Restauração nativa | Ao restaurar pela barra de tarefas, a janela volta ao estado anterior (normal ou maximizado). |
| MIN-04 | Timers continuam | Com a janela minimizada, o processo, os timers, os alarmes e as rotinas continuam em execução. |
| MIN-05 | Bandeja preservada | O ícone da bandeja continua disponível; **Abrir** e o duplo clique restauram a janela minimizada no estado anterior (normal ou maximizado), preservando o comportamento existente; os alertas ADHD continuam usando a notificação da bandeja. |
| MIN-06 | Fechamento preservado | **X**, o fechamento pela barra de tarefas e o menu **Sair** encerram o app; ao fechar, o ícone da bandeja é descartado. |

### 12.4 Fluxo

```mermaid
flowchart TD
    A[Janela normal ou maximizada] -->|Minimizar| B[Minimizada na barra de tarefas]
    B -->|Usuário restaura pela barra de tarefas| A
    B -->|Abrir ou duplo clique na bandeja| A
    B -->|Alerta ADHD| D[Notificação ADHD na bandeja]
    D --> B
    A -->|Fechar com X ou Sair na bandeja| E[Descarta ícone da bandeja e encerra]
    B -->|Fechar pela barra de tarefas ou Sair na bandeja| E
```

Os timers continuam em execução em todos os estados antes do encerramento.

### 12.5 Testes e rastreabilidade

| Teste | Requisitos | Verificação |
|---|---|---|
| T-MIN-01 | MIN-01, MIN-03 | Teste da janela WPF real em thread STA: minimizar a partir de normal e de maximizado; verificar `Minimized`, `Visibility.Visible` e `ShowInTaskbar`; restaurar e verificar o estado anterior. |
| T-MIN-02 | MIN-01, MIN-02, MIN-03 | Regressão com ciclos repetidos de minimizar e restaurar, verificando que a janela nunca fica oculta. Verificação estática de que a única notificação da bandeja é a do ADHD. |
| T-MIN-03 | MIN-04, MIN-05, MIN-06 | Regressão: cronômetro e timer da UI continuam ativos com a janela minimizada; menu da bandeja restaura; fechar descarta o ícone. Suítes existentes, incluindo ADHD. |
| T-MIN-04 | MIN-01 a MIN-06 | Manual no Windows: iniciar um timer, minimizar janela normal e maximizada, repetir, conferir barra de tarefas e ausência de notificação, restaurar pela barra de tarefas e pela bandeja, conferir timer e alerta ADHD, fechar pelo X e pelo menu **Sair**. |

Os projetos de teste atuais são `net10.0` e não referenciam o App WPF. Criar `tests/HaxelTimer.App.Tests` (`net10.0-windows`) com referência ao App, reutilizando as versões existentes de xUnit e FluentAssertions. Os testes da janela são testes de componente WPF, pois a mudança remove código e não adiciona lógica de domínio. A inicialização da janela apenas lê as configurações do usuário; os testes não devem gravá-las.

### 12.6 Riscos e logs

- Risco: remover a bandeja inteira eliminaria os alertas ADHD. Mitigação: remover somente o handler de minimização.
- Risco: testes automatizados não comprovam a aparência na barra de tarefas nem a ausência visual de notificações. Mitigação: verificação no Windows.
- A minimização deixa de oferecer o envio para a bandeja, conforme solicitado. A janela minimizada continua aparecendo na lista de janelas do ADHD, assim como quando está aberta.
- Logs: minimizar é uma ação comum de interface. Nenhum log novo é necessário; não há mudança de persistência, segurança ou auditoria.
- A correção vale para a nova versão compilada; uma instalação anterior precisa ser atualizada.

### 12.7 Resultado da validação

- `dotnet test HaxelTimer.slnx -c Release`: 237 aprovados — 173 unitários do Core/Infrastructure, 49 regressões existentes e 15 testes da janela WPF em `tests/HaxelTimer.App.Tests`.
- T-MIN-01: `MainWindowMinimizeTests`. T-MIN-02 e T-MIN-03: `MainWindowMinimizeRegressionTests`.
- Os dois casos de T-MIN-01 falharam com o comportamento anterior, porque a janela ficava oculta, e passaram com a correção.
- Build Release de `src/HaxelTimer.App`: sem avisos ou erros.
- T-MIN-04: verificação manual completa não executada, incluindo a aparência visual da barra de tarefas, a exibição real do alerta ADHD com a janela minimizada e o encerramento do processo pelo menu **Sair**.

---

## 13. Ordem de entrega sugerida (marcos V2)

| Marco | Entrega | Depende |
|-------|----------|---------|
| **V2-M1** | Grid por aba (estilo Relógio) + tela criar/editar + remover aba Presets | — |
| **V2-M2** | ADHD allow-list (N janelas) + migração OptionsJson + UI lista | V2-M1 (lista presets ADHD) |
| **V2-M3** | Relógio de parede no header | — (paralelo) |
| **V2-M4** | Pomodoro long break na UI + preset | V2-M1 |
| **V2-M5** | Rotina com repetições | V2-M1 |
| **V2-M6** | Áudio com volume real | — (paralelo) |
| **V2-M7** | Fluent/ícone + hotkeys configuráveis | polimento |
| **V2-M8** | Barra lateral NavigationView + ações por ícone | V2-M1 |
| **V2-M9** | Instalador Windows (Inno Setup + Menu Iniciar / Windows Search) | V2-M7 |
| **V2-M10** | Botão único Play/Pause por tela | V2-M8 |
| **V2-M11** | Minimizar para a barra de tarefas | V2-M7 |

Cada marco: critérios nesta SPEC + unitários + ≥1 regressão + `dotnet test` verde.

---

## 14. Fora de escopo (V2 explícito)

- Conta cloud / sync entre PCs  
- WinUI obrigatório se WPF Fluent for suficiente no M7 visual  
- IA / plugins  
- Mobile  

---

## 15. Rastreio vivo

| Marco | Status |
|-------|--------|
| V2-M1 Grid Relógio por aba (sem Presets) | **Feito** — Lista/Editor por aba; aba Presets removida |
| V2-M2 ADHD allow-list | **Feito** — `Start(IReadOnlyList)` + OptionsJson `allowedWindowIds` + UI Adicionar/Remover |
| V2-M3 Relógio | **Feito** — header `WallClockDisplay` + `WallClockFormatter` + regressão `WallClock_FormatsLocalTime_HHmmss` |
| V2-M4 Pomodoro UI completa | **Feito** — LongBreak minutes + Every N no editor Pomodoro |
| V2-M5 Rotina repetições | **Feito** — `RoutineExpansion.Expand` + OptionsJson `repeat` + UI Repetições |
| V2-M6 Áudio volume | **Feito** — `MediaSoundPlayer` + `SoundVolume`/`WavToneGenerator`; App/DI; `Alarm_VolumeZero_DoesNotPlayAudible` |
| V2-M7 Fluent + hotkeys config | **Feito** — hotkeys + ícone; UI **flat minimalista** B/W/cinza com bordas fortes e sombras; Mica removido |
| V2-M8 Barra lateral + ícones | **Feito** — sidebar NavigationView; `AppNavigationCatalog`; ações por ícone; hamburger colapsa labels |
| V2-M9 Instalador Inno Setup | **Feito** — `installer/HaxelTimer.iss` + `installer/build-installer.ps1`; atalho `{autoprograms}` para Pesquisar do Windows |
| V2-M10 Botão único Play/Pause | **Feito** — `PlayPauseToggle` no Core; um botão de alternância em Cronômetro/Contagem/Pomodoro; F9 reutiliza a regra |
| V2-M11 Minimizar para a barra de tarefas | **Feito** — minimização nativa na barra de tarefas, sem notificação; `HaxelTimer.App.Tests` |
