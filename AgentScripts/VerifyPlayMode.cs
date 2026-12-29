using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class VerifyPlayMode
{
    public static string CheckTitleAndUi()
    {
        var flow = Object.FindAnyObjectByType<VibeFighter.GameFlowController>();
        if (flow == null) return "ERR: GameFlowController not found";

        Canvas.ForceUpdateCanvases();
        var esAll = Object.FindObjectsByType<EventSystem>();
        bool hasInputSysUi = esAll.Length == 1 && esAll[0].GetComponent<InputSystemUIInputModule>() != null;

        var rects = new List<string>();
        foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Exclude))
        {
            var r = g.rectTransform.rect;
            if (r.width <= 0f || r.height <= 0f)
                rects.Add($"{g.name}({r.width}x{r.height})");
        }

        var audio = Object.FindAnyObjectByType<VibeFighter.AudioManager>();
        var musicSrc = audio != null ? audio.GetComponentInChildren<AudioSource>() : null;

        return $"state={flow.CurrentState}, esCount={esAll.Length}, inputSysUi={hasInputSysUi}, zeroRects={rects.Count}, musicPlaying={(musicSrc != null && musicSrc.isPlaying)}";
    }

    public static string GoToCharacterSelect()
    {
        var menus = Object.FindAnyObjectByType<VibeFighter.MenuScreensView>();
        if (menus == null) return "ERR: missing menus";
        menus.ShowCharacterSelect(VibeFighter.MatchMode.VsCpu);
        return "CharacterSelect shown";
    }

    public static string StartMatchAndAttack()
    {
        var flow = Object.FindAnyObjectByType<VibeFighter.GameFlowController>();
        if (flow == null) return "ERR: missing flow";
        flow.StartMatchDirect(VibeFighter.MatchMode.VsCpu, "rooftop-twilight", "dragon-striker", "psylocke");
        return $"Match started: state={flow.CurrentState}, round={flow.RoundNumber}, p1={flow.P1?.CharacterId}, p2={flow.P2?.CharacterId}";
    }

    public static string StartClassicMatch2()
    {
        var flow = Object.FindAnyObjectByType<VibeFighter.GameFlowController>();
        if (flow == null) return "ERR: missing flow";
        flow.StartMatchDirect(VibeFighter.MatchMode.VsPlayer, "rooftop-sunset", "crane-monk", "crimson-striker");
        return $"Match2 started: state={flow.CurrentState}, p1={flow.P1?.CharacterId}, p2={flow.P2?.CharacterId}";
    }

    public static string TriggerCombatAndSpark()
    {
        var flow = Object.FindAnyObjectByType<VibeFighter.GameFlowController>();
        if (flow == null || flow.P1 == null || flow.P2 == null) return "ERR: fighters missing";

        flow.P1.PushHorizontal(1.2f);
        flow.P2.PushHorizontal(-1.2f);
        flow.P2.ApplyHit(25f, 180f, 0.35f, 1, false);
        flow.P1.FillMeter();

        var vfx = Object.FindAnyObjectByType<VibeFighter.VfxManager>();
        if (vfx != null) vfx.SpawnHitSpark(new Vector2(flow.P2.PosX - 0.3f, flow.P2.PosY + 1.4f), false, true, true);

        return $"Combat checked: p1HP={flow.P1.Health01:F2}, p2HP={flow.P2.Health01:F2}, p1Meter={flow.P1.Meter01:F2}, sparks={vfx?.ActiveSparkCount}";
    }

    public static string TriggerSuperCutIn()
    {
        var cutIn = Object.FindAnyObjectByType<VibeFighter.SuperCutInView>(FindObjectsInactive.Include);
        if (cutIn == null) return "ERR: missing cutIn";
        cutIn.Play(VibeFighter.FighterCatalog.Get("red-brawler"), true);
        return "SuperCutIn triggered";
    }

    public static string VerifyKoAndRematch()
    {
        var flow = Object.FindAnyObjectByType<VibeFighter.GameFlowController>();
        if (flow == null || flow.P2 == null) return "ERR: missing flow/P2";
        flow.P2.ApplyHit(999f, 200f, 0.5f, 1, false);
        return $"KO applied: p2Defeated={flow.P2.IsDefeated}, p1Wins={flow.P1Wins}, roundPhase={flow.CurrentRoundPhase}";
    }

    public static string VerifyRematchReset()
    {
        var flow = Object.FindAnyObjectByType<VibeFighter.GameFlowController>();
        if (flow == null) return "ERR: missing flow";
        var preState = flow.CurrentState;
        flow.Rematch();
        return $"Rematch from {preState}: state={flow.CurrentState}, round={flow.RoundNumber}, p1Wins={flow.P1Wins}, p2Wins={flow.P2Wins}, p1HP={flow.P1?.Health01:F2}, p2HP={flow.P2?.Health01:F2}";
    }

    public static string VerifyPaletteAndRenderers()
    {
        int defaultMatHits = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>())
        {
            if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Default-Material"))
                defaultMatHits++;
        }

        int nullSpriteFilled = 0;
        foreach (var img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include))
        {
            if (img.type == Image.Type.Filled && img.sprite == null)
                nullSpriteFilled++;
        }

        return $"defaultMatHits={defaultMatHits}, nullSpriteFilled={nullSpriteFilled}, frame={Time.frameCount}";
    }
}
