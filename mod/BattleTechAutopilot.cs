// Test autopilot, off unless BT_AUTO is set. Unity 2018 reads mouse buttons through raw
// input, which scripted input can't drive, so unattended runs press the game's own named
// menu buttons instead (MainMenu.ReceiveButtonPress, the same path SetAutoLaunchSkirmish uses).
//   BT_AUTO=skirmish   main menu -> Skirmish (single player) -> Play with the default lances
//                      -> combat: each player unit ends its activation ("Done"), rounds advance
using System;
using System.Collections;
using UnityEngine;
using BattleTech;
using BattleTech.UI;

namespace BattleTechAot
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class PostfixAttribute : Attribute { public PostfixAttribute(string target) { } }

    public static class Autopilot
    {
        static string Mode { get { return Environment.GetEnvironmentVariable("BT_AUTO") ?? ""; } }
        static bool menuDone;

        [Postfix("BattleTech.UI.MainMenu::Init")]
        public static void MainMenuInit(MainMenu self)
        {
            if (Mode != "skirmish" || menuDone) return;
            menuDone = true;
            self.StartCoroutine(Press(self, "Skirmish_Singleplayer", 5f));
        }

        static IEnumerator Press(MainMenu menu, string button, float after)
        {
            yield return new WaitForSeconds(after);
            Debug.Log("BT_AUTO: main menu -> " + button);
            menu.ReceiveButtonPress(button);
        }

        // First-run notices (every test run starts with fresh prefs): press their own Close.
        [Postfix("BattleTech.UI.GDPRFirstLaunchMessage::Init")]
        public static void GdprShown(GDPRFirstLaunchMessage self) { if (Mode != "") self.StartCoroutine(Close(self)); }
        [Postfix("BattleTech.UI.FirstLaunchMessage::Init")]
        public static void FirstLaunchShown(FirstLaunchMessage self) { if (Mode != "") self.StartCoroutine(Close(self)); }
        static IEnumerator Close(UIModule m)
        {
            yield return new WaitForSeconds(2f);
            Debug.Log("BT_AUTO: closing " + m.GetType().Name);
            m.ReceiveButtonPress("Close");
        }

        [Postfix("BattleTech.UI.SkirmishSettings_Beta::OnAddedToHierarchy")]
        public static void SkirmishShown(SkirmishSettings_Beta self)
        {
            if (Mode == "skirmish") self.StartCoroutine(Play(self));
        }

        static IEnumerator Play(SkirmishSettings_Beta s)
        {
            float t0 = Time.realtimeSinceStartup; int ticks = 0;
            while (s.playerLancePreview == null || s.opponentLancePreview == null || !s.playerLancePreview.LanceValid || !s.opponentLancePreview.LanceValid)
            {
                if (Time.realtimeSinceStartup - t0 > 900f) { Debug.Log("BT_AUTO: lances never became valid"); DumpLoads(); yield break; }
                yield return new WaitForSeconds(1f);
                if (++ticks % 60 == 0) DumpLoads();
            }
            yield return new WaitForSeconds(3f);
            Debug.Log("BT_AUTO: skirmish -> Play");
            played = true;
            s.ReceiveButtonPress("Play");
        }

        // The combat briefing ends on its "Begin Mission" button: press it once it is live.
        [Postfix("BattleTech.UI.Briefing::SetStartButtonActive")]
        public static void BriefingReady(Briefing self, bool active)
        {
            if (played && active) self.StartCoroutine(Begin(self));
        }
        static IEnumerator Begin(Briefing b)
        {
            yield return new WaitForSeconds(3f);
            Debug.Log("BT_AUTO: briefing -> Begin Mission " + b.HandleEnterKeypress());
        }

        // On the player's turn, each unit ends its activation the way the HUD's "Done
        // with 'Mech" button does it (SelectionState.ProcessDoneWithMechButton): a
        // ReserveActorInvocation(DONE) on the combat MessageCenter. Unit after unit, the
        // first turn is played. Driven by a coroutine on the UnityGameInstance.
        static bool driving;
        static IEnumerator PlayTurns()
        {
            while (true)
            {
                yield return new WaitForSeconds(4f);
                var c = UnityGameInstance.BattleTechGame.Combat;
                if (c == null || c.TurnDirector == null || !c.TurnDirector.GameHasBegun) continue;
                var team = c.LocalPlayerTeam;
                if (team == null || c.TurnDirector.ActiveTurnActor != team) continue;
                AbstractActor pick = null;
                foreach (var u in team.units) if (!u.IsDead && u.IsAvailableThisPhase && !u.HasActivatedThisRound) { pick = u; break; }
                if (pick == null) continue;
                Debug.Log("BT_AUTO: done with " + pick.DisplayName + " (round " + c.TurnDirector.CurrentRound + ", phase " + c.TurnDirector.CurrentPhase + ")");
                c.MessageCenter.PublishMessage(new ReserveActorInvocation(pick, ReserveActorAction.DONE, c.TurnDirector.CurrentRound));
            }
        }

        // Combat progress: each round, and each unit as it finishes its activation.
        [Postfix("BattleTech.TurnDirector::BeginNewRound")]
        public static void RoundBegun(TurnDirector self, int round)
        {
            Debug.Log("BT_AUTO: round " + round + " begins");
            if (played && !driving)
            {
                var ugi = (UnityGameInstance)UnityEngine.Object.FindObjectOfType(typeof(UnityGameInstance));
                if (ugi != null) { driving = true; ugi.StartCoroutine(PlayTurns()); }
            }
        }
        [Postfix("BattleTech.AbstractActor::OnActivationEnd")]
        public static void ActivationEnd(AbstractActor self, string sourceID, int stackItemID)
        {
            Debug.Log("BT_AUTO: activation done: " + self.DisplayName + " (team " + (self.team != null ? self.team.DisplayName : "?") + ") round " + self.Combat.TurnDirector.CurrentRound);
        }

        static int ugiN, giN;
        static bool played;
        static float lastTick; static int lastN;
        [Postfix("BattleTech.UnityGameInstance::Update")]
        public static void UgiUpdate(UnityGameInstance self)
        {
            ugiN++;
            if (Mode == "trace" && ugiN % 600 == 0) Debug.Log("BT_AUTO: UnityGameInstance.Update ran " + ugiN);
            // after Play: what the load is waiting for, every ~20 s
            if (played && Time.realtimeSinceStartup - lastTick > 20f)
            {
                float now = Time.realtimeSinceStartup;
                Debug.Log("BT_AUTO: fps " + ((ugiN - lastN) / (now - lastTick)).ToString("F1"));
                lastTick = now; lastN = ugiN;
                var c = UnityGameInstance.BattleTechGame.Combat;
                var td = c != null ? c.TurnDirector : null;
                Debug.Log("BT_AUTO: tick " + ugiN + " combat=" + (c != null) + (td != null ? " begun=" + td.GameHasBegun + " round=" + td.CurrentRound + " phase=" + td.CurrentPhase + " active=" + td.ActiveTurnActor : ""));
                DumpLoads();
            }
        }
        [Postfix("BattleTech.GameInstance::Update")]
        public static void GiUpdate(GameInstance self, float dt) { if (Mode == "trace" && giN++ % 600 == 0) Debug.Log("BT_AUTO: GameInstance.Update completed " + giN); }

        // What the DataManager is still waiting for (diagnostics for stuck loads).
        static readonly System.Collections.Generic.HashSet<string> failedSeen = new System.Collections.Generic.HashSet<string>();
        static void DumpLoads()
        {
            var dm = UnityGameInstance.BattleTechGame.DataManager;
            Debug.Log("BT_AUTO: active load batches " + dm.activeLoadBatches.Count + " IsLoading=" + dm.IsLoading);
            if (dm.activeLoadBatches.Count > 0 && dm.activeLoadBatches.Count < 1000) { } 
            foreach (var lr in dm.activeLoadBatches)
            {
                if (lr.processingRequests.Count + lr.pendingRequests.Count >= (played ? 1 : 50)) Debug.Log("BT_AUTO:  batch state=" + lr.CurrentState + " pending=" + lr.pendingRequests.Count + " linked=" + lr.linkedPendingRequests.Count + " processing=" + lr.processingRequests.Count + " done=" + lr.completedRequests.Count + " failed=" + lr.failedRequests.Count);
                int n = 0;
                foreach (var f in lr.failedRequests) { string k = f.Type + " " + f.Id; if (failedSeen.Add(k)) Debug.Log("BT_AUTO:   FAILED " + k + " path=" + f.FilePath + " bundle=" + f.AssetBundleName); }
                if (lr.processingRequests.Count + lr.pendingRequests.Count < (played ? 1 : 50)) continue;
                var states = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var t in lr.processingRequests) { string k = (t.completed ? "completed" : t.backingRequest == null ? "nobacking" : t.backingRequest.State.ToString()) + " " + t.resourceManifestEntry.Type; int c; states.TryGetValue(k, out c); states[k] = c + 1; }
                foreach (var kv in states) Debug.Log("BT_AUTO:   " + kv.Key + ": " + kv.Value);
                foreach (var t in lr.processingRequests) if (!t.completed && n++ < 8) Debug.Log("BT_AUTO:   waiting " + t.resourceManifestEntry.Type + " " + t.resourceManifestEntry.Id + " backing=" + (t.backingRequest == null ? "-" : t.backingRequest.State.ToString()) + " dep=" + (t.dependencyLoader != null));
                n = 0;
                foreach (var t in lr.pendingRequests) if (n++ < 5) Debug.Log("BT_AUTO:   pending " + t.resourceManifestEntry.Type + " " + t.resourceManifestEntry.Id);
            }
        }
    }
}
