using System.Collections.Generic;
using UnityEngine;

namespace VibeFighter
{
    public class StageController : MonoBehaviour
    {
        private class AnimatedProp
        {
            public SpriteRenderer renderer;
            public Sprite[] frames;
            public float fps;
            public float timer;
            public int index;
        }

        private GameAssetRegistry _registry;
        private SpriteRenderer _bgRenderer;
        private readonly List<GameObject> _propObjects = new List<GameObject>();
        private readonly List<AnimatedProp> _animatedProps = new List<AnimatedProp>();

        public float WorldWidth { get; private set; } = 14.4f;
        public float WorldHeight { get; private set; } = 7.2f;
        public float GroundY { get; private set; } = -2.30f;

        public void Initialize(GameAssetRegistry registry, float orthoSize)
        {
            _registry = registry;
            WorldHeight = orthoSize * 2f;
            // Phaser GROUND_FRACTION = 0.82 from top => 0.18 from bottom => -orthoSize + 0.18 * WorldHeight
            GroundY = -orthoSize + WorldHeight * 0.18f;

            if (_bgRenderer == null)
            {
                var bgGo = new GameObject("StageBackdrop");
                bgGo.transform.SetParent(transform, false);
                _bgRenderer = bgGo.AddComponent<SpriteRenderer>();
                _bgRenderer.sortingOrder = 0;
            }
        }

        public void LoadStage(string stageId)
        {
            ClearProps();
            if (_registry == null) return;

            var bg = _registry.GetStageBackground(stageId);
            if (bg == null) return;

            _bgRenderer.sprite = bg;
            float spriteW = bg.bounds.size.x;
            float spriteH = bg.bounds.size.y;
            float scale = WorldHeight / Mathf.Max(0.01f, spriteH);
            WorldWidth = spriteW * scale;

            _bgRenderer.transform.localScale = new Vector3(scale, scale, 1f);
            // Anchor left edge at x = 0, centered vertically at y = 0
            _bgRenderer.transform.position = new Vector3(WorldWidth * 0.5f, 0f, 0f);

            if (stageId == "rooftop-twilight")
            {
                SpawnTwilightProps();
            }
        }

        void Update()
        {
            for (int i = 0; i < _animatedProps.Count; i++)
            {
                var p = _animatedProps[i];
                if (p.frames == null || p.frames.Length == 0) continue;
                p.timer += Time.deltaTime;
                float dur = 1f / Mathf.Max(1f, p.fps);
                if (p.timer >= dur)
                {
                    p.timer -= dur;
                    p.index = (p.index + 1) % p.frames.Length;
                    p.renderer.sprite = p.frames[p.index];
                }
            }
        }

        void SpawnTwilightProps()
        {
            // Keep the painted rooftop backdrop clean and add subtle animated atmospheric steam rising from the right AC unit.
            PlaceAnimProp(new[] { "steam-puff-1", "steam-puff-2", "steam-puff-3", "steam-puff-4" }, 5f, 13.55f, GroundY + 1.02f, 0.72f, 2);
        }

        void PlaceStaticProp(string spriteName, float x, float y, float scale, int sortingOrder)
        {
            var sp = _registry.GetStageProp(spriteName);
            if (sp == null) return;
            var go = new GameObject($"Prop_{spriteName}");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortingOrder;
            sr.color = new Color(0.88f, 0.90f, 0.98f, 0.92f);
            _propObjects.Add(go);
        }

        void PlaceAnimProp(string[] frameNames, float fps, float x, float y, float scale, int sortingOrder)
        {
            var frames = new List<Sprite>();
            for (int i = 0; i < frameNames.Length; i++)
            {
                var sp = _registry.GetStageProp(frameNames[i]);
                if (sp != null) frames.Add(sp);
            }
            if (frames.Count == 0) return;

            var go = new GameObject($"AnimProp_{frameNames[0]}");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = sortingOrder;
            sr.color = Color.white;
            _propObjects.Add(go);
            _animatedProps.Add(new AnimatedProp
            {
                renderer = sr,
                frames = frames.ToArray(),
                fps = fps
            });
        }

        void ClearProps()
        {
            for (int i = 0; i < _propObjects.Count; i++)
            {
                if (_propObjects[i] != null) Destroy(_propObjects[i]);
            }
            _propObjects.Clear();
            _animatedProps.Clear();
        }
    }
}
