using System;
using UnityEngine;

namespace VibeFighter
{
    public struct FighterInputState
    {
        public bool left;
        public bool right;
        public bool crouch;
        public bool block;
        public bool jump;
        public bool light;
        public bool heavy;
        public bool special;

        public bool IsActing => left || right || jump || light || heavy || special;
    }

    public struct ActiveAttackInfo
    {
        public Rect worldRect;
        public AttackKind kind;
        public float damage;
        public float knockback;
        public float hitstunSec;
        public int signature;
        public bool finisher;
    }

    public class FighterController : MonoBehaviour
    {
        private const float KnockbackFriction = 7.20f;
        private const float BlockstunSeconds = 0.14f;
        private const float MeterMax = 100f;
        private const float MeterGainHit = 12f;
        private const float MeterGainTake = 7f;
        private const float MeterGainBlock = 4f;
        private const float SuperFreezeSeconds = 0.36f;

        private FighterSpec _spec;
        private GameAssetRegistry _registry;
        private AudioManager _audio;
        private VfxManager _vfx;
        private Action<FighterController> _onSpecialStart;

        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _shadowRenderer;

        private float _posX;
        private float _posY;
        private float _groundY;
        private float _minX;
        private float _maxX;
        private float _velocityY;
        private int _facing = 1; // +1 right, -1 left
        private bool _grounded = true;
        private bool _locked;
        private bool _frozen = true;
        private bool _defeated;

        private string _currentStateKey = "";
        private Sprite[] _currentFrames;
        private ActionSpec _currentActionSpec;
        private float _animTimer;
        private int _frameIndex;
        private bool _animReverse;
        private bool _animLoop;

        private float _health;
        private float _meter;
        private float _hitstunTimer;
        private bool _stunIsBlock;
        private bool _stunBlockLow;
        private float _knockbackVel;
        private int _attackId;
        private bool _attackConnected = true;
        private bool _attackActiveLast;

        private float _flashTimer;
        private Color _flashColor = Color.white;
        private float _superFreezeTimer;
        private float _squashTimer;
        private float _breathPhase;
        private bool _inSpecialCharge;
        private bool _waitingSuperFreeze;

        public string CharacterId => _spec != null ? _spec.id : "red-brawler";
        public string Label => _spec != null ? _spec.label : "Fighter";
        public float PosX => _posX;
        public float PosY => _posY;
        public int Facing => _facing;
        public float Health01 => _spec != null && _spec.combat.maxHealth > 0f ? Mathf.Clamp01(_health / _spec.combat.maxHealth) : 0f;
        public float Meter01 => Mathf.Clamp01(_meter / MeterMax);
        public bool IsDefeated => _defeated;
        public bool IsInHitstun => _hitstunTimer > 0f && !_stunIsBlock;
        public bool IsMeterReady => _meter >= MeterMax && _spec != null && _spec.actions.ContainsKey("special");
        public bool IsLocked => _locked;
        public bool IsAttacking => _locked && CurrentAttackKind().HasValue;

        public void Init(
            FighterSpec spec,
            GameAssetRegistry registry,
            AudioManager audio,
            VfxManager vfx,
            float startX,
            float groundY,
            int facing,
            float minX,
            float maxX,
            int baseSortingOrder,
            Action<FighterController> onSpecialStart)
        {
            _spec = spec;
            _registry = registry;
            _audio = audio;
            _vfx = vfx;
            _groundY = groundY;
            _minX = minX;
            _maxX = maxX;
            _facing = facing >= 0 ? 1 : -1;
            _posX = Mathf.Clamp(startX, minX, maxX);
            _posY = groundY;
            _onSpecialStart = onSpecialStart;

            if (_spriteRenderer == null)
            {
                _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }
            _spriteRenderer.sortingOrder = baseSortingOrder;

            if (_shadowRenderer == null)
            {
                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(transform, false);
                _shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
                _shadowRenderer.sprite = CreateShadowSprite();
                _shadowRenderer.color = new Color(0.01f, 0.02f, 0.09f, 0.38f);
            }
            _shadowRenderer.sortingOrder = baseSortingOrder - 1;

            ApplyVisualScale();
            ResetForRound(startX, facing);
        }

        static Sprite s_shadowSprite;
        static Sprite CreateShadowSprite()
        {
            if (s_shadowSprite != null) return s_shadowSprite;
            const int w = 64, h = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var cols = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float ny = (y + 0.5f) / h * 2f - 1f;
                    float d = nx * nx + ny * ny;
                    float a = d <= 1f ? Mathf.Clamp01(1f - d) * 0.9f : 0f;
                    cols[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            s_shadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return s_shadowSprite;
        }

        void ApplyVisualScale()
        {
            float s = _spec.stats.scale;
            transform.localScale = Vector3.one;
            _spriteRenderer.transform.localScale = Vector3.one * s;
            if (_shadowRenderer != null)
            {
                _shadowRenderer.transform.localScale = new Vector3(1.7f * s, 1.0f * s, 1f);
            }
            UpdatePositions();
        }

        public void SetSortingBase(int baseOrder)
        {
            if (_spriteRenderer != null) _spriteRenderer.sortingOrder = baseOrder;
            if (_shadowRenderer != null) _shadowRenderer.sortingOrder = baseOrder - 1;
        }

        public void SetFrozen(bool frozen) => _frozen = frozen;

        public void SetHorizontalBounds(float minX, float maxX)
        {
            _minX = minX;
            _maxX = Mathf.Max(minX, maxX);
            _posX = Mathf.Clamp(_posX, _minX, _maxX);
            UpdatePositions();
        }

        public void PushHorizontal(float deltaX)
        {
            _posX = Mathf.Clamp(_posX + deltaX, _minX, _maxX);
            UpdatePositions();
        }

        public void FaceToward(float targetX)
        {
            if (_locked || _defeated) return;
            float delta = targetX - _posX;
            if (Mathf.Abs(delta) < 0.12f) return;
            int desired = delta >= 0f ? 1 : -1;
            if (desired != _facing)
            {
                _facing = desired;
                if (_spriteRenderer != null) _spriteRenderer.flipX = (_facing == 1);
            }
        }

        public void ResetForRound(float startX, int facing)
        {
            _posX = Mathf.Clamp(startX, _minX, _maxX);
            _posY = _groundY;
            _facing = facing >= 0 ? 1 : -1;
            _health = _spec.combat.maxHealth;
            _velocityY = 0f;
            _grounded = true;
            _locked = false;
            _defeated = false;
            _frozen = true;
            _hitstunTimer = 0f;
            _stunIsBlock = false;
            _stunBlockLow = false;
            _knockbackVel = 0f;
            _attackConnected = true;
            _attackActiveLast = false;
            _meter = 0f;
            _inSpecialCharge = false;
            _waitingSuperFreeze = false;
            _superFreezeTimer = 0f;
            _flashTimer = 0f;
            _squashTimer = 0f;
            _breathPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            _currentStateKey = "";
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.white;
                _spriteRenderer.flipX = (_facing == 1);
                _spriteRenderer.transform.localRotation = Quaternion.identity;
            }
            PlayState("idle", true, false);
            UpdatePositions();
        }

        public void FillMeter() => _meter = MeterMax;

        public void GainMeter(float amount)
        {
            if (_defeated) return;
            _meter = Mathf.Clamp(_meter + amount, 0f, MeterMax);
        }

        public void RegisterOffense(bool blocked, bool isSpecial)
        {
            if (isSpecial) return;
            GainMeter(blocked ? MeterGainBlock : MeterGainHit);
        }

        public void RegisterDefense(bool blocked)
        {
            GainMeter(blocked ? MeterGainBlock : MeterGainTake);
        }

        public void Tick(float dt, FighterInputState input)
        {
            _breathPhase += dt * 3.2f;
            if (_squashTimer > 0f) _squashTimer = Mathf.Max(0f, _squashTimer - dt);

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_spriteRenderer != null)
                {
                    if (_flashTimer <= 0f)
                    {
                        _spriteRenderer.color = Color.white;
                    }
                    else
                    {
                        float t = 1f - Mathf.Clamp01(_flashTimer / 0.11f);
                        _spriteRenderer.color = Color.Lerp(_flashColor, Color.white, Ease.OutQuad(t));
                    }
                }
            }

            if (_waitingSuperFreeze)
            {
                _superFreezeTimer -= Time.unscaledDeltaTime;
                if (_superFreezeTimer <= 0f)
                {
                    _waitingSuperFreeze = false;
                    if (!_defeated) ExecuteSpecial();
                }
                return;
            }

            AdvanceAnimation(dt);

            if (_defeated)
            {
                PlayState("knockdown", false, false);
                ApplyKnockback(dt);
                UpdatePositions();
                return;
            }

            if (_frozen)
            {
                PlayState("idle", true, false);
                UpdatePositions();
                return;
            }

            if (_hitstunTimer > 0f)
            {
                _hitstunTimer = Mathf.Max(0f, _hitstunTimer - dt);
                ApplyKnockback(dt);
                string stunState = _stunIsBlock
                    ? (_stunBlockLow ? "block-low" : "block-high")
                    : "hit-high";
                PlayState(stunState, false, false);
                UpdatePositions();
                if (_hitstunTimer <= 0f)
                {
                    _currentStateKey = "";
                }
                return;
            }

            if (!_grounded)
            {
                UpdateAirborne(dt, input);
            }
            else if (!_locked)
            {
                UpdateGrounded(dt, input);
            }

            UpdateAttackWindow();
            UpdatePositions();
        }

        void UpdateAirborne(float dt, FighterInputState input)
        {
            float grav = _spec.stats.gravity / FighterCatalog.PixelsPerUnit;
            _velocityY -= grav * dt;
            float nextY = _posY + _velocityY * dt;

            float driftDir = (input.right ? 1f : 0f) - (input.left ? 1f : 0f);
            if (Mathf.Abs(driftDir) > 0.01f)
            {
                float driftSpeed = _spec.stats.airDrift / FighterCatalog.PixelsPerUnit;
                _posX = Mathf.Clamp(_posX + driftDir * driftSpeed * dt, _minX, _maxX);
            }

            if (nextY <= _groundY)
            {
                nextY = _groundY;
                _velocityY = 0f;
                _grounded = true;
                _squashTimer = 0.11f;
                _currentStateKey = "";
                if (_vfx != null) _vfx.SpawnLandingPuff(_posX, _groundY);
            }
            _posY = nextY;
        }

        void UpdateGrounded(float dt, FighterInputState input)
        {
            if (input.special && IsMeterReady)
            {
                StartSpecial();
                return;
            }
            if (input.jump)
            {
                StartJump();
                return;
            }
            if (input.light)
            {
                StartOneShot("light");
                _audio?.PlaySwing(false);
                return;
            }
            if (input.heavy)
            {
                StartOneShot("heavy");
                _audio?.PlaySwing(true);
                return;
            }
            if (input.block)
            {
                PlayState(input.crouch ? "block-low" : "block-high", false, false);
                return;
            }
            if (input.crouch)
            {
                PlayState("crouch", false, false);
                return;
            }

            float dir = (input.right ? 1f : 0f) - (input.left ? 1f : 0f);
            if (Mathf.Abs(dir) > 0.01f)
            {
                float walkSpeed = _spec.stats.walkSpeed / FighterCatalog.PixelsPerUnit;
                _posX = Mathf.Clamp(_posX + dir * walkSpeed * dt, _minX, _maxX);
                bool movingForward = (dir > 0f && _facing == 1) || (dir < 0f && _facing == -1);
                if (movingForward)
                {
                    PlayState("walk-forward", true, false);
                }
                else if (_spec.reverseWalkAnim)
                {
                    PlayState("walk-forward", true, true);
                }
                else
                {
                    PlayState("walk-backward", true, false);
                }
                return;
            }

            PlayState("idle", true, false);
        }

        void StartJump()
        {
            _grounded = false;
            _velocityY = Mathf.Abs(_spec.stats.jumpVelocity) / FighterCatalog.PixelsPerUnit;
            PlayState("jump", false, false, forceRestart: true);
            _audio?.PlayJump();
            _vfx?.SpawnLandingPuff(_posX, _groundY);
        }

        void StartOneShot(string stateKey)
        {
            _locked = true;
            _attackId++;
            _attackConnected = false;
            _attackActiveLast = false;
            PlayState(stateKey, false, false, forceRestart: true);
        }

        void StartSpecial()
        {
            _locked = true;
            _meter = 0f;
            _attackConnected = true;
            _attackActiveLast = false;
            _inSpecialCharge = true;
            _waitingSuperFreeze = false;

            _onSpecialStart?.Invoke(this);
            _audio?.PlaySpecialCharge();
            _vfx?.SpawnChargeAura(_posX, _posY + 1.15f * _spec.stats.scale, true);
            PlayState("special-charge", false, false, forceRestart: true);
        }

        void ExecuteSpecial()
        {
            _inSpecialCharge = false;
            _attackId++;
            _attackConnected = false;
            _attackActiveLast = false;
            _audio?.PlaySwing(true);
            PlayState("special", false, false, forceRestart: true);
        }

        void PlayState(string stateKey, bool loop, bool reverse, bool forceRestart = false)
        {
            if (!forceRestart && _currentStateKey == stateKey && _animReverse == reverse)
                return;

            if (!_spec.actions.TryGetValue(stateKey, out var actionSpec))
                actionSpec = _spec.actions["idle"];

            var frames = _registry.GetActionFrames(_spec.id, actionSpec.action);
            if (frames == null || frames.Length == 0) return;

            _currentStateKey = stateKey;
            _currentActionSpec = actionSpec;
            _currentFrames = frames;
            _animLoop = loop;
            _animReverse = reverse;
            _animTimer = 0f;
            _frameIndex = reverse ? frames.Length - 1 : 0;
            _spriteRenderer.sprite = frames[_frameIndex];
        }

        void AdvanceAnimation(float dt)
        {
            if (_currentFrames == null || _currentFrames.Length == 0 || _currentActionSpec == null) return;
            float frameDuration = 1f / Mathf.Max(1f, _currentActionSpec.frameRate);
            _animTimer += dt;
            if (_animTimer < frameDuration) return;

            while (_animTimer >= frameDuration)
            {
                _animTimer -= frameDuration;
                if (_animReverse)
                {
                    if (_frameIndex > 0) _frameIndex--;
                    else if (_animLoop) _frameIndex = _currentFrames.Length - 1;
                    else OnAnimationComplete();
                }
                else
                {
                    if (_frameIndex < _currentFrames.Length - 1) _frameIndex++;
                    else if (_animLoop) _frameIndex = 0;
                    else OnAnimationComplete();
                }
            }

            if (_frameIndex >= 0 && _frameIndex < _currentFrames.Length)
            {
                _spriteRenderer.sprite = _currentFrames[_frameIndex];
            }
        }

        void OnAnimationComplete()
        {
            if (_inSpecialCharge)
            {
                _inSpecialCharge = false;
                _waitingSuperFreeze = true;
                _superFreezeTimer = SuperFreezeSeconds;
                return;
            }

            if (_locked && !_defeated)
            {
                _locked = false;
                _currentStateKey = "";
                if (_grounded) PlayState("idle", true, false);
            }
        }

        AttackKind? CurrentAttackKind()
        {
            if (!_locked) return null;
            if (_currentStateKey == "light") return AttackKind.LightHigh;
            if (_currentStateKey == "heavy") return AttackKind.HeavyLow;
            if (_currentStateKey == "special") return AttackKind.Special;
            return null;
        }

        void UpdateAttackWindow()
        {
            bool active = false;
            var kind = CurrentAttackKind();
            if (kind.HasValue && _currentActionSpec != null)
            {
                active = _currentActionSpec.GetAttackForFrame(_frameIndex).HasValue;
            }
            if (active && !_attackActiveLast)
            {
                _attackConnected = false;
            }
            _attackActiveLast = active;
        }

        public ActiveAttackInfo? GetActiveAttack()
        {
            if (_attackConnected || _defeated || _currentActionSpec == null) return null;
            var kind = CurrentAttackKind();
            if (!kind.HasValue) return null;

            var attackPx = _currentActionSpec.GetAttackForFrame(_frameIndex);
            if (!attackPx.HasValue) return null;

            _spec.combat.GetAttackData(kind.Value, out float dmg, out float kb, out float stunSec);
            bool finisher = kind.Value == AttackKind.Special && !_currentActionSpec.HasAttackFrameAfter(_frameIndex);

            return new ActiveAttackInfo
            {
                worldRect = FrameRectToWorld(attackPx.Value),
                kind = kind.Value,
                damage = dmg,
                knockback = kb,
                hitstunSec = stunSec,
                signature = _attackId,
                finisher = finisher
            };
        }

        public void MarkAttackConnected() => _attackConnected = true;

        public Rect? GetHurtRect()
        {
            if (_currentActionSpec == null) return null;
            return FrameRectToWorld(_currentActionSpec.GetHurtBox());
        }

        public Rect? GetGuardRect()
        {
            if (_defeated || _currentActionSpec == null) return null;
            if (!_currentActionSpec.guard.IsValid) return null;
            return FrameRectToWorld(_currentActionSpec.guard);
        }

        public Rect GetPushRect()
        {
            if (_currentActionSpec == null)
                return new Rect(_posX - 0.35f, _posY, 0.7f, 2.0f);
            return FrameRectToWorld(_currentActionSpec.GetCollisionBox());
        }

        public void ApplyHit(float damage, float knockbackPx, float hitstunSec, int attackerFacing, bool blocked)
        {
            if (_defeated) return;
            float kbUnits = knockbackPx / FighterCatalog.PixelsPerUnit;

            if (blocked)
            {
                _knockbackVel = attackerFacing * kbUnits * 0.35f;
                _hitstunTimer = Mathf.Max(_hitstunTimer, BlockstunSeconds);
                _stunIsBlock = true;
                _stunBlockLow = _currentStateKey == "block-low";
                _locked = false;
                _inSpecialCharge = false;
                _waitingSuperFreeze = false;
                FlashHit(true);
                return;
            }

            _health = Mathf.Max(0f, _health - damage);
            _knockbackVel = attackerFacing * kbUnits;
            _inSpecialCharge = false;
            _waitingSuperFreeze = false;
            FlashHit(false);

            if (_health <= 0f)
            {
                _defeated = true;
                _locked = true;
                _grounded = true;
                _posY = _groundY;
                _stunIsBlock = false;
                _hitstunTimer = 0f;
                _currentStateKey = "";
                PlayState("knockdown", false, false, forceRestart: true);
                return;
            }

            _stunIsBlock = false;
            _locked = false;
            _hitstunTimer = hitstunSec;
            _squashTimer = 0.08f;
            _currentStateKey = "";
            PlayState("hit-high", false, false, forceRestart: true);
        }

        public void FlashHit(bool blocked)
        {
            if (_spriteRenderer == null) return;
            _flashColor = blocked ? FighterPalette.BlockTint : FighterPalette.HitTint;
            _spriteRenderer.color = _flashColor;
            _flashTimer = 0.11f;
        }

        void ApplyKnockback(float dt)
        {
            if (Mathf.Approximately(_knockbackVel, 0f)) return;
            _posX = Mathf.Clamp(_posX + _knockbackVel * dt, _minX, _maxX);
            float decay = KnockbackFriction * dt;
            _knockbackVel = _knockbackVel > 0f
                ? Mathf.Max(0f, _knockbackVel - decay)
                : Mathf.Min(0f, _knockbackVel + decay);
        }

        Rect FrameRectToWorld(RectPx r)
        {
            float unitPerPx = _spec.stats.scale / FighterCatalog.PixelsPerUnit;
            float localX = (_facing == 1) ? (FighterCatalog.FrameSize - (r.x + r.width)) : r.x;
            float xMin = _posX + (localX - 128f) * unitPerPx;
            float yMin = _posY + (255f - (r.y + r.height)) * unitPerPx;
            return new Rect(xMin, yMin, r.width * unitPerPx, r.height * unitPerPx);
        }

        void UpdatePositions()
        {
            transform.position = new Vector3(_posX, _posY, 0f);
            if (_spriteRenderer != null)
            {
                float baseScale = _spec.stats.scale;
                float sx = baseScale;
                float sy = baseScale;

                if (_squashTimer > 0f)
                {
                    float t = 1f - (_squashTimer / 0.11f);
                    float ease = Ease.OutCubic(t);
                    sx *= Mathf.Lerp(1.13f, 1f, ease);
                    sy *= Mathf.Lerp(0.85f, 1f, ease);
                }
                else if (_grounded && !_locked && !_defeated && _currentStateKey == "idle")
                {
                    float b = Mathf.Sin(_breathPhase);
                    sx *= 1f - 0.008f * b;
                    sy *= 1f + 0.016f * b;
                }

                _spriteRenderer.transform.localScale = new Vector3(sx, sy, 1f);

                float lean = 0f;
                if (!_defeated)
                {
                    if (_hitstunTimer > 0f && !_stunIsBlock) lean = _facing * 5.5f;
                    else if (_locked && (_currentStateKey == "heavy" || _currentStateKey == "special")) lean = -_facing * 3.5f;
                }
                _spriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, lean);
            }

            if (_shadowRenderer != null)
            {
                float lift = Mathf.Clamp01((_posY - _groundY) / 2.2f);
                float footOffset = (FighterCatalog.ShadowFootOffsetPx / FighterCatalog.PixelsPerUnit) * _spec.stats.scale;
                _shadowRenderer.transform.position = new Vector3(_posX, _groundY + footOffset * 0.35f, 0f);
                float s = _spec.stats.scale * (1f - lift * 0.45f);
                _shadowRenderer.transform.localScale = new Vector3(1.7f * s, 1.0f * s, 1f);
                var c = _shadowRenderer.color;
                c.a = 0.36f - lift * 0.2f;
                _shadowRenderer.color = c;
            }
        }
    }
}
