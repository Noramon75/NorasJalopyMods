using System.Collections;
using System.Globalization;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: "car glide <m> [km/h]" moves the car in a straight line along its horizontal
    // heading (negative m: backwards), "car glide borderbox <where> [km/h]" along the drive line of
    // the nearest border post (DevBorderZone.DriveSide) to a place (the places of tp borderbox), for tests that must
    // cross a line exactly: a car driven by the throttle drifts, more so after touching something.
    //
    // Every rigidbody of the car (the body and its wheels) is held kinematic and moved by the same
    // step with MovePosition in each physics step, so the colliders and triggers (the post's
    // OnTriggerEnter) and the zone logic see a movement, not a jump; at the end they are released
    // with no velocity, as after "tp car". The car's own forces do not act meanwhile. With a post,
    // a car that is not on the lane's direction is first turned to it and put on the drive line
    // (refused when it stands further than MaxSideOffset off the line). The answer at the end
    // (and the state "glided" of await) comes when the car has stopped.
    internal static class DevGlide
    {
        const float DefaultSpeed = 5f, MaxSpeed = 60f, MaxMetres = 1000f;
        // How far off the drive line a car is taken onto it, in units (2 m).
        const float MaxSideOffset = 5f;
        // Units per metre of the game's world, and km/h to metres per second.
        const float Units = 2.5f;

        static bool running;

        internal static bool Running { get { return running; } }

        internal static string Run(string[] a)
        {
            string usage = DevHelp.Usage("car glide");
            bool post = a.Length >= 2 && a[1].ToLowerInvariant() == "borderbox";
            int first = post ? 2 : 1;
            if (a.Length < first + 1 || a.Length > first + 2) { return usage; }
            float speed = DefaultSpeed;
            float metres = 0f;
            try
            {
                if (!post) { metres = DevCommands.Number(a[1]); }
                if (a.Length == first + 2) { speed = DevCommands.Number(a[first + 1]); }
            }
            catch (System.FormatException) { return usage; }
            if (speed <= 0f || speed > MaxSpeed) { return "refused: speed above 0 and at most " + MaxSpeed.ToString("0", CultureInfo.InvariantCulture) + " km/h"; }
            if (running) { return "a glide runs; await glided"; }
            if (DevConsole.Instance == null) { return "no console object"; }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            Rigidbody body = car == null ? null : Scene.Body(car.transform);
            if (body == null) { return "no car"; }

            Vector3 dir = body.transform.forward;
            dir.y = 0f;
            Vector3 snap = Vector3.zero;
            Quaternion turned = body.rotation;
            bool snapped = false;
            HelperBorderBoxes.Frame frame = null;
            string where = null;
            string note = "";
            if (post)
            {
                where = a[2].ToLowerInvariant();
                BorderLogic border = DevBorderZone.Nearest(body.position);
                if (border == null) { return "no border post here"; }
                frame = HelperBorderBoxes.Of(border);
                if (frame == null) { return border.name + ": no gate"; }
                float target;
                if (!DevBorderZone.PlaceAlong(frame, where, out target)) { return "borderbox <where>: " + DevBorderZone.Places; }
                dir = new Vector3(frame.nx, 0f, frame.nz);
                var left = new Vector3(-frame.nz, 0f, frame.nx);
                float along, side;
                BigBorderZoneRules.Local(body.position.x, body.position.z, frame.gx, frame.gz, frame.nx, frame.nz, out along, out side);
                // The car's middle once it faces onwards: its right axis is then -left.
                float middle, half;
                DevCommands.CarAcross(body, out middle, out half);
                float off = side - middle - DevBorderZone.DriveSide(border, frame, half);
                if (Mathf.Abs(off) > MaxSideOffset)
                {
                    return "refused: the car stands " + DevBorderZone.M(Mathf.Abs(off)) + " m " + (off > 0f ? "left" : "right") + " of the drive line at " + frame.key
                        + " (at most " + DevBorderZone.M(MaxSideOffset) + " m); tp car borderbox first";
                }
                metres = (target - along) / Units;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float turn = Mathf.DeltaAngle(body.transform.eulerAngles.y, yaw);
                if (Mathf.Abs(turn) > 0.5f || Mathf.Abs(off) > 0.02f)
                {
                    snapped = true;
                    turned = Quaternion.Euler(0f, yaw, 0f);
                    snap = -left * off;
                    note = ", first turned " + turn.ToString("0.#", CultureInfo.InvariantCulture) + " degrees and moved " + DevBorderZone.M(Mathf.Abs(off)) + " m onto the drive line";
                }
                where = frame.key + " " + where;
            }
            if (dir.sqrMagnitude < 0.01f) { return "the car does not face along the ground"; }
            dir.Normalize();
            if (Mathf.Abs(metres) > MaxMetres) { return "refused: at most " + MaxMetres.ToString("0", CultureInfo.InvariantCulture) + " m"; }
            if (metres < 0f) { dir = -dir; metres = -metres; }
            if (metres < 0.01f) { return post ? "the car is at " + where + " already" : "refused: nothing to move"; }

            running = true;
            DevConsole.Instance.StartCoroutine(Glide(body, dir, metres * Units, speed, snapped, turned, snap, frame));
            return "gliding " + metres.ToString("0.0", CultureInfo.InvariantCulture) + " m " + (post ? "to " + where + " " : "") + "at " + speed.ToString("0.#", CultureInfo.InvariantCulture)
                + " km/h" + note + "; await glided";
        }

        static IEnumerator Glide(Rigidbody body, Vector3 dir, float distance, float kmh, bool snapped, Quaternion turned, Vector3 snap, HelperBorderBoxes.Frame frame)
        {
            Rigidbody[] all = body.GetComponentsInChildren<Rigidbody>(true);
            var wasKinematic = new bool[all.Length];
            float started = Time.time;
            try
            {
                for (int i = 0; i < all.Length; i++)
                {
                    wasKinematic[i] = all[i].isKinematic;
                    if (!wasKinematic[i]) { all[i].velocity = Vector3.zero; all[i].angularVelocity = Vector3.zero; }
                    all[i].isKinematic = true;
                }
                if (snapped)
                {
                    // Turned about the car's origin, like the wheels with it (they are children).
                    body.transform.rotation = turned;
                    body.transform.position = body.transform.position + snap;
                    yield return new WaitForFixedUpdate();
                }
                float perStep = kmh / 3.6f * Units * Time.fixedDeltaTime;
                float done = 0f;
                while (done < distance - 0.0001f)
                {
                    yield return new WaitForFixedUpdate();
                    float step = Mathf.Min(perStep, distance - done);
                    Vector3 move = dir * step;
                    foreach (Rigidbody r in all) { if (r != null) { r.MovePosition(r.position + move); } }
                    done += step;
                }
                // The last move is applied by the next physics step.
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
            }
            finally
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] == null) { continue; }
                    all[i].isKinematic = wasKinematic[i];
                    if (!all[i].isKinematic) { all[i].velocity = Vector3.zero; all[i].angularVelocity = Vector3.zero; }
                }
                running = false;
            }
            string end = "glide done after " + (Time.time - started).ToString("0.0", CultureInfo.InvariantCulture) + " s: car at " + DevCommands.At(body.position);
            if (frame != null) { end += ", " + frame.key + " " + DevBorderZone.Where(frame, body.position); }
            DevConsole.Instance.Report(end);
        }
    }
}
