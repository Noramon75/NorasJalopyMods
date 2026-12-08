using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Laika shop in Berlin: the Laika shop in the start area (front of StartingArea/LaikaStartBuilding)
    // is built like the town shops but closed by data only: its front double door is locked with no
    // key, the shopkeeper and the catalogue holder are inactive, the holder has no catalogue, and the
    // building lacks the LaikaBuilding component. The mod opens it like a town shop: "turkey" once the
    // uncle's story is over, "always" at once. The story flag (uncleGoneForever, saved as
    // uncleStoryCompleted) is set in the night in Istanbul and saved on the wake-up there, so it
    // proves Turkey (saved games).
    public static class CheatLaikaBerlin
    {
        // Called from SceneStart.Attach (start of RouteGenerator.Start), so no patch site of its own.
        public static void Attach(RouteGenerator rg)
        {
            string mode = Settings.Value(ModKeys.LaikaBerlin);
            if (rg == null || (mode != "turkey" && mode != "always")) { return; }
            if (rg.GetComponent(typeof(LaikaBerlinDriver)) != null) { return; }
            LaikaBerlinDriver driver = rg.gameObject.AddComponent(typeof(LaikaBerlinDriver)) as LaikaBerlinDriver;
            driver.Generator = rg;
            driver.Always = mode == "always";
            Log(Level.Info, "laika berlin: attached (" + mode + ")");
        }
    }

    // On the RouteGenerator object. Once a second it looks at the start areas in the scene: the
    // scene's own, and the one spawned when the player drives home (Scene.Homes; the game makes it
    // RouteGenerator.startingEnvironment only at the next sleep there). Each start area is opened
    // once, as soon as the condition holds.
    public class LaikaBerlinDriver : MonoBehaviour
    {
        public RouteGenerator Generator;
        public bool Always;
        readonly HashSet<int> handled = new HashSet<int>();
        float next;

        void Update()
        {
            if (Time.time < next) { return; }
            next = Time.time + 1f;
            // The flag is loaded at the scene start (mainMenu.LoadUncleDetails), maybe after this
            // component's first look, so it is checked again every second.
            if (!Always && !StoryFinished()) { return; }
            // A start area exists only at home and on the leg from Dresden (route level 0 or 1).
            if (Generator != null && Generator.routeLevel > 1) { return; }
            foreach (HomeLogic home in Scene.Homes())
            {
                if (home == null) { continue; }
                GameObject start = home.transform.root.gameObject;
                if (handled.Contains(start.GetInstanceID()) || !start.name.StartsWith("StartingArea", StringComparison.Ordinal)) { continue; }
                Transform building = start.transform.Find("LaikaStartBuilding");
                if (building == null) { continue; }
                handled.Add(start.GetInstanceID());
                try { LaikaShopOpener.Open(building); }
                catch (Exception e) { Log(Level.Error, "laika berlin: opening failed: " + e); }
            }
        }

        static bool StoryFinished()
        {
            UncleLogic logic = Scene.Uncle();
            return logic != null && logic.uncleGoneForever;
        }
    }

    public static class LaikaShopOpener
    {
        public static void Open(Transform b)
        {
            LaikaBuilding town = TownShop();
            Log(Level.Info, "laika berlin: opening " + b.name + ", town shop " + (town != null ? "found" : "not found"));
            Step("doors", () => UnlockDoors(b));
            Step("boards", () => RemoveBoards(b));
            Step("shopkeeper", () => AddShopkeeper(b, town));
            Step("catalogue", () => AddCatalogue(b, town));
            Step("delivery", () => MoveDelivery(b, town));
            Log(Level.Info, "Laika shop in Berlin: open");
        }

        static void Step(string name, Action action)
        {
            try { action(); }
            catch (Exception e) { Log(Level.Error, "laika berlin: " + name + " failed: " + e); }
        }

        // The town shop prefab (LaikaBuilding, no parent, not a "(Clone)" in a town), in memory because
        // the town hubs reference it.
        static LaikaBuilding TownShop()
        {
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(LaikaBuilding));
            for (int i = 0; i < all.Length; i++)
            {
                LaikaBuilding shop = all[i] as LaikaBuilding;
                if (shop != null && shop.transform.parent == null && shop.gameObject.name == "LaikaBuilding") { return shop; }
            }
            return null;
        }

        // Front double door: both leaves (DoorPlain_02) have EnvironmentDoors.isLocked on their handle
        // with an empty key name, so no key opens them. Unlocked, every click path works (the leaf's
        // doorKnocking, the handle, ReverseDoorLogic from inside). The inner doors stay locked.
        static void UnlockDoors(Transform b)
        {
            int n = 0;
            foreach (Transform child in b)
            {
                if (child.name != "DoorPlain_02") { continue; }
                Transform handle = child.Find("Plane_1575/GameObject/Handle");
                EnvironmentDoors door = handle != null ? handle.GetComponent(typeof(EnvironmentDoors)) as EnvironmentDoors : null;
                if (door == null) { continue; }
                door.isLocked = false;
                n++;
            }
            Log(Level.Info, "laika berlin: unlocked " + n + " door leaves");
        }

        // The shop is boarded up from inside with plasterboard panels (RoomDetails/Wall_plastaboard_*,
        // no colliders, not in the town shops): three behind the shop front with the door, three in
        // front of the windows behind the sofas. Only the panels in the
        // shop part (building z below 2) go; the same group's panels in the home and garage stay.
        static void RemoveBoards(Transform b)
        {
            Transform details = b.Find("RoomDetails");
            if (details == null) { return; }
            int n = 0;
            foreach (Transform panel in details)
            {
                if (!panel.name.StartsWith("Wall_plastaboard") || !panel.gameObject.activeSelf) { continue; }
                Renderer r = panel.GetComponent(typeof(Renderer)) as Renderer;
                Vector3 center = b.InverseTransformPoint(r != null ? r.bounds.center : panel.position);
                if (center.z >= 2f) { continue; }
                panel.gameObject.SetActive(false);
                n++;
            }
            Log(Level.Info, "laika berlin: removed " + n + " plasterboard panels");
        }

        // The shopkeeper Laika_Driver_02 is present but inactive; LaikaBuilding greets, thanks after an
        // order, and plays the shop music. Its fields are set before its Start (next frame).
        static void AddShopkeeper(Transform b, LaikaBuilding town)
        {
            Transform teller = b.Find("Laika_Driver_02");
            if (teller == null) { Log(Level.Warn, "laika berlin: no shopkeeper"); return; }
            if (b.GetComponent(typeof(LaikaBuilding)) == null)
            {
                LaikaBuilding shop = b.gameObject.AddComponent(typeof(LaikaBuilding)) as LaikaBuilding;
                shop.shopTeller = teller.gameObject;
                Transform mouth = FindDeep(teller, "TellerMouth");
                shop.shopTellerMouth = mouth != null ? mouth.gameObject : teller.gameObject;
                Transform speakers = b.Find("speakers_shop_01");
                shop.speakers = speakers != null ? speakers.gameObject : null;
                if (town != null)
                {
                    shop.audioTalking = town.audioTalking;
                    shop.characterName = town.characterName;
                }
                // A component from the scene data has "" in its string fields, one added by code
                // has null where the constructor sets nothing (currentConvoItem, interruptConvoItem,
                // dialogueConvoItem). DialogueCheck takes a non-empty dialogueConvoItem for a running
                // conversation, so the shopkeeper never spoke.
                foreach (FieldInfo field in typeof(LaikaBuilding).GetFields(BindingFlags.Instance | BindingFlags.Public))
                {
                    if (field.FieldType == typeof(string) && field.GetValue(shop) == null) { field.SetValue(shop, string.Empty); }
                }
            }
            teller.gameObject.SetActive(true);
        }

        // The full town catalogue (7 extras, 33 paints and decals) into Berlin's empty
        // MagazineHolder. The clone is made inactive, so none of its scripts starts before its
        // references point at Berlin; then holder and clone are activated.
        static void AddCatalogue(Transform b, LaikaBuilding town)
        {
            Transform holder = b.Find("MagazineHolder");
            Transform source = town != null ? town.transform.Find("MagazineHolder/LaikaCatalogue") : null;
            if (holder == null || source == null) { Log(Level.Warn, "laika berlin: no catalogue holder or source"); return; }
            bool wasActive = source.gameObject.activeSelf;
            source.gameObject.SetActive(false);
            GameObject clone;
            try { clone = (GameObject)UnityEngine.Object.Instantiate(source.gameObject); }
            finally { source.gameObject.SetActive(wasActive); }
            clone.name = source.name;
            clone.transform.parent = holder;
            clone.transform.localPosition = source.localPosition;
            clone.transform.localRotation = source.localRotation;
            clone.transform.localScale = source.localScale;
            int remapped = Remap(clone, town.transform, b);
            Log(Level.Info, "laika berlin: catalogue cloned, " + remapped + " references moved to Berlin");
            // The home prefab's own start-area catalogue (3 extras) gives way to the full one.
            foreach (Transform child in holder)
            {
                if (child.gameObject != clone && child.name == source.name) { UnityEngine.Object.Destroy(child.gameObject); }
            }
            clone.SetActive(wasActive);
            holder.gameObject.SetActive(true);
        }

        // Berlin's delivery spot hangs 0.2 higher above the same pallet than the town's (1.14 against
        // 0.94); the shop floor is level in both, so it takes the town's place.
        static void MoveDelivery(Transform b, LaikaBuilding town)
        {
            Transform spot = b.Find("Spawner_Parts");
            Transform source = town != null ? town.transform.Find("Spawner_Parts") : null;
            if (spot == null || source == null) { return; }
            spot.localPosition = source.localPosition;
            spot.localRotation = source.localRotation;
        }

        // Instantiate keeps references to objects outside the cloned part pointing at the prefab
        // (a page's shop and spawnLocations, MagazineLogic.dropOffPoint). Every such public field of
        // the clone's scripts is pointed at the object with the same path under the Berlin building;
        // references the mod cannot map are logged and left alone. Other prefab assets (extras,
        // sprites, sounds) have their own roots and are not touched.
        static int Remap(GameObject clone, Transform prefabRoot, Transform b)
        {
            int n = 0;
            Component[] scripts = clone.GetComponentsInChildren(typeof(MonoBehaviour), true);
            for (int i = 0; i < scripts.Length; i++)
            {
                Component script = scripts[i];
                if (script == null) { continue; }
                foreach (FieldInfo field in script.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                {
                    Type type = field.FieldType;
                    if (type.IsArray && IsUnityRef(type.GetElementType()))
                    {
                        Array array = field.GetValue(script) as Array;
                        if (array == null) { continue; }
                        for (int k = 0; k < array.Length; k++)
                        {
                            object mapped;
                            if (TryMap(array.GetValue(k) as UnityEngine.Object, type.GetElementType(), prefabRoot, b, out mapped, script, field.Name))
                            {
                                array.SetValue(mapped, k);
                                n++;
                            }
                        }
                    }
                    else if (IsUnityRef(type))
                    {
                        object mapped;
                        if (TryMap(field.GetValue(script) as UnityEngine.Object, type, prefabRoot, b, out mapped, script, field.Name))
                        {
                            field.SetValue(script, mapped);
                            n++;
                        }
                    }
                }
            }
            return n;
        }

        static bool IsUnityRef(Type t) => t == typeof(GameObject) || typeof(Component).IsAssignableFrom(t);

        static bool TryMap(UnityEngine.Object value, Type type, Transform prefabRoot, Transform b, out object mapped, Component owner, string field)
        {
            mapped = null;
            Transform t = value is GameObject ? ((GameObject)value).transform : value is Component ? ((Component)value).transform : null;
            if (t == null || t.root != prefabRoot) { return false; }
            string path = RelativePath(t, prefabRoot);
            Transform target = path.Length == 0 ? b : b.Find(path);
            if (target == null)
            {
                Log(Level.Warn, "laika berlin: no Berlin match for " + owner.GetType().Name + "." + field + " -> " + path);
                return false;
            }
            if (type == typeof(GameObject)) { mapped = target.gameObject; }
            else if (type == typeof(Transform)) { mapped = target; }
            else { mapped = target.GetComponent(type); }
            if (mapped == null)
            {
                Log(Level.Warn, "laika berlin: no " + type.Name + " on Berlin's " + path + " for " + owner.GetType().Name + "." + field);
                return false;
            }
            return true;
        }

        static string RelativePath(Transform t, Transform root)
        {
            var names = new List<string>();
            for (Transform p = t; p != null && p != root; p = p.parent) { names.Add(p.name); }
            names.Reverse();
            return string.Join("/", names.ToArray());
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) { return root; }
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, name);
                if (found != null) { return found; }
            }
            return null;
        }
    }
}
