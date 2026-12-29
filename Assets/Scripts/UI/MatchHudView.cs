using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VibeFighter
{
    public class MatchHudView : MonoBehaviour
    {
        private const float PadX = 36f;
        private const float TopY = 24f;
        private const float PortraitSize = 132f;
        private const float HealthW = 660f;
        private const float HealthH = 124f;
        private const float NameW = 420f;
        private const float NameH = 44f;
        private const float TimerW = 136f;
        private const float TimerH = 132f;
        private const float PipH = 28f;
        private const float MeterW = 390f;
        private const float MeterH = 16f;

        private GameAssetRegistry _registry;
        private RectTransform _root;
        private RectTransform _hudSlideGroup;

        private Image _p1Portrait;
        private Image _p2Portrait;
        private TextMeshProUGUI _p1Name;
        private TextMeshProUGUI _p2Name;

        private Image _p1HealthFill;
        private Image _p2HealthFill;
        private float _p1DisplayedHealth = 1f;
        private float _p2DisplayedHealth = 1f;
        private float _p1TargetHealth = 1f;
        private float _p2TargetHealth = 1f;

        private Image _p1MeterFill;
        private Image _p2MeterFill;
        private TextMeshProUGUI _p1MeterLabel;
        private TextMeshProUGUI _p2MeterLabel;

        private Image[] _p1Pips;
        private Image[] _p2Pips;
        private TextMeshProUGUI _timerText;
        private TextMeshProUGUI _controlsLegend;
        private TextMeshProUGUI _bannerText;
        private RectTransform _bannerRt;
        private Image _bannerBacking;
        private TextMeshProUGUI _p1ComboText;
        private TextMeshProUGUI _p2ComboText;
        private float _p1ComboTimer;
        private float _p2ComboTimer;

        private Sprite _fillGreen;
        private Sprite _fillYellow;
        private Sprite _fillRed;
        private Sprite _pipEmpty;
        private Sprite _pipGold;
        private Coroutine _bannerCoroutine;
        private Coroutine _slideCoroutine;

        public void Build(RectTransform canvasRoot, GameAssetRegistry registry)
        {
            _registry = registry;
            _fillGreen = _registry.GetUiSprite("health-fill-green-left");
            _fillYellow = _registry.GetUiSprite("health-fill-yellow-left");
            _fillRed = _registry.GetUiSprite("health-fill-red-left");
            _pipEmpty = _registry.GetUiSprite("meter-pip-empty-1");
            _pipGold = _registry.GetUiSprite("meter-pip-gold-1");

            _root = GetComponent<RectTransform>();
            if (_root == null) _root = gameObject.AddComponent<RectTransform>();
            _root.SetParent(canvasRoot, false);
            UiBuilder.StretchFull(_root);

            _hudSlideGroup = UiBuilder.CreateRect("HudTopBar", _root);
            _hudSlideGroup.anchorMin = new Vector2(0f, 1f);
            _hudSlideGroup.anchorMax = new Vector2(1f, 1f);
            _hudSlideGroup.pivot = new Vector2(0.5f, 1f);
            _hudSlideGroup.sizeDelta = new Vector2(0f, 300f);
            _hudSlideGroup.anchoredPosition = Vector2.zero;

            BuildPlayerSide(true, out _p1Portrait, out _p1Name, out _p1HealthFill, out _p1MeterFill, out _p1MeterLabel, out _p1Pips);
            BuildPlayerSide(false, out _p2Portrait, out _p2Name, out _p2HealthFill, out _p2MeterFill, out _p2MeterLabel, out _p2Pips);
            BuildCenterTimer();
            BuildCenterBanner();
            BuildComboCallouts();
            BuildControlsLegend();

            gameObject.SetActive(false);
        }

        void BuildPlayerSide(
            bool isLeft,
            out Image portraitImg,
            out TextMeshProUGUI nameTmp,
            out Image healthFill,
            out Image meterFill,
            out TextMeshProUGUI meterLabel,
            out Image[] pips)
        {
            float dir = isLeft ? 1f : -1f;
            Vector2 corner = new Vector2(isLeft ? 0f : 1f, 1f);

            // Portrait Frame + Portrait Socket
            var pFrameSprite = _registry.GetUiSprite(isLeft ? "portrait-frame-gold-left" : "portrait-frame-blue-right");
            var pFrameRt = UiBuilder.CreateRect(isLeft ? "P1_PortraitFrame" : "P2_PortraitFrame", _hudSlideGroup);
            pFrameRt.anchorMin = corner;
            pFrameRt.anchorMax = corner;
            pFrameRt.pivot = corner;
            pFrameRt.sizeDelta = new Vector2(PortraitSize, PortraitSize);
            pFrameRt.anchoredPosition = new Vector2(dir * PadX, -TopY);

            portraitImg = UiBuilder.CreateImage("Portrait", pFrameRt, _registry.whiteSquareSprite, Color.white, false);
            portraitImg.preserveAspect = true;
            UiBuilder.StretchFull(portraitImg.rectTransform, 18f);
            // Portraits face west (left) natively: flip P1 to face right toward center
            portraitImg.rectTransform.localScale = new Vector3(isLeft ? -1f : 1f, 1f, 1f);

            var frameOverlay = UiBuilder.CreateImage("FrameOverlay", pFrameRt, pFrameSprite, Color.white, false);
            UiBuilder.StretchFull(frameOverlay.rectTransform);

            // Health Frame + Fill
            float healthOffsetX = PadX + PortraitSize + 10f;
            float healthTop = TopY + 8f;
            var hFrameSprite = _registry.GetUiSprite(isLeft ? "health-frame-left" : "health-frame-right");
            var hFrameRt = UiBuilder.CreateRect(isLeft ? "P1_HealthFrame" : "P2_HealthFrame", _hudSlideGroup);
            hFrameRt.anchorMin = corner;
            hFrameRt.anchorMax = corner;
            hFrameRt.pivot = corner;
            hFrameRt.sizeDelta = new Vector2(HealthW, HealthH);
            hFrameRt.anchoredPosition = new Vector2(dir * healthOffsetX, -healthTop);

            // Fill slot proportions from manifest: x=47/587, y=23/110, w=490/587, h=50/110
            float sx = HealthW / 587f;
            float sy = HealthH / 110f;
            float slotLeft = (isLeft ? 54f : 56f) * sx;
            float slotTop = 26f * sy;
            float slotW = 474f * sx;
            float slotH = 44f * sy;

            var fillBg = UiBuilder.CreateImage("HealthTrack", hFrameRt, _registry.whiteSquareSprite, FighterPalette.MeterTrack, false);
            fillBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            fillBg.rectTransform.anchorMax = new Vector2(0f, 1f);
            fillBg.rectTransform.pivot = new Vector2(0f, 1f);
            fillBg.rectTransform.anchoredPosition = new Vector2(slotLeft, -slotTop);
            fillBg.rectTransform.sizeDelta = new Vector2(slotW, slotH);

            healthFill = UiBuilder.CreateImage("HealthFill", hFrameRt, _fillGreen, Color.white, false);
            healthFill.rectTransform.anchorMin = new Vector2(0f, 1f);
            healthFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            healthFill.rectTransform.pivot = new Vector2(0f, 1f);
            healthFill.rectTransform.anchoredPosition = new Vector2(slotLeft, -slotTop);
            healthFill.rectTransform.sizeDelta = new Vector2(slotW, slotH);
            healthFill.type = Image.Type.Filled;
            healthFill.fillMethod = Image.FillMethod.Horizontal;
            healthFill.fillOrigin = isLeft ? (int)Image.OriginHorizontal.Left : (int)Image.OriginHorizontal.Right;
            healthFill.fillAmount = 1f;

            var hFrameOverlay = UiBuilder.CreateImage("FrameOverlay", hFrameRt, hFrameSprite, Color.white, false);
            UiBuilder.StretchFull(hFrameOverlay.rectTransform);

            // Nameplate
            float nameTop = healthTop + HealthH + 4f;
            var npSprite = _registry.GetUiSprite(isLeft ? "nameplate-gold-left" : "nameplate-gold-right");
            var npRt = UiBuilder.CreateRect(isLeft ? "P1_Nameplate" : "P2_Nameplate", _hudSlideGroup);
            npRt.anchorMin = corner;
            npRt.anchorMax = corner;
            npRt.pivot = corner;
            npRt.sizeDelta = new Vector2(NameW, NameH);
            npRt.anchoredPosition = new Vector2(dir * healthOffsetX, -nameTop);

            var npBg = UiBuilder.CreateImage("Bg", npRt, npSprite, Color.white, false);
            UiBuilder.StretchFull(npBg.rectTransform);

            nameTmp = UiBuilder.CreateText("Name", npRt, "FIGHTER", 20f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            UiBuilder.StretchFull(nameTmp.rectTransform, 14f);

            // Round Pips
            float pipsTop = nameTop + NameH + 8f;
            pips = new Image[2];
            float pipW = PipH * (86f / 57f);
            for (int i = 0; i < 2; i++)
            {
                var pipRt = UiBuilder.CreateRect(isLeft ? $"P1_Pip{i}" : $"P2_Pip{i}", _hudSlideGroup);
                pipRt.anchorMin = corner;
                pipRt.anchorMax = corner;
                pipRt.pivot = corner;
                pipRt.sizeDelta = new Vector2(pipW, PipH);
                pipRt.anchoredPosition = new Vector2(dir * (healthOffsetX + i * (pipW + 8f)), -pipsTop);
                pips[i] = pipRt.gameObject.AddComponent<Image>();
                pips[i].sprite = _pipEmpty;
                pips[i].raycastTarget = false;
            }

            // Special Meter
            float meterTop = pipsTop + PipH + 10f;
            var meterBg = UiBuilder.CreatePanel(isLeft ? "P1_MeterTrack" : "P2_MeterTrack", _hudSlideGroup,
                _registry.whiteSquareSprite, FighterPalette.MeterTrack, FighterPalette.PanelBorder, 1.5f, false);
            meterBg.rectTransform.anchorMin = corner;
            meterBg.rectTransform.anchorMax = corner;
            meterBg.rectTransform.pivot = corner;
            meterBg.rectTransform.sizeDelta = new Vector2(MeterW, MeterH);
            meterBg.rectTransform.anchoredPosition = new Vector2(dir * healthOffsetX, -meterTop);

            meterFill = UiBuilder.CreateImage("MeterFill", meterBg.rectTransform, _registry.whiteSquareSprite, FighterPalette.AccentBlue, false);
            UiBuilder.StretchFull(meterFill.rectTransform, 2f);
            meterFill.type = Image.Type.Filled;
            meterFill.fillMethod = Image.FillMethod.Horizontal;
            meterFill.fillOrigin = isLeft ? (int)Image.OriginHorizontal.Left : (int)Image.OriginHorizontal.Right;
            meterFill.fillAmount = 0f;

            meterLabel = UiBuilder.CreateText("MeterLabel", meterBg.rectTransform, "SUPER 0%", 14f, FighterPalette.TextMuted,
                isLeft ? TextAlignmentOptions.Left : TextAlignmentOptions.Right, FontStyles.Bold, true);
            meterLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            meterLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
            meterLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            meterLabel.rectTransform.sizeDelta = new Vector2(0f, 22f);
            meterLabel.rectTransform.anchoredPosition = new Vector2(0f, -4f);
        }

        void BuildCenterTimer()
        {
            var timerSprite = _registry.GetUiSprite("timer-frame");
            var rt = UiBuilder.CreateRect("TimerFrame", _hudSlideGroup);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(TimerW, TimerH);
            rt.anchoredPosition = new Vector2(0f, -TopY);

            var bg = UiBuilder.CreateImage("Bg", rt, timerSprite, Color.white, false);
            UiBuilder.StretchFull(bg.rectTransform);

            _timerText = UiBuilder.CreateText("TimerValue", rt, "60", 48f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            UiBuilder.StretchFull(_timerText.rectTransform, 10f);
        }

        void BuildCenterBanner()
        {
            _bannerRt = UiBuilder.CreateRect("RoundBanner", _root);
            _bannerRt.anchorMin = new Vector2(0.5f, 0.5f);
            _bannerRt.anchorMax = new Vector2(0.5f, 0.5f);
            _bannerRt.pivot = new Vector2(0.5f, 0.5f);
            _bannerRt.sizeDelta = new Vector2(720f, 130f);
            _bannerRt.anchoredPosition = new Vector2(0f, 40f);

            _bannerBacking = UiBuilder.CreatePanel("Backing", _bannerRt, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.78f),
                FighterPalette.AccentGold, 2f, false);
            UiBuilder.StretchFull(_bannerBacking.rectTransform);

            _bannerText = UiBuilder.CreateText("Text", _bannerRt, "", 72f, FighterPalette.AccentGold,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            UiBuilder.StretchFull(_bannerText.rectTransform, 12f);

            _bannerRt.gameObject.SetActive(false);
        }

        void BuildComboCallouts()
        {
            _p1ComboText = UiBuilder.CreateText("P1Combo", _root, "", 34f, FighterPalette.AccentGold,
                TextAlignmentOptions.Left, FontStyles.Bold, true);
            _p1ComboText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _p1ComboText.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _p1ComboText.rectTransform.pivot = new Vector2(0f, 0.5f);
            _p1ComboText.rectTransform.anchoredPosition = new Vector2(44f, 110f);
            _p1ComboText.rectTransform.sizeDelta = new Vector2(360f, 56f);
            _p1ComboText.gameObject.SetActive(false);

            _p2ComboText = UiBuilder.CreateText("P2Combo", _root, "", 34f, FighterPalette.AccentRed,
                TextAlignmentOptions.Right, FontStyles.Bold, true);
            _p2ComboText.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            _p2ComboText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _p2ComboText.rectTransform.pivot = new Vector2(1f, 0.5f);
            _p2ComboText.rectTransform.anchoredPosition = new Vector2(-44f, 110f);
            _p2ComboText.rectTransform.sizeDelta = new Vector2(360f, 56f);
            _p2ComboText.gameObject.SetActive(false);
        }

        public void ShowCombo(bool isP1, int hitCount)
        {
            if (hitCount < 2) return;
            var tmp = isP1 ? _p1ComboText : _p2ComboText;
            if (tmp == null) return;
            tmp.text = $"{hitCount} HIT COMBO!";
            tmp.gameObject.SetActive(true);
            tmp.rectTransform.localScale = new Vector3(1.22f, 1.22f, 1f);
            if (isP1) _p1ComboTimer = 1.2f;
            else _p2ComboTimer = 1.2f;
        }

        void BuildControlsLegend()
        {
            var bar = UiBuilder.CreatePanel("ControlsLegendBar", _root, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackgroundDeep.r, FighterPalette.BackgroundDeep.g, FighterPalette.BackgroundDeep.b, 0.76f),
                FighterPalette.PanelBorder, 1.5f, false);
            bar.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            bar.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.sizeDelta = new Vector2(1380f, 42f);
            bar.rectTransform.anchoredPosition = new Vector2(0f, 16f);

            _controlsLegend = UiBuilder.CreateText("LegendText", bar.rectTransform, "", 16f, FighterPalette.TextMuted,
                TextAlignmentOptions.Center, FontStyles.Normal, false);
            UiBuilder.StretchFull(_controlsLegend.rectTransform, 8f);
        }

        public void ShowForMatch(FighterSpec p1, FighterSpec p2, MatchMode mode)
        {
            gameObject.SetActive(true);
            _p1Portrait.sprite = _registry.GetFighterBundle(p1.id)?.portrait;
            _p2Portrait.sprite = _registry.GetFighterBundle(p2.id)?.portrait;
            _p1Name.text = $"P1  {p1.label.ToUpperInvariant()}";
            _p2Name.text = (mode == MatchMode.VsCpu ? "CPU  " : "P2  ") + p2.label.ToUpperInvariant();

            string p1Keys = "P1: A/D Move  W Jump  C Block  F Light  G Heavy  V Special";
            string p2Keys = mode == MatchMode.VsCpu
                ? "P2: CPU Opponent"
                : "P2: Arrows Move/Jump  / Block  , Light  . Heavy  L Special";
            _controlsLegend.text = $"{p1Keys}    |    {p2Keys}    |    Esc Pause";

            _p1DisplayedHealth = 0f;
            _p2DisplayedHealth = 0f;
            _p1TargetHealth = 1f;
            _p2TargetHealth = 1f;
            UpdateWins(0, 0);
            UpdateMeters(0f, 0f, p1.specialName, p2.specialName, mode);
            SlideIn();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void SlideIn()
        {
            if (_slideCoroutine != null) StopCoroutine(_slideCoroutine);
            _slideCoroutine = StartCoroutine(SlideInRoutine());
        }

        IEnumerator SlideInRoutine()
        {
            yield return Ease.Tween(0.75f, p =>
            {
                _hudSlideGroup.anchoredPosition = new Vector2(0f, Mathf.Lerp(260f, 0f, p));
            }, Ease.OutBack, unscaled: true);
        }

        public void SetTargets(float p1Health01, float p2Health01, float p1Meter01, float p2Meter01, int secondsRemaining,
            string p1SpecialName, string p2SpecialName, MatchMode mode)
        {
            _p1TargetHealth = Mathf.Clamp01(p1Health01);
            _p2TargetHealth = Mathf.Clamp01(p2Health01);
            UpdateMeters(p1Meter01, p2Meter01, p1SpecialName, p2SpecialName, mode);

            int sec = Mathf.Max(0, secondsRemaining);
            _timerText.text = sec.ToString();
            _timerText.color = sec <= 10 ? FighterPalette.AccentRed : FighterPalette.TextPrimary;
        }

        public void UpdateWins(int p1Wins, int p2Wins)
        {
            for (int i = 0; i < _p1Pips.Length; i++)
                _p1Pips[i].sprite = i < p1Wins ? _pipGold : _pipEmpty;
            for (int i = 0; i < _p2Pips.Length; i++)
                _p2Pips[i].sprite = i < p2Wins ? _pipGold : _pipEmpty;
        }

        public void ShowBanner(string text, Color color, float holdSeconds = 0.85f)
        {
            if (_bannerCoroutine != null) StopCoroutine(_bannerCoroutine);
            _bannerCoroutine = StartCoroutine(BannerRoutine(text, color, holdSeconds));
        }

        public void HideBanner()
        {
            if (_bannerCoroutine != null) StopCoroutine(_bannerCoroutine);
            _bannerRt.gameObject.SetActive(false);
        }

        IEnumerator BannerRoutine(string text, Color color, float holdSeconds)
        {
            _bannerRt.gameObject.SetActive(true);
            _bannerText.text = text;
            _bannerText.color = color;

            yield return Ease.Tween(0.24f, p =>
            {
                float s = Mathf.Lerp(0.55f, 1.0f, p);
                _bannerRt.localScale = new Vector3(s, s, 1f);
            }, Ease.OutBack, unscaled: true);

            if (holdSeconds > 0f)
            {
                yield return Ease.Delay(holdSeconds, true);
                yield return Ease.Tween(0.22f, p =>
                {
                    float s = Mathf.Lerp(1.0f, 0.85f, p);
                    _bannerRt.localScale = new Vector3(s, s, 1f);
                    var c = _bannerText.color;
                    c.a = 1f - p;
                    _bannerText.color = c;
                }, Ease.OutCubic, unscaled: true);
                _bannerRt.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (!gameObject.activeInHierarchy) return;

            float dt = Time.unscaledDeltaTime;
            _p1DisplayedHealth = Mathf.MoveTowards(_p1DisplayedHealth, _p1TargetHealth, dt * 2.8f);
            _p2DisplayedHealth = Mathf.MoveTowards(_p2DisplayedHealth, _p2TargetHealth, dt * 2.8f);

            ApplyHealthVisual(_p1HealthFill, _p1DisplayedHealth);
            ApplyHealthVisual(_p2HealthFill, _p2DisplayedHealth);

            UpdateComboBadge(_p1ComboText, ref _p1ComboTimer, dt);
            UpdateComboBadge(_p2ComboText, ref _p2ComboTimer, dt);
        }

        static void UpdateComboBadge(TextMeshProUGUI tmp, ref float timer, float dt)
        {
            if (tmp == null || !tmp.gameObject.activeSelf) return;
            timer -= dt;
            tmp.rectTransform.localScale = Vector3.Lerp(tmp.rectTransform.localScale, Vector3.one, dt * 14f);
            if (timer <= 0f) tmp.gameObject.SetActive(false);
        }

        void ApplyHealthVisual(Image fill, float frac)
        {
            if (fill == null) return;
            fill.fillAmount = frac;
            fill.sprite = frac > 0.5f ? _fillGreen : (frac > 0.25f ? _fillYellow : _fillRed);
            if (frac > 0f && frac <= 0.25f)
            {
                float blink = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f));
                fill.color = new Color(1f, 1f, 1f, blink);
            }
            else
            {
                fill.color = Color.white;
            }
        }

        void UpdateMeters(float p1Frac, float p2Frac, string p1Special, string p2Special, MatchMode mode)
        {
            p1Frac = Mathf.Clamp01(p1Frac);
            p2Frac = Mathf.Clamp01(p2Frac);
            _p1MeterFill.fillAmount = p1Frac;
            _p2MeterFill.fillAmount = p2Frac;

            bool p1Ready = p1Frac >= 1f;
            bool p2Ready = p2Frac >= 1f;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 10f);

            _p1MeterFill.color = p1Ready ? new Color(FighterPalette.AccentGold.r, FighterPalette.AccentGold.g, FighterPalette.AccentGold.b, pulse) : FighterPalette.AccentBlue;
            _p2MeterFill.color = p2Ready ? new Color(FighterPalette.AccentGold.r, FighterPalette.AccentGold.g, FighterPalette.AccentGold.b, pulse) : FighterPalette.AccentBlue;

            _p1MeterLabel.text = p1Ready ? $"READY [V]  {p1Special.ToUpperInvariant()}" : $"SUPER {Mathf.FloorToInt(p1Frac * 100f)}%";
            _p1MeterLabel.color = p1Ready ? FighterPalette.AccentGold : FighterPalette.TextMuted;

            string p2Key = mode == MatchMode.VsCpu ? "CPU" : "L";
            _p2MeterLabel.text = p2Ready ? $"READY [{p2Key}]  {p2Special.ToUpperInvariant()}" : $"SUPER {Mathf.FloorToInt(p2Frac * 100f)}%";
            _p2MeterLabel.color = p2Ready ? FighterPalette.AccentGold : FighterPalette.TextMuted;
        }
    }
}
