
I now have a complete picture of the systems involved. Here is my full plan.

---

# Plan: Day/Game Flow for `LifeController.cs`

## 1. What exists today (findings)

| Item | Current state |
|---|---|
| `LifeController.Start()` | Immediately calls `minigameController.StartGame()` → the AZX round **starts instantly on scene load** |
| `AZXGameController.Start()` | Also auto-calls `StartGame()` itself (line 108) — a second, uncoordinated start |
| `AZX_Minigame_Canvas` | Active by default; child of it: `Background` (plain color), `GridContainer` (NumberGrid 8×13, already full of tiles), `TimerText`, `SelectionBox`, `SumPreview`, `PopupText`, `ResetButton`, `ComboText`, `GoalListRoot`, `GameOverPanel` (inactive, contains `FinalScore`) |
| Game over | `EndGame()` sets `gameOverPanel` active **instantly, no animation**, and no event is exposed |
| `UIController` | **Not present in any scene** (checked Main / MainMenuScene / Prologue) and no `Sun`/`Moon` GameObjects exist → `UIController.instance.ChangeDay()` is currently a silent no-op |
| `LifeController.DayText` | Reference is `null` in the scene → `LoadDayUI()` would throw; must be null-guarded or created |
| DOTween | Installed in `Assets/Plugins/Demigiant/DOTween` including the **UI module** (`DOTweenModuleUI.cs`) → `DOAnchorPos`, `DOPunchScale`, `DOTween` available |
| Background art available | `Assets/Main/Arts/Background/background_final.png` (sprite), `Main Menu/` folder, `background test.png`, `Surface Sea/` — usable for the intro & "different" backgrounds |

---

## 2. Desired flow (target sequence)

```
Scene load
 └─ [1] INTRO: only a full-screen background image + "Press Space to Continue" (blinking)
        ↑                                                     |
        |                                        (player presses SPACE)
        |                                                     ▼
        |                                     [2] AZX_Minigame_Canvas SetActive(true)
        |                                          slides UP from bottom (DOTween)
        |                                                     |
        |                                        grid is NOT visible yet
        |                                          wait 3 seconds (delay)
        |                                                     ▼
        |                                    [3] Grid (GridContainer) SetActive(true)
        |                                        slides UP from bottom (DOTween)
        |                                                     ▼
        |                                     [4] PvZ-style countdown on screen
        │                                        ("3","2","1","GO!"  — configurable)
        |                                                     ▼
        └── loop for next day    [5] the real round starts: minigameController.StartGame()
                                          (timer runs, tile board generated)
                                                     |
                                                     ▼
                                          [6] round ends → GAME OVER PANEL
                                              slides DOWN from top (DOTween)
                                              shows final score + a "Continue →" button
                                                     |
                                                     ▼
                                          [7] button pressed → hide minigame UI, show a
                                              DIFFERENT full-screen background for 5 seconds
                                                     ▼
                                          [8] UIController.ChangeDay() animation
                                              (Sun rises/Moon sets along the existing curve)
                                                     ▼
                                    [9] Day++, save, back to the INTRO screen (new "Day: N")
```

---

## 3. Code changes

### 3a. `Assets/Scripts/Minigame/AZXGameController.cs` — small, backwards-compatible edits
1. **New serialized bool** (default `true` so nothing else breaks):
   ```csharp
   [Tooltip("If false, Start() won't auto-start a round; an external flow controller (LifeController) starts it.")]
   public bool autoStartOnStart = true;
   ```
   In `Start()`: `if (autoStartOnStart) StartGame();` (event subscription still always happens).
2. **New public event** so the game-over panel reveal is observable:
   ```csharp
   public event System.Action GameOver;
   ```
   Raised at the end of `EndGame(bool)` **after** the panel is activated and text written.
3. *(Optional, nice-to-have)* expose `public bool RoundActive => isGameActive;`

The scene's `Minigame_Controller` will be set to `autoStartOnStart = false`.

---

### 3b. `Assets/Scripts/LifeController.cs` — rewritten orchestration

**Kept as-is (for compatibility):** the public `Data` field, `minigameController`, `DayText` references, `ChangeDay()` public method (now wired into the new flow instead of dead code).

**New serialized fields:**

| Field | Type | Purpose |
|---|---|---|
| `introScreen` | `GameObject` (CanvasGroup) | Intro overlay: background image + prompt text |
| `introPromptText` | `TextMeshProUGUI` | "Press Space to Continue" (pulse/fade loop) |
| `minigameCanvasRoot` | `RectTransform` | `AZX_Minigame_Canvas` (slides in) |
| `gridContainer` | `RectTransform` | `GridContainer` (slides in after the delay) |
| `countdownText` | `TextMeshProUGUI` | Center PvZ-style countdown label |
| `continueButton` | `Button` | The "Continue to next day" button on the game-over panel |
| `changeDayBackground` | `GameObject` | The different full screen background shown 5 s postgame |
| `gridDelay` | `float = 3f` | delay before grid becomes active |
| `canvasSlideDuration` | `float = 0.8f` | market slide-in |
| `gridSlideDuration` | `float = 0.6f` | grid slide-in |
| `panelSlideDuration` | `float = 0.5f` | game-over panel slide-in |
| `changeDayBackgroundDuration` | `float = 5f` | how long the transition background stays |
| `countdownSteps` | `string[]` | default `["3","2","1","GO!"]` (PvZ words fully configurable) |
| `countdownStepDuration` | `float = 1f` | seconds per countdown step |

**Flow state machine (`enum FlowState`):** `WaitingForSpace → CanvasSlidingIn → WaitingGridDelay → GridSlidingIn → Countdown → Playing → GameOver → DayTransitionBackground → DayChanged`

**Key methods:**

- `Start()` — init UI defaults (`introScreen` active, canvas/grid/countdown/dayBg inactive), null-guard `DayText`, read saved data once, subscribe `minigameController.GameOver += OnGameOver`, hook `continueButton.onClick` (code hook, no scene wiring needed). Prevailing per-frame `Data` reload is kept but only while in a UI/active state.
- `Update()` — when `FlowState == WaitingForSpace` and `Input.GetKeyDown(KeyCode.Space)` → `StartCoroutine(BeginRoundFlow())`.
- `IEnumerator BeginRoundFlow()`
  1. Fade out `introScreen` via `CanvasGroup.DOFade` (DOTween), then `SetActive(false)`.
  2. `minigameCanvasRoot.gameObject.SetActive(true)`; remember its home `anchoredPosition`; start `SlideFromBelow(minigameCanvasRoot)` (sets y = home − `rect.height * 1.2f`, DOTween back to home, `Ease.OutBack`, `SetEase(Ease.OutCubic)`).
  3. `yield return new WaitForSeconds(gridDelay)` — **grid stays hidden during this delay**.
  4. `gridContainer.gameObject.SetActive(true)`; `SlideFromBelow(gridContainer)` (the slide heading below the play area).
  5. Run countdown: for each `step` in `countdownSteps` → show text + `DOPunchScale` (PvZ “pop-in”), wait `countdownStepDuration`.
  6. `countdownText.gameObject.SetActive(false)`; **call `minigameController.StartGame()`** (this resets timer/score and `grid.Generate()` the tiles now that the board is visible); state → `Playing`.
- `OnGameOver()` (event handler)
  1. Guard against re-entry.
  2. Panel is already made active by `AZXGameController.EndGame`. `SlideFromTop(gameOverPanel.rectTransform)` (fully above screen → ease back to its home position).
  3. `continueButton.gameObject.SetActive(true)`; state → `RoundOver`.
- `OnContinueButtonPressed()` — public method the continue-button `onClick` calls
  1. `minigameController.StopGame()`; disable `continueButton`.
  2. Slide the minigame canvas back **down** (or instantly deactivate — configurable; default: fast `SlideToBelow`, duration 0.35 s), then `minigameCanvasRoot.gameObject.SetActive(false)`.
  3. `dayChangeBackground.SetActive(true)` (the different full-screen background, sitting above everything). `StartCoroutine(ChangeDaySequence())`.
- `IEnumerator ChangeDaySequence()`
  1. `yield return new WaitForSeconds(changeDayBackgroundDuration /*5 s*/)`.
  2. `Data.Day++; PlayerStatsDataManager.instance.SaveData(); LoadDayUI();` (update the "Day: N" label now).
  3. `UIController.Instance?.ChangeDay();` — the existing Sun/Moon curve animation. Non-null-safe.
  4. Wait the animation (`curveDuration` = 3 s) or a fixed 3s — implementation waits `UIController.curveDuration`.
  5. `dayChangeBackground.SetActive(false)`; back to the `introScreen` (`WaitingForSpace`) so the next day's entry prompt shows with the new day number. State → `WaitingForSpace`.

**Slide helpers** (DOTween-based, fall back to a manual lerp coroutine if DOTween is missing):
```csharp
IEnumerator SlideFromBelow(RectTransform rt, float duration)
IEnumerator SlideFromTop(rt, duration)
IEnumerator SlideToBottom(rt, duration)
```
All compute offsets from `rt.rect.height` so there's no hard-coded 1080px (works at any resolution).

**Null-safety / failsafes:**
- Every optional reference is null-guarded; missing references log a `[Missing Reference]` warning and skip that animation step (so we don't hard-fail a demo).
- Re-entrancy guards on `BeginRoundFlow` and `OnContinueButtonPressed`.
- `OnDisable()` unsubscribes the `GameOver` event.

---

## 4. Scene authoring (Main.unity) — required steps

Lists using the Unity MCP scene tools (or the user doing it by hand in the editor):

1. **`AZX_Minigame_Canvas` → disable** at the moment of scene start (GameObject.Inactive in editor).
2. **`AZX_Minigame_Canvas/GridContainer` → set to inactive** in the editor too (belt-and-suspenders).
3. **Create `IntroScreen_Overlay`** (new root Canvas, Screen Space – Overlay, `sortingOrder = 10`, CanvasGroup):
   - `IntroBackground` — full-stretch `Image`, sprite = `Assets/Main/Arts/Background/background_final.png` (or any chosen art), `raycastTarget = false`.
   - `PressSpaceText` — TMP, centered, "Press Space to Continue".
   - `DayChangeBackground` — full-stretch `Image`, **different artwork** (e.g. `background test.png` or `Main Menu/Main_Menu_Background.png`), `SetActive(false)` by default, `raycastTarget = false`.
4. **Inside `AZX_Minigame_Canvas`** add `CountdownText` (TMP, big font, centered, inactive default).
5. **GameOverPanel**: add a child `ContinueButton` (Button + TMP child "Continue to next day"), inactive default. Hook `onClick` → `LifeController.OnContinueButtonPressed` (scene wiring) or let `LifeController.Start()` assign it in code.
6. **`Minigame_Controller` (AZXGameController)**: set `autoStartOnStart = false`.
7. **(Required for the change-day animation to be visible)** create a `UIController` root in the Main scene with the existing `UIController` MonoBehaviour; create `SunObject` and `MoonObject` child UI images; assign them in the Inspector, so the existing `ChangeDay()` curve actually animates something. *(If art for sun/moon is not available, code stays null-safe — the 5 s background still plays, the curve just moves nothing.)*
8. **`Life_Controller` references** wired to the new objects above.

---

## 5. Default tuning values (all Inspector-editable)

| Setting | Default |
|---|---|
| gridDelay | 3 s |
| gridSlideDuration | 0.6 s |
| canvasSlideDuration | 0.8 s |
| panelSlideDuration | 0.5 s (out `Ease.OutBack`) |
| dayChangeBackgroundDuration | 5 s |
| countdownSteps | `["3","2","1","GO!"]` |
| countdownStepDuration | 1 s |

---

## 6. Risks / edge cases handled

- **Double-start race** (both `AZXGameController` and `LifeController` calling `StartGame`) → resolved by the `autoStartOnStart` flag.
- **Grid interaction during intro/countdown** → grid is inactive until the day of reveal; `grid.InteractionEnabled` only becomes `true` via `StartGame()` after countdown.
- **Portrait / any resolution** → slide offsets derive from `rect.height` instead of hardcoded pixels.
- **`UIController` absent** → covered with null-guard; scene step 7 recommended if you actually want the animation visible.
- **`DayText` null** → null-guarded load; day number is optional label.

---

## 7. Validation plan (in Act mode)

1. Enter Play mode in the Main scene (push Space manually).
2. Verify: intro → space → canvas slide-in → 3s pause → grid slide-in → countdown pops → board generates & timer runs.
3. Let timer expire (or temporarily set `timeLimit` to 5 s) → game-over panel slides from top.
4. Press Continue → canvas leaves → different background for 5 s → ChangeDay sun/moon curves → intro returns with "Day: 2".
5. Repeat for a second day (loop stability).

---

**One design question before implementing:** the countdown style — do you want **numeric** `3 → 2 → 1 → GO!` (my plan default, configurable) or the authentic Plants-vs-Zombies **"READY… SET… PLANT!"** text style? Both are trivially supported by the same `countdownSteps` array — I'll prefill accordingly once you confirm.

Once you confirm the plan (or the countdown tweak), switch me to **Act mode** and I'll implement the code changes, then set up the scene objects/wiring.