using System;
using System.Collections.Generic;
using UnityEngine;

namespace VibeFighter
{
    [CreateAssetMenu(fileName = "GameAssetRegistry", menuName = "VibeFighter/Game Asset Registry")]
    public class GameAssetRegistry : ScriptableObject
    {
        [Serializable]
        public class ActionSpriteSet
        {
            public string action;
            public Sprite[] frames;
        }

        [Serializable]
        public class FighterSpriteBundle
        {
            public string fighterId;
            public Sprite portrait;
            public Sprite anchor;
            public List<ActionSpriteSet> actions = new List<ActionSpriteSet>();
        }

        [Serializable]
        public class NamedSprite
        {
            public string name;
            public Sprite sprite;
        }

        [Header("Fighters")]
        public List<FighterSpriteBundle> fighters = new List<FighterSpriteBundle>();

        [Header("Stages")]
        public Sprite rooftopTwilightBg;
        public Sprite rooftopSunsetBg;
        public List<NamedSprite> stageProps = new List<NamedSprite>();

        [Header("UI Atlas & Cards")]
        public List<NamedSprite> uiSprites = new List<NamedSprite>();
        public Sprite mode1v1Card;
        public Sprite mode1vCpuCard;
        public Sprite whiteSquareSprite;

        [Header("Audio")]
        public AudioClip uiConfirmOriginal;
        public AudioClip uiClick;
        public AudioClip jump;
        public AudioClip lightSwing;
        public AudioClip heavySwing;
        public AudioClip hitLight;
        public AudioClip hitHeavy;
        public AudioClip block;
        public AudioClip specialCharge;
        public AudioClip ko;
        public AudioClip roundStart;
        public AudioClip victory;
        public AudioClip bgmRooftop;

        public FighterSpriteBundle GetFighterBundle(string fighterId)
        {
            for (int i = 0; i < fighters.Count; i++)
            {
                if (fighters[i].fighterId == fighterId) return fighters[i];
            }
            return fighters.Count > 0 ? fighters[0] : null;
        }

        public Sprite[] GetActionFrames(string fighterId, string actionName)
        {
            var bundle = GetFighterBundle(fighterId);
            if (bundle == null) return Array.Empty<Sprite>();
            for (int i = 0; i < bundle.actions.Count; i++)
            {
                if (bundle.actions[i].action == actionName) return bundle.actions[i].frames;
            }
            return bundle.actions.Count > 0 ? bundle.actions[0].frames : Array.Empty<Sprite>();
        }

        public Sprite GetUiSprite(string frameName)
        {
            for (int i = 0; i < uiSprites.Count; i++)
            {
                if (uiSprites[i].name == frameName) return uiSprites[i].sprite;
            }
            return null;
        }

        public Sprite GetStageProp(string frameName)
        {
            for (int i = 0; i < stageProps.Count; i++)
            {
                if (stageProps[i].name == frameName) return stageProps[i].sprite;
            }
            return null;
        }

        public Sprite GetStageBackground(string stageId)
        {
            return stageId == "rooftop-sunset" ? rooftopSunsetBg : rooftopTwilightBg;
        }
    }
}
