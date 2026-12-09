using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // shop fan: Laika fan's state (switch, story, where he stands, the dialog's phase, the sales and
    // the price factor) and the offer he would make now, part by part and extra by extra.
    // shop fan stand [off]: puts him up before the story's end (or back to the story's rule).
    // shop fan ask: he makes his offer now, wherever the player is.
    // shop fan yes|no: answers the open question as its buttons do.
    // shop fan sell: the sale of the current offer without the dialog (the real sale: save, reset,
    // reload).
    // shop fan keys: the save keys the sale's reset writes, with their values in the save now.
    // shop fan sales [<n>|clear]: the sales file; n sets the number of sales (the factor follows).
    // shop fan level [<n>]: his level (1 + sales); n sets the sales to n - 1.
    // shop fan yaw <deg>, legs straight|posed, source on|off, feet: the figure's turn, its legs, the
    // hidden pose source shown beside it, and the ankle heights (tuning the pose).
    static class DevFan
    {
        internal static string Run(string[] a)
        {
            string act = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            LaikaFanDriver d = LaikaFanDriver.Instance;
            switch (act)
            {
                case "": return State(d);
                case "stand":
                    if (d == null) { return "no game scene"; }
                    d.Forced = !(a.Length > 2 && a[2].ToLowerInvariant() == "off");
                    return d.Forced ? "fan stands from the next check (within a second) while the mod is on" : "fan stands only after the story";
                case "ask": return d == null ? "no game scene" : d.Talk();
                case "yes": return d == null ? "no game scene" : d.Answer(true);
                case "no": return d == null ? "no game scene" : d.Answer(false);
                case "sell":
                    {
                        string error;
                        EcoLaikaFanRules.Offer offer = LaikaFanValue.Compute(out error);
                        if (offer == null) { return "no offer: " + error; }
                        if (offer.Price <= 0) { return "no offer: nothing but original parts"; }
                        return LaikaFanSale.Sell(offer);
                    }
                case "sales": return Sales(a);
                case "level": return Level(a);
                case "keys": return Keys();
                case "yaw":
                    {
                        float yaw;
                        if (a.Length < 3 || !float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out yaw)) { return DevHelp.Usage("shop fan"); }
                        LaikaFanPose.Yaw = yaw;
                        LaikaFanPose pose = Pose(d);
                        if (pose != null) { pose.Turn(); }
                        return "yaw " + yaw.ToString("0", CultureInfo.InvariantCulture) + (pose != null ? "" : " (from the next figure)");
                    }
                case "legs":
                    if (a.Length < 3 || (a[2] != "straight" && a[2] != "posed")) { return DevHelp.Usage("shop fan"); }
                    LaikaFanPose.StraightLegs = a[2] == "straight";
                    return "legs " + a[2];
                case "source":
                    {
                        LaikaFanPose pose = Pose(d);
                        if (pose == null) { return "the Laika fan is not standing (shop fan)"; }
                        bool on = !(a.Length > 2 && a[2] == "off");
                        pose.ShowSource(on);
                        return "pose source " + (on ? "shown" : "hidden");
                    }
                case "feet":
                    {
                        LaikaFanPose pose = Pose(d);
                        return pose == null ? "the Laika fan is not standing (shop fan)" : pose.Feet();
                    }
                default: return DevHelp.Usage("shop fan");
            }
        }

        static LaikaFanPose Pose(LaikaFanDriver d)
        {
            return d != null && d.Fan != null ? d.Fan.GetComponent(typeof(LaikaFanPose)) as LaikaFanPose : null;
        }

        static string State(LaikaFanDriver d)
        {
            var sb = new StringBuilder("Laika fan ");
            sb.Append(EcoLaikaFan.On ? "on" : "off").Append(", story ").Append(EcoLaikaFan.StoryFinished() ? "over" : "not over");
            if (d == null) { return sb.Append(", no game scene").ToString(); }
            if (d.Forced) { sb.Append(" (stand forced)"); }
            if (d.Fan != null)
            {
                Vector3 p = d.Fan.transform.position;
                sb.Append("\n  stands at ").Append(DevCommands.At(p)).Append(" in ").Append(d.Fan.transform.root.name).Append(", ").Append(d.State.ToString().ToLowerInvariant());
                RigidbodyController player = null;
                if (Player.Controller(ref player) != null)
                {
                    Vector3 diff = player.transform.position - p;
                    diff.y = 0f;
                    sb.Append(", player ").Append(diff.magnitude.ToString("0.0", CultureInfo.InvariantCulture))
                        .Append(" units away (asks within ").Append(LaikaFanDriver.AskRange.ToString(CultureInfo.InvariantCulture))
                        .Append(", again after ").Append(LaikaFanDriver.LeaveRange.ToString(CultureInfo.InvariantCulture)).Append(')');
                }
            }
            if (d.Fan != null)
            {
                Animator anim = d.Fan.GetComponentInChildren(typeof(Animator)) as Animator;
                LaikaFanPose pose = Pose(d);
                sb.Append("\n  pose source ").Append(anim != null ? anim.name + " (" + (anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "no controller") + ")" : "none")
                    .Append(", body ").Append(pose != null && pose.Body != null ? pose.Body.name : "none")
                    .Append(", facing ").Append(d.Fan.transform.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture)).Append('°');
                if (pose != null) { sb.Append("\n  ").Append(pose.Feet()); }
            }
            else { sb.Append("\n  not standing (needs the mod, the story's end or shop fan stand, and Berlin)"); }
            int sales = EcoLaikaFan.Sales;
            sb.Append("\n  sales ").Append(sales).Append(", level ").Append(EcoLaikaFanRules.Level(sales)).Append(", catalogue parts and extras at ").Append(EcoLaikaFanRules.Percent(sales)).Append(" %")
                .Append(EcoLaikaFan.On ? "" : " (not applied: mod off)").Append(", file ").Append(EcoLaikaFan.FilePath);
            string error;
            EcoLaikaFanRules.Offer offer = LaikaFanValue.Compute(out error);
            if (offer == null) { sb.Append("\n  no offer: ").Append(error); }
            else
            {
                sb.Append("\n  offer now:").Append(EcoLaikaFanRules.Describe(offer));
                if (offer.Price > 0) { sb.Append("\n  line: ").Append(EcoLaikaFanRules.OfferText(offer.Price)).Append("\n  question: ").Append(EcoLaikaFanRules.QuestionText(offer.Price)); }
            }
            if (d.LastSale.Length > 0) { sb.Append("\n  last sale: ").Append(d.LastSale); }
            return sb.ToString();
        }

        // The game's starter set in the home cabinets (SparePartsCabinet, SpareTyresFuelStorage of
        // the current start area's Laika building): every item with an ObjectPickup and its place.
        static string Keys()
        {
            var sb = new StringBuilder("save keys the sale writes (now in the save):");
            foreach (EcoLaikaFanRules.KeyChange k in EcoLaikaFanRules.ResetKeys())
            {
                sb.Append("\n  ").Append(k).Append("  (now ");
                try
                {
                    if (!ES2.Exists(k.Key)) { sb.Append("missing"); }
                    else if (k.Op == EcoLaikaFanRules.KeyOp.Bool) { sb.Append(ES2.Load<bool>(k.Key)); }
                    else if (k.Op == EcoLaikaFanRules.KeyOp.Int) { sb.Append(ES2.Load<int>(k.Key)); }
                    else { sb.Append("present"); }
                }
                catch (Exception e) { sb.Append(e.GetType().Name); }
                sb.Append(')');
            }
            return sb.ToString();
        }

        static string Level(string[] a)
        {
            if (a.Length == 2)
            {
                int n = EcoLaikaFan.Sales;
                return "level " + EcoLaikaFanRules.Level(n) + " (" + n + " sales), name \"" + EcoLaikaFanRules.NameText(n) + "\", factor " + EcoLaikaFanRules.Percent(n) + " %";
            }
            int level;
            if (!int.TryParse(a[2], NumberStyles.None, CultureInfo.InvariantCulture, out level) || level < 1) { return DevHelp.Usage("shop fan"); }
            int sales = EcoLaikaFanRules.SalesForLevel(level);
            EcoLaikaFan.WriteSales(sales);
            return "level " + level + " (" + sales + " sales), name \"" + EcoLaikaFanRules.NameText(sales) + "\", factor " + EcoLaikaFanRules.Percent(sales) + " %";
        }

        static string Sales(string[] a)
        {
            if (a.Length == 2)
            {
                int n = EcoLaikaFan.Sales;
                return "sales " + n + ", factor " + EcoLaikaFanRules.Percent(n) + " % (" + EcoLaikaFan.FilePath + ")";
            }
            if (a[2].ToLowerInvariant() == "clear")
            {
                EcoLaikaFan.ClearSales();
                return "sales file deleted: 0 sales, 100 %";
            }
            int count;
            if (!int.TryParse(a[2], NumberStyles.None, CultureInfo.InvariantCulture, out count)) { return DevHelp.Usage("shop fan"); }
            EcoLaikaFan.WriteSales(count);
            return "sales " + count + ", factor " + EcoLaikaFanRules.Percent(count) + " %";
        }

        // The place "fan" of pos set: a little in front of him, facing him.
        internal static bool Place(string who, out Vector3 target, out Vector3? face, out string note, out string error)
        {
            target = Vector3.zero;
            face = null;
            note = "";
            error = null;
            LaikaFanDriver d = LaikaFanDriver.Instance;
            if (who == "car") { error = "tp player fan; the car stays"; return false; }
            if (d == null || d.Fan == null) { error = "the Laika fan is not standing (shop fan)"; return false; }
            Transform fan = d.Fan.transform;
            // The figure looks along its own +z.
            Vector3 front = fan.forward;
            front.y = 0f;
            if (front.sqrMagnitude < 0.01f) { front = Vector3.forward; }
            float gap = LaikaFanDriver.AskRange + 2f;
            target = fan.position + front.normalized * gap + Vector3.up * 0.5f;
            face = fan.position + Vector3.up * 1.5f;
            note = ", " + gap.ToString("0.0", CultureInfo.InvariantCulture) + " units in front of the Laika fan";
            return true;
        }
    }
}
