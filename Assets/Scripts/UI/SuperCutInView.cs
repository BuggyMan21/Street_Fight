using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VibeFighter
{
    public class SuperCutInView : MonoBehaviour
    {
        private GameAssetRegistry _registry;
        private RectTransform _root;
        private Image _lightbox;
        private Image _accentWash;
        private Image _portrait;
        private RectTransform _portraitRt;
        private TextMeshProUGUI _caption;
        private RectTransform _captionRt;
        private RectTransform _topBar;
        private RectTransform _bottomBar;
        private Image _flash;
        private RectTransform[] _streaks;
        private Coroutine _activeCoroutine;

        public void Build(RectTransform canvasRoot, GameAssetRegistry registry)
        {
            _registry = registry;
            _root = GetComponent<RectTransform>();
            if (_root == null) _root = gameObject.AddComponent<RectTransform>();
            _root.SetParent(canvasRoot, false);
            UiBuilder.StretchFull(_root);

            _lightbox = UiBuilder.CreateImage("Lightbox", _root, _registry.whiteSquareSprite,
                new Color(FighterPalette.BackdropDim.r, FighterPalette.BackdropDim.g, FighterPalette.BackdropDim.b, 0f), false);
            UiBuilder.StretchFull(_lightbox.rectTransform);

            _accentWash = UiBuilder.CreateImage("AccentWash", _root, _registry.whiteSquareSprite,
                new Color(FighterPalette.SuperGold.r, FighterPalette.SuperGold.g, FighterPalette.SuperGold.b, 0f), false);
            UiBuilder.StretchFull(_accentWash.rectTransform);

            _streaks = new RectTransform[10];
            for (int i = 0; i < _streaks.Length; i++)
            {
                var st = UiBuilder.CreateImage($"Streak_{i}", _root, _registry.whiteSquareSprite,
                    new Color(FighterPalette.SuperGold.r, FighterPalette.SuperGold.g, FighterPalette.SuperGold.b, 0.55f), false);
                st.rectTransform.sizeDelta = new Vector2(Random.Range(750f, 1450f), Random.Range(6f, 18f));
                st.rectTransform.rotation = Quaternion.Euler(0f, 0f, -7f);
                _streaks[i] = st.rectTransform;
            }

            _portrait = UiBuilder.CreateImage("CutInPortrait", _root, _registry.whiteSquareSprite, Color.white, false);
            _portrait.preserveAspect = true;
            _portraitRt = _portrait.rectTransform;
            _portraitRt.sizeDelta = new Vector2(980f, 980f);

            _caption = UiBuilder.CreateText("CutInCaption", _root, "", 56f, FighterPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold, true);
            _captionRt = _caption.rectTransform;
            _captionRt.sizeDelta = new Vector2(900f, 140f);

            _topBar = UiBuilder.CreateImage("LetterboxTop", _root, _registry.whiteSquareSprite, Color.black, false).rectTransform;
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.sizeDelta = new Vector2(0f, 120f);

            _bottomBar = UiBuilder.CreateImage("LetterboxBottom", _root, _registry.whiteSquareSprite, Color.black, false).rectTransform;
            _bottomBar.anchorMin = new Vector2(0f, 0f);
            _bottomBar.anchorMax = new Vector2(1f, 0f);
            _bottomBar.pivot = new Vector2(0.5f, 0f);
            _bottomBar.sizeDelta = new Vector2(0f, 120f);

            _flash = UiBuilder.CreateImage("Flash", _root, _registry.whiteSquareSprite, new Color(1f, 1f, 1f, 0f), false);
            UiBuilder.StretchFull(_flash.rectTransform);

            gameObject.SetActive(false);
        }

        public void Play(FighterSpec spec, bool fromLeft)
        {
            gameObject.SetActive(true);
            if (_activeCoroutine != null) StopCoroutine(_activeCoroutine);
            _activeCoroutine = StartCoroutine(PlayRoutine(spec, fromLeft));
        }

        IEnumerator PlayRoutine(FighterSpec spec, bool fromLeft)
        {
            Color accent = fromLeft ? FighterPalette.SuperGold : FighterPalette.SuperRed;
            _portrait.sprite = _registry.GetFighterBundle(spec.id)?.portrait;
            _portraitRt.localScale = new Vector3(fromLeft ? -1f : 1f, 1f, 1f);
            _caption.text = $"{spec.label.ToUpperInvariant()}\n<color=#FACC15>{spec.specialName.ToUpperInvariant()}</color>";

            float offX = fromLeft ? -1200f : 1200f;
            float restX = fromLeft ? -360f : 360f;
            float capOffX = fromLeft ? 1300f : -1300f;
            float capRestX = fromLeft ? 280f : -280f;

            for (int i = 0; i < _streaks.Length; i++)
            {
                float y = Mathf.Lerp(-340f, 340f, (float)i / (_streaks.Length - 1));
                _streaks[i].anchoredPosition = new Vector2(offX * 1.4f, y);
                _streaks[i].rotation = Quaternion.Euler(0f, 0f, fromLeft ? -6f : 6f);
                var img = _streaks[i].GetComponent<Image>();
                img.color = new Color(accent.r, accent.g, accent.b, 0.55f);
            }

            // Slide in (0.24s)
            yield return Ease.Tween(0.24f, p =>
            {
                _lightbox.color = new Color(FighterPalette.BackdropDim.r, FighterPalette.BackdropDim.g, FighterPalette.BackdropDim.b, 0.65f * p);
                _accentWash.color = new Color(accent.r, accent.g, accent.b, 0.22f * p);
                _portraitRt.anchoredPosition = new Vector2(Mathf.Lerp(offX, restX, p), 0f);
                _captionRt.anchoredPosition = new Vector2(Mathf.Lerp(capOffX, capRestX, p), 0f);
                _topBar.anchoredPosition = new Vector2(0f, Mathf.Lerp(120f, 0f, p));
                _bottomBar.anchoredPosition = new Vector2(0f, Mathf.Lerp(-120f, 0f, p));
                float flashAlpha = p > 0.7f ? Mathf.Sin((p - 0.7f) / 0.3f * Mathf.PI) * 0.55f : 0f;
                _flash.color = new Color(1f, 1f, 1f, flashAlpha);

                for (int i = 0; i < _streaks.Length; i++)
                {
                    float sx = Mathf.Lerp(offX * 1.3f, -offX * 1.3f, Mathf.Clamp01(p * 1.2f - i * 0.04f));
                    _streaks[i].anchoredPosition = new Vector2(sx, _streaks[i].anchoredPosition.y);
                }
            }, Ease.OutBack, unscaled: true);

            _flash.color = new Color(1f, 1f, 1f, 0f);

            // Hold (0.36s)
            yield return Ease.Delay(0.36f, true);

            // Slide out (0.22s)
            yield return Ease.Tween(0.22f, p =>
            {
                float inv = 1f - p;
                _lightbox.color = new Color(FighterPalette.BackdropDim.r, FighterPalette.BackdropDim.g, FighterPalette.BackdropDim.b, 0.65f * inv);
                _accentWash.color = new Color(accent.r, accent.g, accent.b, 0.22f * inv);
                _portraitRt.anchoredPosition = new Vector2(Mathf.Lerp(restX, offX, p), 0f);
                _captionRt.anchoredPosition = new Vector2(Mathf.Lerp(capRestX, capOffX, p), 0f);
                _topBar.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 120f, p));
                _bottomBar.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, -120f, p));
            }, Ease.InBack, unscaled: true);

            gameObject.SetActive(false);
            _activeCoroutine = null;
        }
    }
}
