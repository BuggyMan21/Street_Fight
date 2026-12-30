using System;
using System.Collections.Generic;
using UnityEngine;

namespace VibeFighter
{
    public enum AttackKind
    {
        LightHigh,
        HeavyLow,
        Special
    }

    public enum MatchMode
    {
        VsPlayer,
        VsCpu
    }

    [Serializable]
    public struct RectPx
    {
        public float x;
        public float y;
        public float width;
        public float height;

        public RectPx(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }

        public bool IsValid => width > 0f && height > 0f;
    }

    [Serializable]
    public class AttackSpanSpec
    {
        public int[] frames;
        public RectPx bounds;
    }

    [Serializable]
    public class ActionSpec
    {
        public string action;
        public string label;
        public int frames;
        public float frameRate;
        public bool loop;
        public RectPx defaultVisual;
        public RectPx guard;
        public List<AttackSpanSpec> attackSpans = new List<AttackSpanSpec>();

        public RectPx? GetAttackForFrame(int frameIndex)
        {
            for (int i = 0; i < attackSpans.Count; i++)
            {
                var span = attackSpans[i];
                if (span.frames == null) continue;
                for (int j = 0; j < span.frames.Length; j++)
                {
                    if (span.frames[j] == frameIndex)
                        return span.bounds;
                }
            }
            return null;
        }

        public bool HasAttackFrameAfter(int frameIndex)
        {
            for (int i = 0; i < attackSpans.Count; i++)
            {
                var span = attackSpans[i];
                if (span.frames == null) continue;
                for (int j = 0; j < span.frames.Length; j++)
                {
                    if (span.frames[j] > frameIndex)
                        return true;
                }
            }
            return false;
        }

        public RectPx GetCollisionBox()
        {
            float w = Mathf.Min(58f, Mathf.Max(34f, Mathf.Round(defaultVisual.width * 0.46f)));
            float h = Mathf.Max(74f, Mathf.Round(defaultVisual.height * 0.82f));
            return new RectPx(Mathf.Round(128f - w * 0.5f), Mathf.Round(230f - h), w, h);
        }

        public RectPx GetHurtBox()
        {
            return new RectPx(
                Mathf.Max(0f, defaultVisual.x - 4f),
                Mathf.Max(0f, defaultVisual.y + 2f),
                Mathf.Min(256f, defaultVisual.width + 8f),
                Mathf.Min(256f, defaultVisual.height)
            );
        }
    }

    [Serializable]
    public class FighterStats
    {
        public float walkSpeed = 230f;
        public float airDrift = 190f;
        public float jumpVelocity = 980f;
        public float gravity = 2300f;
        public float scale = 1.4f;
    }

    [Serializable]
    public class FighterCombat
    {
        public float maxHealth = 100f;
        public float highDamage = 7f;
        public float highKnockback = 180f;
        public float highHitstunMs = 280f;
        public float lowDamage = 12f;
        public float lowKnockback = 340f;
        public float lowHitstunMs = 440f;
        public float specialDamage = 6f;
        public float specialKnockback = 150f;
        public float specialHitstunMs = 240f;

        public void GetAttackData(AttackKind kind, out float damage, out float knockback, out float hitstunSec)
        {
            switch (kind)
            {
                case AttackKind.LightHigh:
                    damage = highDamage;
                    knockback = highKnockback;
                    hitstunSec = highHitstunMs / 1000f;
                    break;
                case AttackKind.Special:
                    damage = specialDamage;
                    knockback = specialKnockback;
                    hitstunSec = specialHitstunMs / 1000f;
                    break;
                default:
                    damage = lowDamage;
                    knockback = lowKnockback;
                    hitstunSec = lowHitstunMs / 1000f;
                    break;
            }
        }
    }

    public class FighterSpec
    {
        public string id;
        public string label;
        public string archetype;
        public string specialName;
        public bool reverseWalkAnim;
        public FighterStats stats;
        public FighterCombat combat;
        public Dictionary<string, ActionSpec> actions = new Dictionary<string, ActionSpec>();
    }

    public static class FighterCatalog
    {
        public const float FrameSize = 256f;
        public const float PixelsPerUnit = 100f;
        public const float ShadowFootOffsetPx = 24f;

        private static readonly List<FighterSpec> s_fighters = BuildRoster();

        public static IReadOnlyList<FighterSpec> All => s_fighters;

        public static FighterSpec Get(string id)
        {
            for (int i = 0; i < s_fighters.Count; i++)
            {
                if (s_fighters[i].id == id) return s_fighters[i];
            }
            return s_fighters[0];
        }

        private static RectPx R(float x, float y, float w, float h) => new RectPx(x, y, w, h);

        private static ActionSpec Act(string action, string label, int frames, float fps, bool loop, RectPx visual,
            RectPx? guard = null, params (int[] frames, RectPx bounds)[] spans)
        {
            var spec = new ActionSpec
            {
                action = action,
                label = label,
                frames = frames,
                frameRate = fps,
                loop = loop,
                defaultVisual = visual,
                guard = guard ?? default
            };
            if (spans != null)
            {
                for (int i = 0; i < spans.Length; i++)
                {
                    spec.attackSpans.Add(new AttackSpanSpec { frames = spans[i].frames, bounds = spans[i].bounds });
                }
            }
            return spec;
        }

        private static List<FighterSpec> BuildRoster()
        {
            var red = new FighterSpec
            {
                id = "red-brawler",
                label = "Red Brawler",
                archetype = "All-Rounder Striker",
                specialName = "Cyclone Uppercut",
                reverseWalkAnim = true,
                stats = new FighterStats { walkSpeed = 230f, airDrift = 190f, jumpVelocity = 980f, gravity = 2300f, scale = 1.4f },
                combat = new FighterCombat
                {
                    maxHealth = 100f,
                    highDamage = 7f, highKnockback = 180f, highHitstunMs = 280f,
                    lowDamage = 12f, lowKnockback = 340f, lowHitstunMs = 440f,
                    specialDamage = 7f, specialKnockback = 170f, specialHitstunMs = 240f
                }
            };
            AddCommonActions(red);
            red.actions["heavy"] = Act("heavy-kick", "Heavy Kick", 10, 12f, false, R(48, 28, 152, 204), null,
                (new[] { 4, 5, 6 }, R(10, 96, 100, 58)));
            red.actions["special-charge"] = Act("special-charge", "Special Charge", 5, 14f, false, R(64, 80, 128, 150));
            red.actions["special"] = Act("special", "Cyclone Uppercut", 12, 16f, false, R(36, 20, 184, 212), null,
                (new[] { 4, 5 }, R(20, 80, 112, 110)),
                (new[] { 7, 8 }, R(20, 48, 112, 120)),
                (new[] { 10 }, R(20, 22, 112, 130)));

            var green = new FighterSpec
            {
                id = "green-boxer",
                label = "Green Boxer",
                archetype = "Speed & Rushdown",
                specialName = "Rush Combo",
                reverseWalkAnim = true,
                stats = new FighterStats { walkSpeed = 250f, airDrift = 190f, jumpVelocity = 1000f, gravity = 2300f, scale = 1.4f },
                combat = new FighterCombat
                {
                    maxHealth = 100f,
                    highDamage = 9f, highKnockback = 220f, highHitstunMs = 280f,
                    lowDamage = 10f, lowKnockback = 300f, lowHitstunMs = 440f,
                    specialDamage = 6f, specialKnockback = 150f, specialHitstunMs = 240f
                }
            };
            AddCommonActions(green);
            green.actions["heavy"] = Act("heavy-punch", "Heavy Punch", 8, 12f, false, R(52, 28, 148, 204), null,
                (new[] { 3, 4, 5 }, R(14, 80, 92, 52)));
            // Green Boxer reuses crouch for charge and heavy-punch for Rush Combo flurry per greenBoxer.ts
            green.actions["special-charge"] = Act("crouch", "Special Charge", 5, 14f, false, R(72, 104, 112, 126));
            green.actions["special"] = Act("heavy-punch", "Rush Combo", 8, 16f, false, R(44, 28, 168, 204), null,
                (new[] { 1, 2 }, R(10, 74, 110, 78)),
                (new[] { 3, 4 }, R(10, 74, 110, 78)),
                (new[] { 5, 6 }, R(10, 74, 110, 78)));

            var jitsu = new FighterSpec
            {
                id = "jiujitsu-fighter",
                label = "Jiu-Jitsu Fighter",
                archetype = "Heavy Grappler & Sweeps",
                specialName = "Spinarooni",
                reverseWalkAnim = true,
                stats = new FighterStats { walkSpeed = 240f, airDrift = 210f, jumpVelocity = 1040f, gravity = 2300f, scale = 1.6f },
                combat = new FighterCombat
                {
                    maxHealth = 110f,
                    highDamage = 6f, highKnockback = 180f, highHitstunMs = 280f,
                    lowDamage = 14f, lowKnockback = 380f, lowHitstunMs = 480f,
                    specialDamage = 5f, specialKnockback = 150f, specialHitstunMs = 220f
                }
            };
            AddCommonActions(jitsu);
            jitsu.actions["heavy"] = Act("heavy-kick", "Heavy Kick", 10, 12f, false, R(48, 28, 152, 204), null,
                (new[] { 4, 5, 6 }, R(10, 96, 100, 58)));
            jitsu.actions["special-charge"] = Act("special-charge", "Special Charge", 5, 14f, false, R(56, 96, 144, 134));
            jitsu.actions["special"] = Act("special", "Spinarooni", 12, 16f, false, R(28, 70, 200, 162), null,
                (new[] { 2 }, R(0, 128, 150, 92)),
                (new[] { 4 }, R(0, 128, 150, 92)),
                (new[] { 6 }, R(0, 128, 150, 92)),
                (new[] { 8 }, R(0, 128, 150, 92)));

            var ryu = BuildClassicFighter("crane-monk", "Ryu", "Shotokan Karate", "Hadouken",
                    new FighterStats { walkSpeed = 240f, airDrift = 195f, jumpVelocity = 990f, gravity = 2300f, scale = 1.38f },
                    new FighterCombat { maxHealth = 105f, highDamage = 8f, highKnockback = 195f, highHitstunMs = 280f, lowDamage = 13f, lowKnockback = 350f, lowHitstunMs = 450f, specialDamage = 9f, specialKnockback = 220f, specialHitstunMs = 280f },
                    5, 5, 5, 3, 8, 6, 3, 5, 5, 7, 3, 7, 7, "heavy-kick", R(6, 74, 112, 68), R(4, 80, 148, 82));
            ryu.actions["light"].attackSpans[0] = new AttackSpanSpec { frames = new[] { 2, 3 }, bounds = R(6, 78, 96, 46) };
            ryu.actions["heavy"].attackSpans[0] = new AttackSpanSpec { frames = new[] { 3, 4, 5 }, bounds = R(6, 74, 112, 68) };
            ryu.actions["special"].attackSpans.Clear();
            ryu.actions["special"].attackSpans.Add(new AttackSpanSpec { frames = new[] { 4, 5, 6 }, bounds = R(4, 80, 148, 82) });
            ryu.actions["idle"].defaultVisual = R(69, 41, 118, 187);

            var chunLi = BuildClassicFighter("crimson-striker", "Chun-Li", "Kung Fu Master", "Spinning Kick",
                    new FighterStats { walkSpeed = 265f, airDrift = 220f, jumpVelocity = 1040f, gravity = 2300f, scale = 1.38f },
                    new FighterCombat { maxHealth = 98f, highDamage = 8f, highKnockback = 195f, highHitstunMs = 280f, lowDamage = 12f, lowKnockback = 330f, lowHitstunMs = 440f, specialDamage = 7f, specialKnockback = 180f, specialHitstunMs = 250f },
                    5, 5, 5, 3, 7, 5, 3, 5, 5, 7, 3, 8, 7, "heavy-kick", R(6, 68, 108, 76), R(4, 72, 134, 96));
            chunLi.actions["light"].attackSpans[0] = new AttackSpanSpec { frames = new[] { 2, 3 }, bounds = R(8, 82, 92, 46) };
            chunLi.actions["heavy"].attackSpans[0] = new AttackSpanSpec { frames = new[] { 2, 3, 4 }, bounds = R(6, 68, 108, 76) };
            chunLi.actions["special"].attackSpans.Clear();
            chunLi.actions["special"].attackSpans.Add(new AttackSpanSpec { frames = new[] { 2, 3 }, bounds = R(4, 72, 134, 96) });
            chunLi.actions["special"].attackSpans.Add(new AttackSpanSpec { frames = new[] { 4, 5, 6 }, bounds = R(4, 72, 134, 96) });
            chunLi.actions["idle"].defaultVisual = R(78, 45, 100, 183);

            return new List<FighterSpec>
            {
                red, jitsu, green,
                BuildClassicFighter("dragon-striker", "Dragon Striker", "Mishima Karate", "Dragon Flurry",
                    new FighterStats { walkSpeed = 245f, airDrift = 200f, jumpVelocity = 990f, gravity = 2300f, scale = 1.4f },
                    new FighterCombat { maxHealth = 105f, highDamage = 8f, highKnockback = 200f, highHitstunMs = 280f, lowDamage = 13f, lowKnockback = 350f, lowHitstunMs = 450f, specialDamage = 7f, specialKnockback = 180f, specialHitstunMs = 250f },
                    4, 4, 4, 2, 4, 2, 2, 2, 5, 5, 3, 9, 4, "heavy-kick", R(14, 72, 92, 52), R(10, 48, 120, 120)),
                BuildClassicFighter("retsu", "Retsu", "Arcade Shaolin", "Temple Hurricane",
                    new FighterStats { walkSpeed = 225f, airDrift = 185f, jumpVelocity = 960f, gravity = 2300f, scale = 1.4f },
                    new FighterCombat { maxHealth = 110f, highDamage = 8f, highKnockback = 190f, highHitstunMs = 290f, lowDamage = 14f, lowKnockback = 360f, lowHitstunMs = 460f, specialDamage = 7f, specialKnockback = 175f, specialHitstunMs = 250f },
                    6, 4, 4, 2, 4, 3, 2, 2, 5, 5, 3, 7, 4, "heavy-kick", R(12, 64, 98, 62), R(10, 50, 125, 115)),
                BuildClassicFighter("psylocke", "Psylocke", "Psi-Blade Ninja", "Psi-Blade Barrage",
                    new FighterStats { walkSpeed = 265f, airDrift = 225f, jumpVelocity = 1050f, gravity = 2300f, scale = 1.4f },
                    new FighterCombat { maxHealth = 95f, highDamage = 7f, highKnockback = 170f, highHitstunMs = 270f, lowDamage = 11f, lowKnockback = 310f, lowHitstunMs = 420f, specialDamage = 6f, specialKnockback = 160f, specialHitstunMs = 240f },
                    4, 6, 6, 2, 5, 2, 2, 3, 5, 5, 3, 8, 4, "heavy-kick", R(12, 80, 96, 56), R(4, 72, 140, 74)),
                ryu,
                chunLi
            };
        }

        private static FighterSpec BuildClassicFighter(
            string id, string label, string archetype, string specialName,
            FighterStats stats, FighterCombat combat,
            int idleF, int walkFwdF, int walkBwdF, int crouchF, int jumpF,
            int blockHiF, int blockLoF, int hitF, int lightF, int heavyF,
            int specChargeF, int specF, int koF,
            string heavyAction, RectPx heavyBounds, RectPx specialBounds)
        {
            var f = new FighterSpec
            {
                id = id,
                label = label,
                archetype = archetype,
                specialName = specialName,
                reverseWalkAnim = false,
                stats = stats,
                combat = combat
            };
            f.actions["idle"] = Act("idle", "Idle", idleF, 8f, true, R(74, 34, 108, 198));
            f.actions["walk-forward"] = Act("walk-forward", "Walk Forward", walkFwdF, 9f, true, R(70, 34, 116, 198));
            f.actions["walk-backward"] = Act("walk-backward", "Walk Backward", walkBwdF, 9f, true, R(70, 34, 116, 198));
            f.actions["crouch"] = Act("crouch", "Crouch", crouchF, 10f, false, R(72, 100, 112, 132));
            f.actions["jump"] = Act("jump", "Jump", jumpF, 10f, false, R(68, 22, 120, 204));
            f.actions["block-high"] = Act("block-high", "Block High", blockHiF, 10f, false, R(74, 34, 108, 198), R(56, 44, 144, 120));
            f.actions["block-low"] = Act("block-low", "Block Low", blockLoF, 10f, false, R(72, 100, 112, 132), R(56, 106, 144, 124));
            f.actions["hit-high"] = Act("hit-high", "Hit High", hitF, 12f, false, R(70, 34, 116, 198));
            f.actions["light"] = Act("light-punch", "Light Punch", lightF, 14f, false, R(58, 34, 136, 198), null,
                (new[] { 1, 2 }, R(14, 78, 92, 50)));
            f.actions["heavy"] = Act(heavyAction, "Heavy Strike", heavyF, 12f, false, R(48, 34, 152, 198), null,
                (new[] { 1, 2 }, heavyBounds));
            f.actions["special-charge"] = Act("special-charge", "Special Charge", specChargeF, 12f, false, R(64, 48, 128, 184));
            f.actions["special"] = Act("special", specialName, specF, 14f, false, R(32, 30, 192, 202), null,
                (new[] { 2 }, specialBounds),
                (new[] { 4 }, specialBounds),
                (new[] { 6 }, specialBounds));
            f.actions["knockdown"] = Act("knockdown", "Knockdown", koF, 10f, false, R(36, 140, 184, 92));
            return f;
        }

        private static void AddCommonActions(FighterSpec f)
        {
            f.actions["idle"] = Act("idle", "Idle", 12, 8f, true, R(76, 28, 104, 204));
            f.actions["walk-forward"] = Act("walk-forward", "Walk Forward", 8, 8f, true, R(72, 28, 112, 204));
            f.actions["walk-backward"] = Act("walk-backward", "Walk Backward", 8, 8f, true, R(72, 28, 112, 204));
            f.actions["crouch"] = Act("crouch", "Crouch", 5, 10f, false, R(72, 104, 112, 126));
            f.actions["jump"] = Act("jump", "Jump", 8, 10f, false, R(70, 16, 116, 206));
            f.actions["block-high"] = Act("block-high", "Block High", 4, 10f, false, R(76, 28, 104, 204), R(60, 44, 136, 116));
            f.actions["block-low"] = Act("block-low", "Block Low", 4, 10f, false, R(72, 104, 112, 126), R(60, 110, 136, 120));
            f.actions["hit-high"] = Act("hit-high", "Hit High", 6, 12f, false, R(72, 28, 112, 204));
            f.actions["light"] = Act("light-punch", "Light Punch", 6, 14f, false, R(60, 28, 128, 204), null,
                (new[] { 2, 3 }, R(18, 84, 84, 46)));
            f.actions["knockdown"] = Act("knockdown", "Knockdown", 10, 10f, false, R(40, 150, 176, 80));
        }
    }
}
