using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace VibeFighter
{
    public enum GameState
    {
        Title,
        MainMenu,
        ModeSelect,
        StageSelect,
        CharacterSelect,
        Playing,
        Paused,
        MatchOver
    }

    public enum RoundPhase
    {
        Intro,
        Fighting,
        RoundEnd,
        MatchOver
    }

    public class GameFlowController : MonoBehaviour
    {
        private const float OrthoSize = 3.60f; // 7.20 world units tall = 720px at 100 PPU
        private const int RoundsToWin = 2;
        private const float RoundSeconds = 60f;
        private const float SpawnOffsetFraction = 0.18f;

        [SerializeField] private GameAssetRegistry assetRegistry;

        private Camera _mainCam;
        private AudioManager _audio;
        private StageController _stage;
        private GroupCameraController _cameraCtrl;
        private VfxManager _vfx;
        private MatchHudView _hud;
        private SuperCutInView _superCutIn;
        private MenuScreensView _menus;

        private FighterController _p1;
        private FighterController _p2;
        private CpuBrain _cpu;

        private GameState _state = GameState.Title;
        private RoundPhase _roundPhase = RoundPhase.Intro;
        private MatchMode _selectedMode = MatchMode.VsCpu;
        private string _selectedStageId = "rooftop-twilight";
        private string _p1CharId = "red-brawler";
        private string _p2CharId = "jiujitsu-fighter";

        private int _roundNumber = 1;
        private int _p1Wins;
        private int _p2Wins;
        private int _p1Combo;
        private int _p2Combo;
        private float _roundTimeRemaining = RoundSeconds;
        private float _spawnX1;
        private float _spawnX2;
        private float _hitstopTimer;
        private bool _transitioning;
        private Coroutine _roundCoroutine;

        // Properties for runtime verification & inspection
        public GameState CurrentState => _state;
        public RoundPhase CurrentRoundPhase => _roundPhase;
        public int RoundNumber => _roundNumber;
        public int P1Wins => _p1Wins;
        public int P2Wins => _p2Wins;
        public float RoundTimeRemaining => _roundTimeRemaining;
        public FighterController P1 => _p1;
        public FighterController P2 => _p2;

        void Start()
        {
            BootstrapWorld();
            EnterTitle();
        }

        void BootstrapWorld()
        {
            _mainCam = Camera.main;
            if (_mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            _mainCam.orthographic = true;
            _mainCam.orthographicSize = OrthoSize;
            _mainCam.backgroundColor = FighterPalette.BackdropDim;

            EnsureEventSystem();

            // Core systems
            var audioGo = new GameObject("AudioManager");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<AudioManager>();
            _audio.Initialize(assetRegistry);
            _audio.StartMusic();

            var stageGo = new GameObject("StageController");
            stageGo.transform.SetParent(transform, false);
            _stage = stageGo.AddComponent<StageController>();
            _stage.Initialize(assetRegistry, OrthoSize);
            _stage.LoadStage(_selectedStageId);

            var camCtrlGo = new GameObject("GroupCameraController");
            camCtrlGo.transform.SetParent(transform, false);
            _cameraCtrl = camCtrlGo.AddComponent<GroupCameraController>();
            _cameraCtrl.Initialize(_mainCam, OrthoSize);
            _cameraCtrl.ConfigureStage(_stage.WorldWidth);

            var vfxGo = new GameObject("VfxManager");
            vfxGo.transform.SetParent(transform, false);
            _vfx = vfxGo.AddComponent<VfxManager>();
            _vfx.Initialize(assetRegistry);

            // ScreenSpaceCamera Canvas so HUD + menus render reliably in every capture path
            var canvasGo = new GameObject("GameCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _mainCam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var canvasRt = canvasGo.GetComponent<RectTransform>();

            var hudGo = new GameObject("MatchHudView", typeof(RectTransform));
            _hud = hudGo.AddComponent<MatchHudView>();
            _hud.Build(canvasRt, assetRegistry);

            var cutInGo = new GameObject("SuperCutInView", typeof(RectTransform));
            _superCutIn = cutInGo.AddComponent<SuperCutInView>();
            _superCutIn.Build(canvasRt, assetRegistry);

            var menuGo = new GameObject("MenuScreensView", typeof(RectTransform));
            _menus = menuGo.AddComponent<MenuScreensView>();
            _menus.Build(canvasRt, assetRegistry, _audio);

            WireMenuCallbacks();
        }

        void EnsureEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
            }
            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        void WireMenuCallbacks()
        {
            _menus.OnTitleAdvance = () => TransitionTo(() => SetState(GameState.MainMenu));
            _menus.OnPlaySelected = () => TransitionTo(() => SetState(GameState.ModeSelect));
            _menus.OnSettingsSelected = () => _menus.ShowSettings(true);
            _menus.OnModeChosen = mode =>
            {
                _selectedMode = mode;
                TransitionTo(() => SetState(GameState.StageSelect));
            };
            _menus.OnStageChosen = stageId =>
            {
                _selectedStageId = stageId;
                _stage.LoadStage(stageId);
                _cameraCtrl.ConfigureStage(_stage.WorldWidth);
                TransitionTo(() => SetState(GameState.CharacterSelect));
            };
            _menus.OnCharactersConfirmed = (p1Id, p2Id) =>
            {
                _p1CharId = p1Id;
                _p2CharId = p2Id;
                TransitionTo(() => StartMatchInternal());
            };
            _menus.OnBackRequested = () =>
            {
                if (_state == GameState.ModeSelect) TransitionTo(() => SetState(GameState.MainMenu));
                else if (_state == GameState.StageSelect) TransitionTo(() => SetState(GameState.ModeSelect));
                else if (_state == GameState.CharacterSelect) TransitionTo(() => SetState(GameState.StageSelect));
            };
            _menus.OnResumeRequested = TogglePause;
            _menus.OnRematchRequested = () =>
            {
                Time.timeScale = 1f;
                _audio.SetPausedDuck(false);
                TransitionTo(() => StartMatchInternal());
            };
            _menus.OnMainMenuRequested = () =>
            {
                Time.timeScale = 1f;
                _audio.SetPausedDuck(false);
                TransitionTo(() => EnterMainMenuFromMatch());
            };
        }

        void TransitionTo(System.Action action)
        {
            if (_transitioning) return;
            StartCoroutine(TransitionRoutine(action));
        }

        IEnumerator TransitionRoutine(System.Action action)
        {
            _transitioning = true;
            yield return _menus.CrossFade(action);
            _transitioning = false;
        }

        void EnterTitle()
        {
            ClearFighters();
            _hud.Hide();
            _cameraCtrl.SetIdlePanMode(true);
            SetState(GameState.Title);
        }

        void EnterMainMenuFromMatch()
        {
            if (_roundCoroutine != null) StopCoroutine(_roundCoroutine);
            ClearFighters();
            _hud.Hide();
            _cameraCtrl.SetIdlePanMode(true);
            SetState(GameState.MainMenu);
        }

        void SetState(GameState newState)
        {
            _state = newState;
            switch (newState)
            {
                case GameState.Title: _menus.ShowTitle(); break;
                case GameState.MainMenu: _menus.ShowMainMenu(); break;
                case GameState.ModeSelect: _menus.ShowModeSelect(); break;
                case GameState.StageSelect: _menus.ShowStageSelect(); break;
                case GameState.CharacterSelect: _menus.ShowCharacterSelect(_selectedMode); break;
                case GameState.Playing: _menus.HideAllScreens(); break;
                case GameState.Paused: _menus.ShowPause(true); break;
                case GameState.MatchOver: break;
            }
        }

        public void Rematch() => StartMatchInternal();

        public void StartMatchDirect(MatchMode mode, string stageId, string p1Id, string p2Id)
        {
            _selectedMode = mode;
            _selectedStageId = stageId;
            _p1CharId = p1Id;
            _p2CharId = p2Id;
            _stage.LoadStage(stageId);
            _cameraCtrl.ConfigureStage(_stage.WorldWidth);
            StartMatchInternal();
        }

        void StartMatchInternal()
        {
            Time.timeScale = 1f;
            _audio.SetPausedDuck(false);
            _menus.HideAllScreens();
            _cameraCtrl.SetIdlePanMode(false);

            ClearFighters();
            SpawnFighters();

            _roundNumber = 1;
            _p1Wins = 0;
            _p2Wins = 0;
            _cpu = _selectedMode == MatchMode.VsCpu ? new CpuBrain() : null;

            _hud.ShowForMatch(FighterCatalog.Get(_p1CharId), FighterCatalog.Get(_p2CharId), _selectedMode);
            _state = GameState.Playing;
            BeginRound();
        }

        void SpawnFighters()
        {
            float viewWidth = _cameraCtrl.ViewHalfWidth * 2f;
            float center = _stage.WorldWidth * 0.5f;
            _spawnX1 = center - viewWidth * SpawnOffsetFraction;
            _spawnX2 = center + viewWidth * SpawnOffsetFraction;
            float minX = 1.7f;
            float maxX = _stage.WorldWidth - 1.7f;

            var p1Spec = FighterCatalog.Get(_p1CharId);
            var p2Spec = FighterCatalog.Get(_p2CharId);

            var p1Go = new GameObject($"P1_{p1Spec.id}");
            p1Go.transform.SetParent(transform, false);
            _p1 = p1Go.AddComponent<FighterController>();
            _p1.Init(p1Spec, assetRegistry, _audio, _vfx, _spawnX1, _stage.GroundY, 1, minX, maxX, 10,
                f => _superCutIn.Play(p1Spec, true));

            var p2Go = new GameObject($"P2_{p2Spec.id}");
            p2Go.transform.SetParent(transform, false);
            _p2 = p2Go.AddComponent<FighterController>();
            _p2.Init(p2Spec, assetRegistry, _audio, _vfx, _spawnX2, _stage.GroundY, -1, minX, maxX, 8,
                f => _superCutIn.Play(p2Spec, false));
        }

        void ClearFighters()
        {
            if (_p1 != null) Destroy(_p1.gameObject);
            if (_p2 != null) Destroy(_p2.gameObject);
            _p1 = null;
            _p2 = null;
        }

        void BeginRound()
        {
            if (_roundCoroutine != null) StopCoroutine(_roundCoroutine);
            _roundCoroutine = StartCoroutine(RoundIntroRoutine());
        }

        IEnumerator RoundIntroRoutine()
        {
            _roundPhase = RoundPhase.Intro;
            _roundTimeRemaining = RoundSeconds;
            _p1Combo = 0;
            _p2Combo = 0;

            _p1.SetHorizontalBounds(1.7f, _stage.WorldWidth - 1.7f);
            _p2.SetHorizontalBounds(1.7f, _stage.WorldWidth - 1.7f);
            _p1.ResetForRound(_spawnX1, 1);
            _p2.ResetForRound(_spawnX2, -1);
            _p1.SetSortingBase(10);
            _p2.SetSortingBase(8);

            _cameraCtrl.TrackFighters(_p1, _p2, true, 0f);
            _hud.UpdateWins(_p1Wins, _p2Wins);
            _hud.ShowBanner($"ROUND {_roundNumber}", FighterPalette.TextPrimary, 0.7f);
            _audio.PlayRoundStart();

            yield return Ease.Delay(0.95f, false);
            if (_state != GameState.Playing) yield break;

            _hud.ShowBanner("FIGHT!", FighterPalette.AccentGold, 0.55f);
            _roundPhase = RoundPhase.Fighting;
            _p1.SetFrozen(false);
            _p2.SetFrozen(false);
        }

        void Update()
        {
            if (_transitioning) return;

            if (_state == GameState.Title)
            {
                _cameraCtrl.UpdateIdlePan(Time.unscaledDeltaTime);
                _menus.TickTitlePulse();
                if (AnyKeyOrClickPressed())
                {
                    _audio.PlayUiConfirm();
                    TransitionTo(() => SetState(GameState.MainMenu));
                }
                return;
            }

            if (_state == GameState.MainMenu || _state == GameState.ModeSelect ||
                _state == GameState.StageSelect || _state == GameState.CharacterSelect)
            {
                _cameraCtrl.UpdateIdlePan(Time.unscaledDeltaTime);
                if (_menus.IsSettingsOpen)
                {
                    if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    {
                        _audio.PlayUiClick();
                        _menus.ShowSettings(false);
                    }
                    return;
                }
                UpdateMenuNavigation();
                return;
            }

            if (_state == GameState.Paused)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    if (_menus.IsSettingsOpen) _menus.ShowSettings(false);
                    else TogglePause();
                }
                return;
            }

            if (_state == GameState.MatchOver)
            {
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.rKey.wasPressedThisFrame)
                    {
                        _audio.PlayUiConfirm();
                        TransitionTo(() => StartMatchInternal());
                    }
                    else if (Keyboard.current.escapeKey.wasPressedThisFrame)
                    {
                        _audio.PlayUiClick();
                        TransitionTo(() => EnterMainMenuFromMatch());
                    }
                }
                return;
            }

            // State == Playing
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
                return;
            }

            if (_hitstopTimer > 0f)
            {
                _hitstopTimer -= Time.unscaledDeltaTime;
                if (_hitstopTimer <= 0f) Time.timeScale = 1f;
                return;
            }

            UpdateMatchFrame(Time.deltaTime);
        }

        void UpdateMenuNavigation()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            bool up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
            bool down = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
            bool left = kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
            bool right = kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
            bool confirm = kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
            bool back = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;

            switch (_state)
            {
                case GameState.MainMenu:
                    _menus.HandleMainMenuInput(up, down, confirm);
                    break;
                case GameState.ModeSelect:
                    _menus.HandleModeInput(left, right, confirm, back);
                    break;
                case GameState.StageSelect:
                    _menus.HandleStageInput(left, right, confirm, back);
                    break;
                case GameState.CharacterSelect:
                    _menus.TickCharacterSelectCpuPick(Time.unscaledDeltaTime);
                    int p1dx = (kb.dKey.wasPressedThisFrame || (_selectedMode == MatchMode.VsCpu && kb.rightArrowKey.wasPressedThisFrame) ? 1 : 0)
                             - (kb.aKey.wasPressedThisFrame || (_selectedMode == MatchMode.VsCpu && kb.leftArrowKey.wasPressedThisFrame) ? 1 : 0);
                    int p1dy = (kb.sKey.wasPressedThisFrame || (_selectedMode == MatchMode.VsCpu && kb.downArrowKey.wasPressedThisFrame) ? 1 : 0)
                             - (kb.wKey.wasPressedThisFrame || (_selectedMode == MatchMode.VsCpu && kb.upArrowKey.wasPressedThisFrame) ? 1 : 0);
                    int p2dx = (kb.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.leftArrowKey.wasPressedThisFrame ? 1 : 0);
                    int p2dy = (kb.downArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.upArrowKey.wasPressedThisFrame ? 1 : 0);
                    _menus.HandleCharacterSelectInput(
                        p1dx, p1dy,
                        kb.spaceKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || (_selectedMode == MatchMode.VsCpu && kb.enterKey.wasPressedThisFrame),
                        p2dx, p2dy,
                        kb.enterKey.wasPressedThisFrame,
                        back);
                    break;
            }
        }

        void UpdateMatchFrame(float dt)
        {
            if (_p1 == null || _p2 == null) return;

            bool fighting = _roundPhase == RoundPhase.Fighting;
            var p1In = fighting ? ReadP1Input() : default;
            var p2In = fighting ? (_cpu != null ? _cpu.Evaluate(Time.time, _p2, _p1) : ReadP2Input()) : default;

            _p1.FaceToward(_p2.PosX);
            _p2.FaceToward(_p1.PosX);

            if (fighting)
            {
                if (p1In.IsActing) { _p1.SetSortingBase(10); _p2.SetSortingBase(8); }
                else if (p2In.IsActing) { _p2.SetSortingBase(10); _p1.SetSortingBase(8); }
            }

            _p1.Tick(dt, p1In);
            _p2.Tick(dt, p2In);

            ResolvePushBoxes();
            _cameraCtrl.TrackFighters(_p1, _p2, false, dt);

            if (fighting)
            {
                ResolveCombat();
                CheckKnockout();
                if (_roundPhase == RoundPhase.Fighting)
                {
                    _roundTimeRemaining = Mathf.Max(0f, _roundTimeRemaining - dt);
                    if (_roundTimeRemaining <= 0f) ResolveTimeout();
                }
            }

            var p1Spec = FighterCatalog.Get(_p1CharId);
            var p2Spec = FighterCatalog.Get(_p2CharId);
            _hud.SetTargets(_p1.Health01, _p2.Health01, _p1.Meter01, _p2.Meter01,
                Mathf.CeilToInt(_roundTimeRemaining), p1Spec.specialName, p2Spec.specialName, _selectedMode);
        }

        void ResolvePushBoxes()
        {
            if (_p1.IsDefeated || _p2.IsDefeated) return;
            float dist = Mathf.Abs(_p1.PosX - _p2.PosX);
            const float minSep = 0.72f;
            if (dist < minSep && Mathf.Abs(_p1.PosY - _p2.PosY) < 1.1f)
            {
                float overlapX = minSep - dist;
                float dir = _p1.PosX <= _p2.PosX ? -1f : 1f;
                float half = overlapX * 0.5f;
                _p1.PushHorizontal(dir * half);
                _p2.PushHorizontal(-dir * half);
                return;
            }

            Rect r1 = _p1.GetPushRect();
            Rect r2 = _p2.GetPushRect();
            if (!r1.Overlaps(r2)) return;

            float rectOverlap = Mathf.Min(r1.xMax, r2.xMax) - Mathf.Max(r1.xMin, r2.xMin);
            if (rectOverlap <= 0f) return;

            float d = _p1.PosX <= _p2.PosX ? -1f : 1f;
            float h = rectOverlap * 0.5f;
            _p1.PushHorizontal(d * h);
            _p2.PushHorizontal(-d * h);
        }

        void ResolveCombat()
        {
            TryHit(_p1, _p2);
            TryHit(_p2, _p1);
        }

        void TryHit(FighterController attacker, FighterController defender)
        {
            if (defender.IsDefeated) return;
            var atkOpt = attacker.GetActiveAttack();
            if (!atkOpt.HasValue) return;
            var atk = atkOpt.Value;

            var hurtOpt = defender.GetHurtRect();
            if (!hurtOpt.HasValue || !atk.worldRect.Overlaps(hurtOpt.Value)) return;

            var guardOpt = defender.GetGuardRect();
            bool blocked = guardOpt.HasValue && atk.worldRect.Overlaps(guardOpt.Value);
            bool isSpecial = atk.kind == AttackKind.Special;
            bool finisher = atk.finisher && !blocked;

            float kb = finisher ? atk.knockback * 1.9f : atk.knockback;
            float stun = finisher ? atk.hitstunSec * 1.4f : atk.hitstunSec;

            bool wasInHitstun = defender.IsInHitstun;
            defender.ApplyHit(atk.damage, kb, stun, attacker.Facing, blocked);
            attacker.MarkAttackConnected();
            attacker.RegisterOffense(blocked, isSpecial);
            defender.RegisterDefense(blocked);

            if (!blocked)
            {
                bool attackerIsP1 = attacker == _p1;
                if (attackerIsP1)
                {
                    _p1Combo = wasInHitstun ? _p1Combo + 1 : 1;
                    _hud.ShowCombo(true, _p1Combo);
                }
                else
                {
                    _p2Combo = wasInHitstun ? _p2Combo + 1 : 1;
                    _hud.ShowCombo(false, _p2Combo);
                }
            }

            Vector2 sparkPos = (atk.worldRect.center + hurtOpt.Value.center) * 0.5f;
            _vfx.SpawnHitSpark(sparkPos, blocked, isSpecial, finisher);

            if (blocked)
            {
                _audio.PlayBlock();
                _cameraCtrl.TriggerShake(0.22f);
            }
            else
            {
                _audio.PlayHit(atk.kind != AttackKind.LightHigh || finisher);
                _cameraCtrl.TriggerShake(finisher ? 0.9f : (isSpecial ? 0.45f : 0.35f));
                if (finisher || atk.kind == AttackKind.HeavyLow)
                {
                    TriggerHitstop(finisher ? 0.085f : 0.055f);
                }
            }
        }

        void TriggerHitstop(float unscaledSeconds)
        {
            Time.timeScale = 0.05f;
            _hitstopTimer = unscaledSeconds;
        }

        void CheckKnockout()
        {
            if (_p1.IsDefeated) EndRound(2, "K.O.", FighterPalette.AccentRed);
            else if (_p2.IsDefeated) EndRound(1, "K.O.", FighterPalette.AccentRed);
        }

        void ResolveTimeout()
        {
            if (_p1.Health01 > _p2.Health01) EndRound(1, "TIME UP", FighterPalette.AccentGold);
            else if (_p2.Health01 > _p1.Health01) EndRound(2, "TIME UP", FighterPalette.AccentGold);
            else
            {
                _roundPhase = RoundPhase.RoundEnd;
                _hud.ShowBanner("DRAW", FighterPalette.TextPrimary, 0.85f);
                StartCoroutine(DelayedNextRound(false));
            }
        }

        void EndRound(int winner, string bannerText, Color bannerColor)
        {
            if (_roundPhase != RoundPhase.Fighting) return;
            _roundPhase = RoundPhase.RoundEnd;

            if (winner == 1) _p1Wins++;
            else _p2Wins++;

            _hud.UpdateWins(_p1Wins, _p2Wins);
            _hud.ShowBanner(bannerText, bannerColor, 0.95f);
            if (bannerText == "K.O.") _audio.PlayKo();

            bool matchOver = _p1Wins >= RoundsToWin || _p2Wins >= RoundsToWin;
            if (matchOver)
            {
                string winnerName = winner == 1
                    ? $"P1 {FighterCatalog.Get(_p1CharId).label}"
                    : $"{(_selectedMode == MatchMode.VsCpu ? "CPU" : "P2")} {FighterCatalog.Get(_p2CharId).label}";
                StartCoroutine(DelayedMatchOver(winnerName));
            }
            else
            {
                StartCoroutine(DelayedNextRound(true));
            }
        }

        IEnumerator DelayedNextRound(bool increment)
        {
            yield return Ease.Delay(1.25f, true);
            if (_state != GameState.Playing) yield break;
            if (increment) _roundNumber++;
            BeginRound();
        }

        IEnumerator DelayedMatchOver(string winnerName)
        {
            yield return Ease.Delay(1.35f, true);
            if (_state != GameState.Playing) yield break;
            _roundPhase = RoundPhase.MatchOver;
            _state = GameState.MatchOver;
            _hud.HideBanner();
            _audio.PlayVictory();
            _menus.ShowMatchOver(winnerName, _p1Wins, _p2Wins);
        }

        public void TogglePause()
        {
            if (_state == GameState.Playing)
            {
                _state = GameState.Paused;
                Time.timeScale = 0f;
                _audio.SetPausedDuck(true);
                _menus.ShowPause(true);
            }
            else if (_state == GameState.Paused)
            {
                _state = GameState.Playing;
                Time.timeScale = 1f;
                _audio.SetPausedDuck(false);
                _menus.ShowPause(false);
            }
        }

        FighterInputState ReadP1Input()
        {
            var kb = Keyboard.current;
            if (kb == null) return default;
            bool allowArrows = _selectedMode == MatchMode.VsCpu;
            return new FighterInputState
            {
                left = kb.aKey.isPressed || (allowArrows && kb.leftArrowKey.isPressed),
                right = kb.dKey.isPressed || (allowArrows && kb.rightArrowKey.isPressed),
                crouch = kb.sKey.isPressed || (allowArrows && kb.downArrowKey.isPressed),
                block = kb.cKey.isPressed,
                jump = kb.wKey.wasPressedThisFrame || (allowArrows && kb.upArrowKey.wasPressedThisFrame),
                light = kb.fKey.wasPressedThisFrame || (allowArrows && kb.jKey.wasPressedThisFrame),
                heavy = kb.gKey.wasPressedThisFrame || (allowArrows && kb.kKey.wasPressedThisFrame),
                special = kb.vKey.wasPressedThisFrame || (allowArrows && kb.lKey.wasPressedThisFrame)
            };
        }

        FighterInputState ReadP2Input()
        {
            var kb = Keyboard.current;
            if (kb == null) return default;
            return new FighterInputState
            {
                left = kb.leftArrowKey.isPressed,
                right = kb.rightArrowKey.isPressed,
                crouch = kb.downArrowKey.isPressed,
                block = kb.slashKey.isPressed,
                jump = kb.upArrowKey.wasPressedThisFrame,
                light = kb.commaKey.wasPressedThisFrame,
                heavy = kb.periodKey.wasPressedThisFrame,
                special = kb.lKey.wasPressedThisFrame
            };
        }

        static bool AnyKeyOrClickPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            return false;
        }
    }
}
