using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // The commands of the debug console (DevConsole). Each returns a short text for the console,
    // the log, and dev-output.txt. Positions are world coordinates, as "state" prints them.
    internal static class DevCommands
    {
        const string Help =
            "help | state | screenshot [name] | log <text>\n" +
            "tp player <x> <y> <z> | tp player car\n" +
            "tp car <x> <y> <z> | tp car player";

        internal static string Run(string line)
        {
            string[] a = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            switch (a[0].ToLowerInvariant())
            {
                case "help": return Help;
                case "state": return State();
                case "screenshot": return Screenshot(a.Length > 1 ? a[1] : null);
                case "log": return "logged: " + line.Substring(3).Trim();
                case "tp": return Teleport(a);
                default: return "unknown command; type help";
            }
        }

        static string State()
        {
            var sb = new StringBuilder();
            sb.Append("scene ").Append(Application.loadedLevelName).Append(", time scale ").Append(Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture));
            RigidbodyController player = null;
            Player.Controller(ref player);
            if (player != null)
            {
                sb.Append("\nplayer ").Append(At(player.transform.position)).Append(player.driving ? ", driving" : Player.IsSat(player.seatObj) ? ", seated" : ", on foot");
            }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car != null)
            {
                Rigidbody body = Scene.Body(car.transform);
                sb.Append("\ncar ").Append(At(body != null ? body.position : car.transform.position));
                if (body != null) { sb.Append(", ").Append((body.velocity.magnitude * 3.6f).ToString("0", CultureInfo.InvariantCulture)).Append(" km/h"); }
                sb.Append(car.engineOn ? ", engine on" : ", engine off");
            }
            RouteGenerator g = Scene.Route();
            if (g != null)
            {
                sb.Append("\nroute level ").Append(g.routeLevel).Append(g.drivingTowardsHome ? " (home)" : " (out)")
                    .Append(", route ").Append(g.routeGenerated ? "chosen " + g.routeChosen + ", " + g.routeChosenLength + " segments" : "not chosen")
                    .Append(", weather ").Append(InfoStrings.Weather(g.currentWeatherCondition))
                    .Append(", town ").Append(g.spawnedHub != null ? g.spawnedHub.name + " " + At(g.spawnedHub.transform.position) : g.startingEnvironment != null ? g.startingEnvironment.name + " " + At(g.startingEnvironment.transform.position) : "-");
            }
            DNC_DayNight cycle = UnityEngine.Object.FindObjectOfType(typeof(DNC_DayNight)) as DNC_DayNight;
            if (cycle != null) { sb.Append("\ntime ").Append(cycle.timeInHours.ToString("0.00", CultureInfo.InvariantCulture)).Append(" h"); }
            return sb.ToString();
        }

        static string Screenshot(string name)
        {
            string dir = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName), "screens");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, (string.IsNullOrEmpty(name) ? "shot-" + DateTime.Now.ToString("HHmmss") : name) + ".png");
            // Written at the end of the frame.
            Application.CaptureScreenshot(file);
            return "screenshot " + file;
        }

        static string Teleport(string[] a)
        {
            if (a.Length < 3) { return "tp player|car <x> <y> <z> | car | player"; }
            string who = a[1].ToLowerInvariant();
            RigidbodyController player = null;
            Player.Controller(ref player);
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            Rigidbody carBody = car == null ? null : Scene.Body(car.transform);
            Vector3 target;
            string to = a[2].ToLowerInvariant();
            if (to == "car")
            {
                if (carBody == null) { return "no car"; }
                // Beside the driver's door: to the car's left, about two metres.
                target = carBody.position - carBody.transform.right * 2f + Vector3.up * 0.5f;
            }
            else if (to == "player")
            {
                if (player == null) { return "no player"; }
                Vector3 ahead = player.transform.forward;
                ahead.y = 0f;
                target = player.transform.position + ahead.normalized * 5f + Vector3.up * 0.5f;
            }
            else if (a.Length >= 5)
            {
                target = new Vector3(Number(a[2]), Number(a[3]), Number(a[4]));
            }
            else { return "tp " + who + " <x> <y> <z> | car | player"; }

            if (who == "player")
            {
                if (player == null) { return "no player"; }
                if (player.driving || Player.IsSat(player.seatObj)) { return "the player sits in the car; get out first"; }
                Move(player.transform, player.rigidbody, target);
                return "player at " + At(target);
            }
            if (who == "car")
            {
                if (carBody == null) { return "no car"; }
                Move(carBody.transform, carBody, target);
                return "car at " + At(target);
            }
            return "tp player|car ...";
        }

        static void Move(Transform t, Rigidbody body, Vector3 target)
        {
            if (body != null)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = target;
            }
            t.position = target;
        }

        static float Number(string s)
        {
            return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        static string At(Vector3 p)
        {
            return p.x.ToString("0.0", CultureInfo.InvariantCulture) + " " + p.y.ToString("0.0", CultureInfo.InvariantCulture) + " " + p.z.ToString("0.0", CultureInfo.InvariantCulture);
        }
    }
}
