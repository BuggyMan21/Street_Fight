using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VibeFighter
{
    public class MenuScreensView : MonoBehaviour
    {
        private GameAssetRegistry _registry;
        private AudioManager _audio;

        // Screen Roots
        private RectTransform _titleRoot;
        private RectTransform _mainMenuRoot;
        private RectTransform _modeSelectRoot;
        private RectTransform _stageSelectRoot;
        private RectTransform _charSelectRoot;
        private RectTransform _pauseRoot;
        private RectTransform _settingsRoot;
        private RectTransform _matchOverRoot;
        private Image _fadeOverlay;

        // Dynamic widgets
        private TextMeshProUGUI _titlePrompt;
        private readonly List<Image> _mainMenuBgs = new List<Image>();
        private int _mainMenuIndex;

        private readonly List<Image> _modeCardBorders = new List<Image>();
        private int _modeIndex;

        private readonly List<Image> _stageCardBorders = new List<Image>();
        private int _stageIndex;

        private readonly List<Image> _charCardBorders = new List<Image>();
        private RectTransform _p1CursorBadge;
        private RectTransform _p2CursorBadge;
        private TextMeshProUGUI _p1CursorLabel;
        private TextMeshProUGUI _p2CursorLabel;
        private TextMeshProUGUI _charSelectSub;

        private Slider _musicSlider;
        private Slider _sfxSlider;
        private TextMeshProUGUI _musicValueTmp;
        private TextMeshProUGUI _sfxValueTmp;
        private TextMeshProUGUI _muteBtnTmp;
        private bool _updatingSliders;

        private TextMeshProUGUI _matchOverTitle;
        private TextMeshProUGUI _matchOverScore;

        // Callbacks
        public Action OnTitleAdvance;
        public Action OnPlaySelected;
        public Action OnSettingsSelected;
        public Action<MatchMode> OnModeChosen;
        public Action<string> OnStageChosen;
        public Action<string, string> OnCharactersConfirmed;
        public Action OnBackRequested;
        public Action OnResumeRequested;
        public Action OnRematchRequested;
        public Action OnMainMenuRequested;

        private MatchMode _currentMode = MatchMode.VsCpu;
        private int _p1CharIdx;
        private int _p2CharIdx = 1;
        private bool _p1Locked;
        private bool _p2Locked;
        private float _p1CpuPickTimer = -1f;

        public void Build(RectTransform canvasRoot, GameAssetRegistry registry, AudioManager audio)
        {
            _registry = registry;
            _audio = audio;

            var myRt = GetComponent<RectTransform>();
            if (myRt == null) myRt = gameObject.AddComponent<RectTransform>();
            myRt.SetParent(canvasRoot, false);
            UiBuilder.StretchFull(myRt);

            BuildTitleScreen(myRt);
            BuildMainMenuScreen(myRt);
            BuildModeSelectScreen(myRt);
            BuildStageSelectScreen(myRt);
            BuildCharacterSelectScreen(myRt);
            BuildPauseOverlay(myRt);
            BuildSettingsOverlay(myRt);
            BuildMatchOverOverlay(myRt);

            _fadeOverlay = UiBuilder.CreateImage("FadeOverlay", myRt, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0f), false);
            UiBuilder.StretchFull(_fadeOverlay.rectTransform);
            _fadeOverlay.gameObject.SetActive(false);

            HideAllScreens();
        }

        public void HideAllScreens()
        {
            _titleRoot.gameObject.SetActive(false);
            _mainMenuRoot.gameObject.SetActive(false);
            _modeSelectRoot.gameObject.SetActive(false);
            _stageSelectRoot.gameObject.SetActive(false);
            _charSelectRoot.gameObject.SetActive(false);
            _pauseRoot.gameObject.SetActive(false);
            _settingsRoot.gameObject.SetActive(false);
            _matchOverRoot.gameObject.SetActive(false);
        }

        public void ShowTitle()
        {
            HideAllScreens();
            _titleRoot.gameObject.SetActive(true);
        }

        public void ShowMainMenu()
        {
            HideAllScreens();
            _mainMenuRoot.gameObject.SetActive(true);
            SetMainMenuHighlight(0);
        }

        public void ShowModeSelect()
        {
            HideAllScreens();
            _modeSelectRoot.gameObject.SetActive(true);
            SetModeHighlight(0);
        }

        public void ShowStageSelect()
        {
            HideAllScreens();
            _stageSelectRoot.gameObject.SetActive(true);
            SetStageHighlight(0);
        }

        public void ShowCharacterSelect(MatchMode mode)
        {
            HideAllScreens();
            _currentMode = mode;
            _p1CharIdx = 0;
            _p2CharIdx = 1;
            _p1Locked = false;
            _p2Locked = false;
            _p1CpuPickTimer = -1f;

            _charSelectSub.text = mode == MatchMode.VsPlayer
                ? "P1: WASD + F/Space    |    P2: Arrows + Enter"
                : "WASD or Arrows to choose    |    Enter / Space / Click to lock in";
            _p2CursorBadge.gameObject.SetActive(mode == MatchMode.VsPlayer);
            _p2CursorLabel.text = mode == MatchMode.VsCpu ? "CPU" : "P2";

            _charSelectRoot.gameObject.SetActive(true);
            RefreshCharacterCursors();
        }

        public void ShowPause(bool show)
        {
            _pauseRoot.gameObject.SetActive(show);
        }

        public void ShowSettings(bool show)
        {
            if (show) SyncSettingsUi();
            _settingsRoot.gameObject.SetActive(show);
        }

        public void ShowMatchOver(string winnerLabel, int p1Wins, int p2Wins)
        {
            _matchOverTitle.text = $"{winnerLabel.ToUpperInvariant()} WINS!";
            _matchOverScore.text = $"ROUNDS   {p1Wins}  -  {p2Wins}";
            _matchOverRoot.gameObject.SetActive(true);
        }

        public System.Collections.IEnumerator CrossFade(Action midAction)
        {
            _fadeOverlay.gameObject.SetActive(true);
            yield return Ease.Tween(0.14f, p =>
            {
                _fadeOverlay.color = new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, p);
            }, Ease.OutCubic, unscaled: true);
            midAction?.Invoke();
            yield return Ease.Tween(0.16f, p =>
            {
                _fadeOverlay.color = new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 1f - p);
            }, Ease.OutCubic, unscaled: true);
            _fadeOverlay.gameObject.SetActive(false);
        }

        // --- Screen Builders ---

        void BuildTitleScreen(RectTransform parent)
        {
            _titleRoot = UiBuilder.CreateRect("TitleScreen", parent);
            UiBuilder.StretchFull(_titleRoot);

            // Subtle dark gradient scrim so title pops over the live panning rooftop
            var scrim = UiBuilder.CreateImage("Scrim", _titleRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.42f), true);
            UiBuilder.StretchFull(scrim.rectTransform);
            var clickBtn = scrim.gameObject.AddComponent<Button>();
            clickBtn.transition = Selectable.Transition.None;
            clickBtn.onClick.AddListener(() => { _audio?.PlayUiConfirm(); OnTitleAdvance?.Invoke(); });

            var title = UiBuilder.CreateText("GameTitle", _titleRoot, "VIBE FIGHTER", 112f, FighterPalette.AccentGold,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            title.rectTransform.anchorMin = new Vector2(0.5f, 0.62f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            title.rectTransform.sizeDelta = new Vector2(1200f, 150f);

            var sub = UiBuilder.CreateText("Subtitle", _titleRoot, "ROOFTOP ARCADE SHOWDOWN", 28f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            sub.characterSpacing = 8f;
            sub.rectTransform.anchorMin = new Vector2(0.5f, 0.50f);
            sub.rectTransform.anchorMax = new Vector2(0.5f, 0.50f);
            sub.rectTransform.sizeDelta = new Vector2(900f, 50f);

            var promptPanel = UiBuilder.CreatePanel("PromptBacking", _titleRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.72f),
                FighterPalette.AccentBlue, 2f, false);
            promptPanel.rectTransform.anchorMin = new Vector2(0.5f, 0.25f);
            promptPanel.rectTransform.anchorMax = new Vector2(0.5f, 0.25f);
            promptPanel.rectTransform.sizeDelta = new Vector2(560f, 64f);

            _titlePrompt = UiBuilder.CreateText("Prompt", promptPanel.rectTransform, "PRESS ANY KEY OR CLICK", 24f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            _titlePrompt.characterSpacing = 5f;
            UiBuilder.StretchFull(_titlePrompt.rectTransform, 8f);
        }

        void BuildMainMenuScreen(RectTransform parent)
        {
            _mainMenuRoot = UiBuilder.CreateRect("MainMenuScreen", parent);
            UiBuilder.StretchFull(_mainMenuRoot);

            var scrim = UiBuilder.CreateImage("Scrim", _mainMenuRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.68f), true);
            UiBuilder.StretchFull(scrim.rectTransform);

            var header = UiBuilder.CreateText("Header", _mainMenuRoot, "VIBE FIGHTER", 82f, FighterPalette.AccentGold,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            header.rectTransform.anchorMin = new Vector2(0.5f, 0.78f);
            header.rectTransform.anchorMax = new Vector2(0.5f, 0.78f);
            header.rectTransform.sizeDelta = new Vector2(900f, 110f);

            var panel = UiBuilder.CreatePanel("MenuCard", _mainMenuRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.PanelSlate.r, FighterPalette.PanelSlate.g, FighterPalette.PanelSlate.b, 0.94f),
                FighterPalette.PanelBorder, 2f, true);
            panel.rectTransform.anchorMin = new Vector2(0.5f, 0.44f);
            panel.rectTransform.anchorMax = new Vector2(0.5f, 0.44f);
            panel.rectTransform.sizeDelta = new Vector2(520f, 340f);

            var btnPlay = UiBuilder.CreateButton("PlayButton", panel.rectTransform, _registry.whiteSquareSprite,
                "PLAY VERSUS", 420f, 76f, 30f, FighterPalette.AccentGold,
                () => { _audio?.PlayUiConfirm(); OnPlaySelected?.Invoke(); }, out var bg0, out _);
            btnPlay.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 70f);
            _mainMenuBgs.Add(bg0);

            var btnSettings = UiBuilder.CreateButton("SettingsButton", panel.rectTransform, _registry.whiteSquareSprite,
                "SETTINGS", 420f, 76f, 30f, FighterPalette.AccentBlue,
                () => { _audio?.PlayUiConfirm(); OnSettingsSelected?.Invoke(); }, out var bg1, out _);
            btnSettings.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -28f);
            _mainMenuBgs.Add(bg1);

            var hint = UiBuilder.CreateText("Hint", panel.rectTransform,
                "W/S or Arrows to navigate   •   Enter / Space to confirm", 18f, FighterPalette.TextMuted,
                TextAlignmentOptions.Center, FontStyles.Normal, false);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -124f);
            hint.rectTransform.sizeDelta = new Vector2(480f, 40f);
        }

        void BuildModeSelectScreen(RectTransform parent)
        {
            _modeSelectRoot = UiBuilder.CreateRect("ModeSelectScreen", parent);
            UiBuilder.StretchFull(_modeSelectRoot);

            var scrim = UiBuilder.CreateImage("Scrim", _modeSelectRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.78f), true);
            UiBuilder.StretchFull(scrim.rectTransform);

            CreateScreenHeading(_modeSelectRoot, "SELECT MODE", "Choose your battle format");

            CreateCard(_modeSelectRoot, "Card_1v1", -290f, -20f, 500f, 440f, _registry.mode1v1Card,
                "1 VS 1", "Two players, one keyboard", FighterPalette.AccentBlue,
                () => { _audio?.PlayUiConfirm(); OnModeChosen?.Invoke(MatchMode.VsPlayer); }, out var b0);
            _modeCardBorders.Add(b0);

            CreateCard(_modeSelectRoot, "Card_1vCpu", 290f, -20f, 500f, 440f, _registry.mode1vCpuCard,
                "1 VS CPU", "Challenge the rooftop AI", FighterPalette.AccentBlue,
                () => { _audio?.PlayUiConfirm(); OnModeChosen?.Invoke(MatchMode.VsCpu); }, out var b1);
            _modeCardBorders.Add(b1);

            CreateBackButton(_modeSelectRoot, () => { _audio?.PlayUiClick(); OnBackRequested?.Invoke(); });
        }

        void BuildStageSelectScreen(RectTransform parent)
        {
            _stageSelectRoot = UiBuilder.CreateRect("StageSelectScreen", parent);
            UiBuilder.StretchFull(_stageSelectRoot);

            var scrim = UiBuilder.CreateImage("Scrim", _stageSelectRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.78f), true);
            UiBuilder.StretchFull(scrim.rectTransform);

            CreateScreenHeading(_stageSelectRoot, "SELECT STAGE", "Pick your rooftop arena");

            var stages = StageCatalog.All;
            for (int i = 0; i < stages.Count; i++)
            {
                var st = stages[i];
                float x = (i - 0.5f) * 620f;
                Sprite bg = _registry.GetStageBackground(st.id);
                int idx = i;
                CreateCard(_stageSelectRoot, $"StageCard_{st.id}", x, -20f, 540f, 440f, bg,
                    st.label.ToUpperInvariant(), st.subtitle, FighterPalette.AccentGold,
                    () => { _audio?.PlayUiConfirm(); OnStageChosen?.Invoke(StageCatalog.All[idx].id); }, out var border);
                _stageCardBorders.Add(border);
            }

            CreateBackButton(_stageSelectRoot, () => { _audio?.PlayUiClick(); OnBackRequested?.Invoke(); });
        }

        private const int CharCols = 4;
        private const float CharCardW = 340f;
        private const float CharCardH = 295f;
        private const float CharGapX = 380f;
        private const float CharGapY = 325f;
        private const float CharOriginY = 148f;

        Vector2 GetCharCardPos(int index, int totalCount)
        {
            int rows = Mathf.CeilToInt((float)totalCount / CharCols);
            int row = index / CharCols;
            int col = index % CharCols;
            int colsInRow = (row == rows - 1 && totalCount % CharCols != 0) ? (totalCount % CharCols) : CharCols;
            float x = (col - (colsInRow - 1) * 0.5f) * CharGapX;
            float y = CharOriginY - row * CharGapY;
            return new Vector2(x, y);
        }

        void BuildCharacterSelectScreen(RectTransform parent)
        {
            _charSelectRoot = UiBuilder.CreateRect("CharacterSelectScreen", parent);
            UiBuilder.StretchFull(_charSelectRoot);

            var scrim = UiBuilder.CreateImage("Scrim", _charSelectRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.84f), true);
            UiBuilder.StretchFull(scrim.rectTransform);

            _charSelectSub = CreateScreenHeading(_charSelectRoot, "SELECT FIGHTER", "");

            var roster = FighterCatalog.All;
            for (int i = 0; i < roster.Count; i++)
            {
                var f = roster[i];
                Vector2 pos = GetCharCardPos(i, roster.Count);
                Sprite portrait = _registry.GetFighterBundle(f.id)?.portrait;
                int idx = i;
                string info = $"{f.archetype} • {f.specialName}";
                CreateCard(_charSelectRoot, $"CharCard_{f.id}", pos.x, pos.y, CharCardW, CharCardH, portrait,
                    f.label.ToUpperInvariant(), info, FighterPalette.AccentBlue,
                    () => ClickCharacterCard(idx), out var border);
                _charCardBorders.Add(border);
            }

            _p1CursorBadge = UiBuilder.CreatePanel("P1Badge", _charSelectRoot, _registry.whiteSquareSprite,
                FighterPalette.AccentBlue, FighterPalette.TextPrimary, 2f, false).rectTransform;
            _p1CursorBadge.sizeDelta = new Vector2(82f, 34f);
            _p1CursorLabel = UiBuilder.CreateText("Label", _p1CursorBadge, "P1", 20f, FighterPalette.BackgroundDeep);
            UiBuilder.StretchFull(_p1CursorLabel.rectTransform);

            _p2CursorBadge = UiBuilder.CreatePanel("P2Badge", _charSelectRoot, _registry.whiteSquareSprite,
                FighterPalette.AccentRed, FighterPalette.TextPrimary, 2f, false).rectTransform;
            _p2CursorBadge.sizeDelta = new Vector2(82f, 34f);
            _p2CursorLabel = UiBuilder.CreateText("Label", _p2CursorBadge, "P2", 20f, FighterPalette.TextPrimary);
            UiBuilder.StretchFull(_p2CursorLabel.rectTransform);

            CreateBackButton(_charSelectRoot, () => { _audio?.PlayUiClick(); OnBackRequested?.Invoke(); });
        }

        void BuildPauseOverlay(RectTransform parent)
        {
            _pauseRoot = UiBuilder.CreateRect("PauseOverlay", parent);
            UiBuilder.StretchFull(_pauseRoot);

            var dim = UiBuilder.CreateImage("Dim", _pauseRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.72f), true);
            UiBuilder.StretchFull(dim.rectTransform);

            var panel = UiBuilder.CreatePanel("PausePanel", _pauseRoot, _registry.whiteSquareSprite,
                FighterPalette.PanelSlate, FighterPalette.AccentGold, 2f, true);
            panel.rectTransform.sizeDelta = new Vector2(480f, 460f);

            var title = UiBuilder.CreateText("Title", panel.rectTransform, "PAUSED", 46f, FighterPalette.AccentGold,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            title.rectTransform.anchoredPosition = new Vector2(0f, 165f);
            title.rectTransform.sizeDelta = new Vector2(420f, 64f);

            var b1 = UiBuilder.CreateButton("ResumeBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "RESUME", 360f, 64f, 26f, FighterPalette.AccentGold,
                () => { _audio?.PlayUiConfirm(); OnResumeRequested?.Invoke(); }, out _, out _);
            b1.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 70f);

            var b2 = UiBuilder.CreateButton("SettingsBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "SETTINGS", 360f, 64f, 26f, FighterPalette.AccentBlue,
                () => { _audio?.PlayUiClick(); ShowSettings(true); }, out _, out _);
            b2.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -12f);

            var b3 = UiBuilder.CreateButton("RematchBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "RESTART MATCH", 360f, 64f, 26f, FighterPalette.AccentBlue,
                () => { _audio?.PlayUiConfirm(); OnRematchRequested?.Invoke(); }, out _, out _);
            b3.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -94f);

            var b4 = UiBuilder.CreateButton("MenuBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "MAIN MENU", 360f, 64f, 26f, FighterPalette.AccentRed,
                () => { _audio?.PlayUiClick(); OnMainMenuRequested?.Invoke(); }, out _, out _);
            b4.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -176f);
        }

        void BuildSettingsOverlay(RectTransform parent)
        {
            _settingsRoot = UiBuilder.CreateRect("SettingsOverlay", parent);
            UiBuilder.StretchFull(_settingsRoot);

            var dim = UiBuilder.CreateImage("Dim", _settingsRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.78f), true);
            UiBuilder.StretchFull(dim.rectTransform);

            var panel = UiBuilder.CreatePanel("SettingsPanel", _settingsRoot, _registry.whiteSquareSprite,
                FighterPalette.PanelSlate, FighterPalette.AccentBlue, 2f, true);
            panel.rectTransform.sizeDelta = new Vector2(640f, 520f);

            var title = UiBuilder.CreateText("Title", panel.rectTransform, "SETTINGS", 44f, FighterPalette.AccentGold,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            title.rectTransform.anchoredPosition = new Vector2(0f, 195f);
            title.rectTransform.sizeDelta = new Vector2(560f, 60f);

            _musicValueTmp = UiBuilder.CreateText("MusicLabel", panel.rectTransform, "MUSIC VOLUME: 45%", 22f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Left, FontStyles.Bold, false);
            _musicValueTmp.rectTransform.anchoredPosition = new Vector2(-20f, 112f);
            _musicValueTmp.rectTransform.sizeDelta = new Vector2(460f, 34f);

            _musicSlider = UiBuilder.CreateSlider("MusicSlider", panel.rectTransform, _registry.whiteSquareSprite,
                500f, 28f, 0.45f, v =>
                {
                    if (_updatingSliders) return;
                    _audio?.SetMusicVolume(v);
                    _musicValueTmp.text = $"MUSIC VOLUME: {Mathf.RoundToInt(v * 100f)}%";
                });
            _musicSlider.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 70f);

            _sfxValueTmp = UiBuilder.CreateText("SfxLabel", panel.rectTransform, "SFX VOLUME: 85%", 22f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Left, FontStyles.Bold, false);
            _sfxValueTmp.rectTransform.anchoredPosition = new Vector2(-20f, 4f);
            _sfxValueTmp.rectTransform.sizeDelta = new Vector2(460f, 34f);

            _sfxSlider = UiBuilder.CreateSlider("SfxSlider", panel.rectTransform, _registry.whiteSquareSprite,
                500f, 28f, 0.85f, v =>
                {
                    if (_updatingSliders) return;
                    _audio?.SetSfxVolume(v);
                    _sfxValueTmp.text = $"SFX VOLUME: {Mathf.RoundToInt(v * 100f)}%";
                });
            _sfxSlider.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -38f);

            var muteBtn = UiBuilder.CreateButton("MuteBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "MUTE: OFF", 240f, 58f, 22f, FighterPalette.AccentBlue, () =>
                {
                    if (_audio == null) return;
                    _audio.SetMuted(!_audio.Muted);
                    _audio.PlayUiClick();
                    SyncSettingsUi();
                }, out _, out _muteBtnTmp);
            muteBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-130f, -122f);

            var resetBtn = UiBuilder.CreateButton("ResetBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "RESET DEFAULTS", 240f, 58f, 22f, FighterPalette.AccentGold, () =>
                {
                    _audio?.ResetDefaults();
                    _audio?.PlayUiClick();
                    SyncSettingsUi();
                }, out _, out _);
            resetBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(130f, -122f);

            var backBtn = UiBuilder.CreateButton("CloseBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "BACK", 320f, 62f, 24f, FighterPalette.AccentGold, () =>
                {
                    _audio?.PlayUiClick();
                    ShowSettings(false);
                }, out _, out _);
            backBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -205f);
        }

        void BuildMatchOverOverlay(RectTransform parent)
        {
            _matchOverRoot = UiBuilder.CreateRect("MatchOverOverlay", parent);
            UiBuilder.StretchFull(_matchOverRoot);

            var dim = UiBuilder.CreateImage("Dim", _matchOverRoot, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.72f), true);
            UiBuilder.StretchFull(dim.rectTransform);

            var panel = UiBuilder.CreatePanel("MatchOverPanel", _matchOverRoot, _registry.whiteSquareSprite,
                FighterPalette.PanelSlate, FighterPalette.AccentGold, 3f, true);
            panel.rectTransform.sizeDelta = new Vector2(680f, 400f);

            _matchOverTitle = UiBuilder.CreateText("WinnerTitle", panel.rectTransform, "P1 WINS!", 48f, FighterPalette.AccentGold,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            _matchOverTitle.rectTransform.anchoredPosition = new Vector2(0f, 115f);
            _matchOverTitle.rectTransform.sizeDelta = new Vector2(620f, 70f);

            _matchOverScore = UiBuilder.CreateText("ScoreText", panel.rectTransform, "ROUNDS  2 - 0", 30f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold, false);
            _matchOverScore.rectTransform.anchoredPosition = new Vector2(0f, 40f);
            _matchOverScore.rectTransform.sizeDelta = new Vector2(520f, 46f);

            var rematchBtn = UiBuilder.CreateButton("RematchBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "REMATCH  (R)", 380f, 68f, 26f, FighterPalette.AccentGold,
                () => { _audio?.PlayUiConfirm(); OnRematchRequested?.Invoke(); }, out _, out _);
            rematchBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -44f);

            var menuBtn = UiBuilder.CreateButton("MainMenuBtn", panel.rectTransform, _registry.whiteSquareSprite,
                "MAIN MENU  (ESC)", 380f, 68f, 26f, FighterPalette.AccentBlue,
                () => { _audio?.PlayUiClick(); OnMainMenuRequested?.Invoke(); }, out _, out _);
            menuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -128f);
        }

        // --- Helpers & Input Handling ---

        TextMeshProUGUI CreateScreenHeading(RectTransform root, string title, string subtitle)
        {
            var h = UiBuilder.CreateText("Heading", root, title, 62f, FighterPalette.AccentGold,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            h.rectTransform.anchorMin = new Vector2(0.5f, 0.88f);
            h.rectTransform.anchorMax = new Vector2(0.5f, 0.88f);
            h.rectTransform.sizeDelta = new Vector2(960f, 80f);

            var sub = UiBuilder.CreateText("Subheading", root, subtitle, 22f, FighterPalette.TextMuted,
                TextAlignmentOptions.Center, FontStyles.Normal, false);
            sub.rectTransform.anchorMin = new Vector2(0.5f, 0.80f);
            sub.rectTransform.anchorMax = new Vector2(0.5f, 0.80f);
            sub.rectTransform.sizeDelta = new Vector2(1100f, 40f);
            return sub;
        }

        void CreateCard(
            RectTransform root,
            string name,
            float x,
            float y,
            float width,
            float height,
            Sprite thumbSprite,
            string title,
            string subtitle,
            Color accent,
            UnityEngine.Events.UnityAction onClick,
            out Image borderOut)
        {
            var cardRt = UiBuilder.CreateRect(name, root);
            cardRt.anchoredPosition = new Vector2(x, y);
            cardRt.sizeDelta = new Vector2(width, height);

            borderOut = cardRt.gameObject.AddComponent<Image>();
            borderOut.sprite = _registry.whiteSquareSprite;
            borderOut.color = FighterPalette.PanelBorder;
            borderOut.raycastTarget = true;

            var inner = UiBuilder.CreateImage("Inner", cardRt, _registry.whiteSquareSprite, FighterPalette.PanelSlate, false);
            UiBuilder.StretchFull(inner.rectTransform, 4f);

            var btn = cardRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = inner;
            var colors = btn.colors;
            colors.highlightedColor = new Color(accent.r * 0.35f + 0.65f, accent.g * 0.35f + 0.65f, accent.b * 0.35f + 0.65f, 1f);
            colors.pressedColor = new Color(accent.r * 0.6f, accent.g * 0.6f, accent.b * 0.6f, 1f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);

            var thumb = UiBuilder.CreateImage("Thumbnail", inner.rectTransform, thumbSprite, Color.white, false);
            thumb.preserveAspect = true;
            thumb.rectTransform.anchorMin = new Vector2(0.06f, 0.28f);
            thumb.rectTransform.anchorMax = new Vector2(0.94f, 0.94f);
            thumb.rectTransform.offsetMin = Vector2.zero;
            thumb.rectTransform.offsetMax = Vector2.zero;

            var t = UiBuilder.CreateText("Title", inner.rectTransform, title, 26f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            t.enableAutoSizing = true;
            t.fontSizeMin = 16f;
            t.fontSizeMax = 28f;
            t.rectTransform.anchorMin = new Vector2(0.04f, 0.14f);
            t.rectTransform.anchorMax = new Vector2(0.96f, 0.27f);
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;

            var sub = UiBuilder.CreateText("Subtitle", inner.rectTransform, subtitle, 15f, FighterPalette.TextMuted,
                TextAlignmentOptions.Center, FontStyles.Normal, false);
            sub.enableAutoSizing = true;
            sub.fontSizeMin = 11f;
            sub.fontSizeMax = 16f;
            sub.rectTransform.anchorMin = new Vector2(0.04f, 0.03f);
            sub.rectTransform.anchorMax = new Vector2(0.96f, 0.14f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = Vector2.zero;
        }

        void CreateBackButton(RectTransform root, UnityEngine.Events.UnityAction onClick)
        {
            var btn = UiBuilder.CreateButton("BackButton", root, _registry.whiteSquareSprite,
                "BACK  (ESC)", 220f, 54f, 20f, FighterPalette.AccentGold, onClick, out _, out _);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.08f);
            rt.anchorMax = new Vector2(0.5f, 0.08f);
            rt.anchoredPosition = Vector2.zero;
        }

        void SyncSettingsUi()
        {
            if (_audio == null) return;
            _updatingSliders = true;
            _musicSlider.value = _audio.MusicVolume;
            _sfxSlider.value = _audio.SfxVolume;
            _musicValueTmp.text = $"MUSIC VOLUME: {Mathf.RoundToInt(_audio.MusicVolume * 100f)}%";
            _sfxValueTmp.text = $"SFX VOLUME: {Mathf.RoundToInt(_audio.SfxVolume * 100f)}%";
            _muteBtnTmp.text = $"MUTE: {(_audio.Muted ? "ON" : "OFF")}";
            _updatingSliders = false;
        }

        public void TickTitlePulse()
        {
            if (_titleRoot.gameObject.activeInHierarchy && _titlePrompt != null)
            {
                float a = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.25f));
                var c = _titlePrompt.color;
                c.a = a;
                _titlePrompt.color = c;
            }
        }

        public void TickCharacterSelectCpuPick(float unscaledDt)
        {
            if (_p1CpuPickTimer > 0f)
            {
                _p1CpuPickTimer -= unscaledDt;
                if (_p1CpuPickTimer <= 0f)
                {
                    _p2Locked = true;
                    RefreshCharacterCursors();
                    _audio?.PlayUiConfirm();
                    var roster = FighterCatalog.All;
                    OnCharactersConfirmed?.Invoke(roster[_p1CharIdx].id, roster[_p2CharIdx].id);
                }
            }
        }

        public void HandleMainMenuInput(bool up, bool down, bool confirm)
        {
            if (up || down)
            {
                _audio?.PlayUiClick();
                SetMainMenuHighlight((_mainMenuIndex + (down ? 1 : -1) + 2) % 2);
            }
            if (confirm)
            {
                _audio?.PlayUiConfirm();
                if (_mainMenuIndex == 0) OnPlaySelected?.Invoke();
                else OnSettingsSelected?.Invoke();
            }
        }

        void SetMainMenuHighlight(int idx)
        {
            _mainMenuIndex = idx;
            for (int i = 0; i < _mainMenuBgs.Count; i++)
            {
                _mainMenuBgs[i].color = i == idx
                    ? new Color(FighterPalette.AccentBlue.r * 0.25f + FighterPalette.PanelSlate.r * 0.75f,
                                FighterPalette.AccentBlue.g * 0.25f + FighterPalette.PanelSlate.g * 0.75f,
                                FighterPalette.AccentBlue.b * 0.25f + FighterPalette.PanelSlate.b * 0.75f, 1f)
                    : FighterPalette.PanelSlate;
            }
        }

        public void HandleModeInput(bool left, bool right, bool confirm, bool back)
        {
            if (back) { _audio?.PlayUiClick(); OnBackRequested?.Invoke(); return; }
            if (left || right)
            {
                _audio?.PlayUiClick();
                SetModeHighlight((_modeIndex + (right ? 1 : -1) + 2) % 2);
            }
            if (confirm)
            {
                _audio?.PlayUiConfirm();
                OnModeChosen?.Invoke(_modeIndex == 0 ? MatchMode.VsPlayer : MatchMode.VsCpu);
            }
        }

        void SetModeHighlight(int idx)
        {
            _modeIndex = idx;
            for (int i = 0; i < _modeCardBorders.Count; i++)
                _modeCardBorders[i].color = i == idx ? FighterPalette.AccentBlue : FighterPalette.PanelBorder;
        }

        public void HandleStageInput(bool left, bool right, bool confirm, bool back)
        {
            if (back) { _audio?.PlayUiClick(); OnBackRequested?.Invoke(); return; }
            int count = StageCatalog.All.Count;
            if (left || right)
            {
                _audio?.PlayUiClick();
                SetStageHighlight((_stageIndex + (right ? 1 : -1) + count) % count);
            }
            if (confirm)
            {
                _audio?.PlayUiConfirm();
                OnStageChosen?.Invoke(StageCatalog.All[_stageIndex].id);
            }
        }

        void SetStageHighlight(int idx)
        {
            _stageIndex = idx;
            for (int i = 0; i < _stageCardBorders.Count; i++)
                _stageCardBorders[i].color = i == idx ? FighterPalette.AccentGold : FighterPalette.PanelBorder;
        }

        public void HandleCharacterSelectInput(
            int p1DeltaX, int p1DeltaY, bool p1Confirm,
            int p2DeltaX, int p2DeltaY, bool p2Confirm, bool back)
        {
            if (_p1CpuPickTimer > 0f) return;
            if (back) { _audio?.PlayUiClick(); OnBackRequested?.Invoke(); return; }

            int count = FighterCatalog.All.Count;

            if (!_p1Locked)
            {
                int step = p1DeltaX + p1DeltaY * CharCols;
                if (step != 0)
                {
                    _audio?.PlayUiClick();
                    int next = (_p1CharIdx + step + count) % count;
                    if (_currentMode == MatchMode.VsPlayer && next == _p2CharIdx)
                        next = (next + (p1DeltaX != 0 ? p1DeltaX : 1) + count) % count;
                    if (next != _p2CharIdx || _currentMode == MatchMode.VsCpu)
                        _p1CharIdx = next;
                    RefreshCharacterCursors();
                }
                if (p1Confirm)
                {
                    LockP1();
                }
            }

            if (_currentMode == MatchMode.VsPlayer && !_p2Locked)
            {
                int step = p2DeltaX + p2DeltaY * CharCols;
                if (step != 0)
                {
                    _audio?.PlayUiClick();
                    int next = (_p2CharIdx + step + count) % count;
                    if (next == _p1CharIdx)
                        next = (next + (p2DeltaX != 0 ? p2DeltaX : 1) + count) % count;
                    if (next != _p1CharIdx)
                        _p2CharIdx = next;
                    RefreshCharacterCursors();
                }
                if (p2Confirm)
                {
                    _p2Locked = true;
                    _audio?.PlayUiConfirm();
                    RefreshCharacterCursors();
                    if (_p1Locked && _p2Locked)
                    {
                        var roster = FighterCatalog.All;
                        OnCharactersConfirmed?.Invoke(roster[_p1CharIdx].id, roster[_p2CharIdx].id);
                    }
                }
            }
        }

        void ClickCharacterCard(int idx)
        {
            if (_p1CpuPickTimer > 0f || _p1Locked) return;
            _p1CharIdx = idx;
            RefreshCharacterCursors();
            LockP1();
        }

        void LockP1()
        {
            _p1Locked = true;
            _audio?.PlayUiConfirm();
            RefreshCharacterCursors();

            if (_currentMode == MatchMode.VsCpu)
            {
                int count = FighterCatalog.All.Count;
                _p2CharIdx = (_p1CharIdx + 1) % count;
                _p2CursorBadge.gameObject.SetActive(true);
                _p2CursorLabel.text = "CPU";
                RefreshCharacterCursors();
                _p1CpuPickTimer = 0.45f;
            }
            else if (_p1Locked && _p2Locked)
            {
                var roster = FighterCatalog.All;
                OnCharactersConfirmed?.Invoke(roster[_p1CharIdx].id, roster[_p2CharIdx].id);
            }
        }

        void RefreshCharacterCursors()
        {
            int count = FighterCatalog.All.Count;
            for (int i = 0; i < _charCardBorders.Count; i++)
            {
                if (i == _p1CharIdx) _charCardBorders[i].color = _p1Locked ? FighterPalette.AccentGold : FighterPalette.AccentBlue;
                else if (_p2CursorBadge.gameObject.activeSelf && i == _p2CharIdx) _charCardBorders[i].color = _p2Locked ? FighterPalette.AccentGold : FighterPalette.AccentRed;
                else _charCardBorders[i].color = FighterPalette.PanelBorder;
            }

            Vector2 p1Pos = GetCharCardPos(_p1CharIdx, count);
            _p1CursorBadge.anchoredPosition = new Vector2(p1Pos.x - 45f, p1Pos.y + CharCardH * 0.5f + 12f);

            Vector2 p2Pos = GetCharCardPos(_p2CharIdx, count);
            _p2CursorBadge.anchoredPosition = new Vector2(p2Pos.x + 45f, p2Pos.y + CharCardH * 0.5f + 12f);
        }

        public bool IsSettingsOpen => _settingsRoot != null && _settingsRoot.gameObject.activeSelf;
    }
}
