using System;
using System.Reflection;
using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Uncle keeps looking at the player while driving (key UncleHeadFix). The uncle's head
    // follows the player's cursor through a HeadLookController (Assembly-CSharp) on his object, read
    // here by reflection: Assembly-CSharp holds copies of other game types that Assembly-UnityScript
    // also has, so the mod assembly cannot reference both. Its LateUpdate bends the head and neck
    // bones toward `target`, which the game's CursorHit writes every frame. When the uncle sits down
    // UncleLogic.Update sends HeadLookControllerOff once, and LateUpdate then returns at once, so
    // the bones keep the last bend unless the seated animation keys them (docs/game/uncle.md).
    //
    // The component watches UncleLogic.isSat. On sitting down it lets the controller run with
    // overrideAnimation set (the bones start from their rest pose each frame) while `effect` falls
    // to 0 over RampSeconds, and then switches the controller off again; the head is straight and
    // stays so. When he gets out the controller gets its values back, and its on/off state is the
    // one the game's own logic expects (UncleLogic.headLookOn). The game's HeadLookOn/Off messages
    // keep working; they cannot reach the controller while he sits (the game sends them only
    // when he does not).
    public static class FixUncleHead
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UncleHeadFix);

        // Called from SceneStart.Attach (start of RouteGenerator.Start), so no patch site of its own.
        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.gameObject.GetComponent(typeof(UncleHeadWatcher)) != null) { return; }
            rg.gameObject.AddComponent(typeof(UncleHeadWatcher));
        }

        internal static bool On { get { return on.On; } }
    }

    public class UncleHeadWatcher : MonoBehaviour
    {
        const float RampSeconds = 1f;
        // UncleLogic.headLookOn is private in the game; it says whether the game's own logic
        // considers the head tracking on.
        static readonly FieldInfo HeadLookOn = typeof(UncleLogic).GetField("headLookOn", BindingFlags.Instance | BindingFlags.NonPublic);

        bool straight;
        Component controller;
        FieldInfo effectField, overrideField, offField;
        float savedEffect;
        bool savedOverride;
        float ramp;

        void Update()
        {
            UncleLogic uncle = Scene.Uncle();
            if (uncle == null) { straight = false; return; }
            bool want = FixUncleHead.On && uncle.isSat;
            if (want && !straight) { Begin(uncle); }
            else if (!want && straight) { End(uncle); }
            if (straight) { Ramp(); }
        }

        void Begin(UncleLogic uncle)
        {
            Type type = Type.GetType("HeadLookController, Assembly-CSharp");
            controller = type == null ? null : uncle.GetComponent(type);
            if (controller == null) { return; }
            effectField = type.GetField("effect");
            overrideField = type.GetField("overrideAnimation");
            offField = type.GetField("headLookOff");
            if (effectField == null || overrideField == null || offField == null) { controller = null; return; }
            straight = true;
            savedEffect = (float)effectField.GetValue(controller);
            savedOverride = (bool)overrideField.GetValue(controller);
            ramp = 0f;
            overrideField.SetValue(controller, true);
            offField.SetValue(controller, false);
        }

        void Ramp()
        {
            if (controller == null) { straight = false; return; }
            ramp = Mathf.Min(RampSeconds, ramp + Time.deltaTime);
            effectField.SetValue(controller, savedEffect * (1f - ramp / RampSeconds));
            // Off once straight; kept off against anything that switches it on meanwhile.
            offField.SetValue(controller, ramp >= RampSeconds);
        }

        void End(UncleLogic uncle)
        {
            straight = false;
            if (controller == null) { return; }
            effectField.SetValue(controller, savedEffect);
            overrideField.SetValue(controller, savedOverride);
            bool gameOn = HeadLookOn != null && HeadLookOn.GetValue(uncle) is bool && (bool)HeadLookOn.GetValue(uncle);
            offField.SetValue(controller, !gameOn);
        }
    }
}
