using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

namespace VibeFighter
{
    public class VfxManager : MonoBehaviour
    {
        private GameAssetRegistry _registry;
        private ObjectPool<SpriteRenderer> _sparkPool;
        private ObjectPool<SpriteRenderer> _ringPool;
        private ParticleSystem _burstPs;
        private ParticleSystem _ambientMotesPs;
        private Sprite _ringSprite;
        private int _activeSparks;

        public int ActiveSparkCount => _activeSparks;

        public void Initialize(GameAssetRegistry registry)
        {
            _registry = registry;
            _ringSprite = CreateRingSprite();

            _sparkPool = new ObjectPool<SpriteRenderer>(
                createFunc: () =>
                {
                    var go = new GameObject("PooledHitSpark");
                    go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sortingOrder = 60;
                    go.SetActive(false);
                    return sr;
                },
                actionOnGet: sr =>
                {
                    _activeSparks++;
                    sr.gameObject.SetActive(true);
                },
                actionOnRelease: sr =>
                {
                    _activeSparks = Mathf.Max(0, _activeSparks - 1);
                    sr.gameObject.SetActive(false);
                },
                defaultCapacity: 12,
                maxSize: 32
            );

            _ringPool = new ObjectPool<SpriteRenderer>(
                createFunc: () =>
                {
                    var go = new GameObject("PooledRing");
                    go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _ringSprite;
                    sr.sortingOrder = 58;
                    go.SetActive(false);
                    return sr;
                },
                actionOnGet: sr => sr.gameObject.SetActive(true),
                actionOnRelease: sr => sr.gameObject.SetActive(false),
                defaultCapacity: 12,
                maxSize: 32
            );

            CreateBurstParticles();
            CreateAmbientMotes();
        }

        void CreateBurstParticles()
        {
            var go = new GameObject("HitBurstParticles");
            go.transform.SetParent(transform, false);
            _burstPs = go.AddComponent<ParticleSystem>();
            var main = _burstPs.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.gravityModifier = 0.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            var emission = _burstPs.emission;
            emission.enabled = false;

            var shape = _burstPs.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;

            var sizeOverLife = _burstPs.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0f)
            ));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = CreateSoftCircleTexture();
            psr.material = mat;
            psr.sortingOrder = 59;
        }

        void CreateAmbientMotes()
        {
            var go = new GameObject("RooftopAmbientMotes");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(7.2f, 0.2f, 0f);
            _ambientMotesPs = go.AddComponent<ParticleSystem>();

            var main = _ambientMotesPs.main;
            main.loop = true;
            main.startLifetime = 4.5f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new Color(FighterPalette.TextMuted.r, FighterPalette.TextMuted.g, FighterPalette.TextMuted.b, 0.22f);
            main.maxParticles = 24;

            var emission = _ambientMotesPs.emission;
            emission.rateOverTime = 5f;

            var shape = _ambientMotesPs.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 6.5f, 0.1f);

            var vel = _ambientMotesPs.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.22f, 0.22f);
            vel.y = new ParticleSystem.MinMaxCurve(0.08f, 0.08f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = CreateSoftCircleTexture();
            psr.material = mat;
            psr.sortingOrder = 4;
        }

        public void SpawnHitSpark(Vector2 worldPos, bool blocked, bool isSpecial, bool finisher)
        {
            Color tint = blocked ? FighterPalette.SuperBlue : (finisher ? FighterPalette.SuperGold : FighterPalette.SuperRed);
            string frameName = blocked ? "icon-hit-blue" : (finisher ? "icon-hit-gold" : "icon-hit-red");
            float scale = finisher ? 1.5f : (isSpecial ? 1.1f : 0.9f);

            if (_registry != null)
            {
                var sprite = _registry.GetUiSprite(frameName);
                if (sprite != null)
                {
                    var sr = _sparkPool.Get();
                    sr.sprite = sprite;
                    sr.color = Color.white;
                    sr.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f));
                    StartCoroutine(AnimateSpark(sr, scale));
                }
            }

            var ring = _ringPool.Get();
            ring.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            ring.color = new Color(tint.r, tint.g, tint.b, 0.7f);
            StartCoroutine(AnimateRing(ring, 0.35f * scale, 1.35f * scale, 0.24f));

            if (_burstPs != null)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = new Vector3(worldPos.x, worldPos.y, 0f),
                    startColor = tint
                };
                _burstPs.Emit(ep, finisher ? 16 : 9);
            }
        }

        public void SpawnChargeAura(float x, float y, bool isGold = true)
        {
            Color tint = isGold ? FighterPalette.SuperGold : FighterPalette.SuperBlue;
            StartCoroutine(ChargeAuraRoutine(x, y, tint));
        }

        public void SpawnLandingPuff(float x, float y)
        {
            if (_burstPs == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = new Vector3(x, y + 0.05f, 0f),
                startColor = new Color(FighterPalette.TextMuted.r, FighterPalette.TextMuted.g, FighterPalette.TextMuted.b, 0.55f),
                startSize = 0.09f
            };
            _burstPs.Emit(ep, 4);
        }

        IEnumerator ChargeAuraRoutine(float x, float y, Color tint)
        {
            for (int i = 0; i < 3; i++)
            {
                var ring = _ringPool.Get();
                ring.transform.position = new Vector3(x, y, 0f);
                ring.color = tint;
                StartCoroutine(AnimateRing(ring, 1.8f, 0.25f, 0.35f));
                yield return Ease.Delay(0.1f, true);
            }
        }

        IEnumerator AnimateSpark(SpriteRenderer sr, float peakScale)
        {
            yield return Ease.Tween(0.22f, p =>
            {
                float s = Mathf.Lerp(0.25f * peakScale, peakScale, p);
                sr.transform.localScale = new Vector3(s, s, 1f);
                sr.color = new Color(1f, 1f, 1f, 1f - p);
            }, Ease.OutCubic, unscaled: true);
            _sparkPool.Release(sr);
        }

        IEnumerator AnimateRing(SpriteRenderer sr, float startScale, float endScale, float duration)
        {
            Color baseCol = sr.color;
            yield return Ease.Tween(duration, p =>
            {
                float s = Mathf.Lerp(startScale, endScale, p);
                sr.transform.localScale = new Vector3(s, s, 1f);
                sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * (1f - p));
            }, Ease.OutCubic, unscaled: true);
            _ringPool.Release(sr);
        }

        static Texture2D s_softCircleTex;
        static Texture2D CreateSoftCircleTexture()
        {
            if (s_softCircleTex != null) return s_softCircleTex;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - r);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            s_softCircleTex = tex;
            return tex;
        }

        static Sprite CreateRingSprite()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = (r >= 0.72f && r <= 0.96f) ? 1f - Mathf.Abs(r - 0.84f) / 0.12f : 0f;
                    cols[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
