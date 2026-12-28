using HutongGames.PlayMaker;
using TeamCherry.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilkHealthBars
{
    // The Wisp Pyre Effigy uses four destructible braziers instead of HealthManager.
    // Read their live HP. The controller's own "HP" is unrelated to the sum.
    internal sealed class EffigyGauge : EnemyMonitor.Meter
    {
        readonly PlayMakerFSM controller;
        readonly FsmInt[] arms;
        readonly FsmInt half;
        long sequence;
        bool fighting;

        EffigyGauge(PlayMakerFSM controller, FsmInt[] arms)
        {
            X = -1;
            this.controller = controller;
            this.arms = arms;
            half = controller.FsmVariables.FindFsmInt("Lanterns Half HP");
        }

        internal override string Title(int index, LanguageCode code) =>
            BossNames.Chinese(code) ? "白焰灵偶" : "Wisp Pyre Effigy";

        internal static EffigyGauge Find(Scene scene)
        {
            if (scene.name != "Belltown_08") return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != "Boss Scene") continue;
                var body = root.transform.Find("Wisp Pyre Effigy");
                if (!body) return null;
                PlayMakerFSM main = null;
                foreach (var fsm in body.GetComponents<PlayMakerFSM>())
                    if (fsm && fsm.FsmName == "Summon Control") main = fsm;
                if (!main) return null;
                var hp = new FsmInt[4];
                int count = 0;
                foreach (var arm in body.GetComponentsInChildren<PlayMakerFSM>(true))
                {
                    if (!arm || arm.FsmName != "wisp_brazier_arm" || arm.transform.parent != body) continue;
                    var value = arm.FsmVariables.FindFsmInt("HP");
                    if (value == null || count == hp.Length) return null;
                    hp[count++] = value;
                }
                return count == hp.Length ? new EffigyGauge(main, hp) : null;
            }
            return null;
        }

        internal bool Read(Options settings, double now)
        {
            if (!controller || !controller.isActiveAndEnabled) return false;
            string state = controller.ActiveStateName;
            switch (state)
            {
                case null: case "": case "Init": case "Set HP": case "Dormant":
                case "Defeated": case "End": case "Leaving Scene": case "Final Hit":
                    fighting = false;
                    Health = null;
                    return false;
                case "Intro": case "Intro Quick": case "Summon": case "Count Lantern HP":
                    fighting = true;
                    break;
            }
            int sum = 0;
            foreach (var hp in arms) sum += Mathf.Max(0, hp.Value);
            if (sum <= 0 || sum >= 50000) return false;
            int initial = (half?.Value ?? 0) * 2;
            if (!fighting && initial > sum) fighting = true;
            if (!fighting) return false;
            bool first = Health == null;
            if (first) Health = new Health(Mathf.Max(initial, sum));
            Health.Observe(sum, now, ref sequence, !first);
            Alpha = Health.Opacity(settings.Display(Tier.Boss), settings.Duration(Tier.Boss), now);
            return Alpha > 0;
        }
    }
}
