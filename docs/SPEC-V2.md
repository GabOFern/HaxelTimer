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

- Aba ou header sempre visível: hora local `HH:mm:ss` (e data opcional).
- Atualização via `DispatcherTimer` + `IClock`/`SystemClock` (testável com fake se extrair formatador).

### 3.3 Critérios

- **Given** `IClock` em 14:30:00 **When** refresh **Then** display mostra 14:30:00 (formato documentado).
- **Given** avança 1s no clock **When** tick UI **Then** display atualiza.
- Não substitui cronômetro/alarme; é só leitura de parede.

---

## 4. Rotina — blocos repetíveis

### 4.1 Problema

“2 min exercício + 1 min descanso × 3, depois descanso longo” exige 7 passos manuais.

### 4.2 Solução

- Novo tipo de item na definição: `RoutineBlock` = lista de passos + `RepeatCount` (≥ 1).
- Expansão na carga/`Start`: o runner recebe sequência **já expandida** (KISS) **ou** interpreta blocos sem expandir (preferir expansão em `RoutineDefinitionFactory` para não complicar `RoutineRunner`).
- UI: ao adicionar, opção “Repetir N vezes” para o passo atual ou para um grupo selecionado (MVP: repetir o **último passo adicionado** N vezes **ou** marcar um grupo; escolher **uma** e documentar).

**MVP recomendado (KISS):** ao adicionar passo, campo **Repetições** (default 1). Se N=3, inserem-se 3 cópias sequenciais na definição expandida ao salvar/iniciar.

### 4.3 Critérios

- **Given** passo “Work” 2min com repetições 3 **When** Start **Then** runner executa 3× Work (índices 0..2) antes do próximo passo distinto.
- **Given** repetições ≤ 0 **When** adicionar **Then** rejeita.
- **Given** preset salvo com repetições **When** reload + Executar **Then** mesma sequência expandida.
- Regressão: `Routine_RepeatCount_ExpandsBeforeRun`.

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

1. Player baseado em **MediaPlayer** / wav embutido ou SystemSounds, respeitando `SoundCue.Volume` (0–100 → 0.0–1.0).
2. Manter `ISoundPlayer`; trocar implementação (`BeepSoundPlayer` → `MediaSoundPlayer` ou estratégia).
3. Volume do alarme e cues de rotina usam o mesmo contrato.

### 6.3 Critérios

- **Given** volume 0 **When** Play **Then** não emite áudio audível (skip ou volume 0).
- **Given** volume 100 vs 50 **When** Play **Then** player recebe amplitudes distintas (assert no fake/adapter).
- Regressão: `Alarm_VolumeZero_DoesNotPlayAudible` (já próximo do existente; estender para Media).

---

## 7. Visual Fluent / Windows atual

### 7.1 Problema

UI WPF genérica, longe de app inbox Windows 11.

### 7.2 Solução (MVP visual)

- Tema claro/escuro seguindo sistema (`SystemTheme` / `RequestTheme`).
- Tipografia Segoe UI Variable (já parcial).
- Mica/Acrylic backdrop se viável em WPF (`WindowChrome` / pacotes Fluent) **ou** migrar shell para WinUI 3 quando workload existir.
- Espaçamento e tipografia alinhados; ícone de app próprio (não só `SystemIcons.Application` na bandeja).

### 7.3 Critérios

- Checklist manual + smoke: tema sistema respeitado; ícone custom na janela/bandeja.
- Não quebrar abas existentes (regressão funcional via testes de domínio + smoke manual UI).

---

## 8. Hotkeys configuráveis

### 8.1 Problema

F8/F9 fixos; pedido original falava em “configurar pra ir pro próximo via tecla”.

### 8.2 Solução

- `HotkeySettings` persistido (JSON ao lado de configs ou no mesmo arquivo versionado).
- MVP: mapear ações `RoutineAdvance`, `StopwatchTogglePause` para teclas escolhidas (UI simples: TextBox “F8” / captura de tecla).
- Defaults = F8 / F9 atuais.

### 8.3 Critérios

- **Given** Advance remapeado para F7 **When** AwaitingAdvance e F7 **Then** Advance; F8 não avança.
- Persistência sobrevive restart.
- Regressão de serialização de settings.

---

## 9. Ordem de entrega sugerida (marcos V2)

| Marco | Entrega | Depende |
|-------|----------|---------|
| **V2-M1** | Grid por aba (estilo Relógio) + tela criar/editar + remover aba Presets | — |
| **V2-M2** | ADHD allow-list (N janelas) + migração OptionsJson + UI lista | V2-M1 (lista presets ADHD) |
| **V2-M3** | Relógio de parede no header | — (paralelo) |
| **V2-M4** | Pomodoro long break na UI + preset | V2-M1 |
| **V2-M5** | Rotina com repetições | V2-M1 |
| **V2-M6** | Áudio com volume real | — (paralelo) |
| **V2-M7** | Fluent/ícone + hotkeys configuráveis | polimento |

Cada marco: critérios nesta SPEC + unitários + ≥1 regressão + `dotnet test` verde.

---

## 10. Fora de escopo (V2 explícito)

- Conta cloud / sync entre PCs  
- WinUI obrigatório se WPF Fluent for suficiente no M7 visual  
- IA / plugins  
- Mobile  

---

## 11. Rastreio vivo

| Marco | Status |
|-------|--------|
| V2-M1 Grid Relógio por aba (sem Presets) | **Feito** — Lista/Editor por aba; aba Presets removida |
| V2-M2 ADHD allow-list | **Feito** — `Start(IReadOnlyList)` + OptionsJson `allowedWindowIds` + UI Adicionar/Remover |
| V2-M3 Relógio | **SPEC pronta** — pendente implementar |
| V2-M4 Pomodoro UI completa | **Feito** — LongBreak minutes + Every N no editor Pomodoro |
| V2-M5 Rotina repetições | **SPEC pronta** — pendente implementar |
| V2-M6 Áudio volume | **SPEC pronta** — pendente implementar |
| V2-M7 Fluent + hotkeys config | **SPEC pronta** — pendente implementar |
