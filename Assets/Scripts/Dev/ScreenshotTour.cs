using System.Collections;
using System.IO;
using UnityEngine;

namespace MarsBloom
{
    /// Automated visual tour for builds launched with "-mbtour <folder>": plays through the title, the landing,
    /// the landmarks, the notebook and the ending, saving a screenshot at each stop, then quits.
    /// Runs on a throw-away game state: the player's save is never read, written or deleted.
    public class ScreenshotTour : MonoBehaviour
    {
        public static bool Active { get; private set; }
        static string dir;
        int shot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-mbtour") { dir = args[i + 1]; Active = true; }
            if (!Active) return;
            Directory.CreateDirectory(dir);
            Game.Ephemeral = true;
            var go = new GameObject("ScreenshotTour");
            DontDestroyOnLoad(go);
            go.AddComponent<ScreenshotTour>();
        }

        IEnumerator Shot(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            shot++;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{shot:00}_{name}.png"));
            yield return null;
            yield return null;
        }

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        PlayerMotor motor;
        Transform Player => motor.transform;
        WorldBuilder W => World.I.Builder;

        /// Stand `dist` metres from `target` (on the side facing `from`) and look at it.
        IEnumerator Visit(Vector3 target, float dist, Vector3 from, float lookHeight = 1.5f, float extraPitch = 0f)
        {
            Vector3 dir2 = from - target; dir2.y = 0f;
            dir2 = dir2.sqrMagnitude < 0.01f ? Vector3.back : dir2.normalized;
            Vector3 p = target + dir2 * dist;
            Vector3 g = W.Ground(p.x, p.z);
            motor.Teleport(g + Vector3.up * 0.3f);
            yield return Wait(0.4f);
            LookAt(target + Vector3.up * lookHeight, extraPitch);
            yield return Wait(1.2f);
        }

        void LookAt(Vector3 point, float extraPitch = 0f)
        {
            Vector3 eye = Player.position + Vector3.up * 1.65f;
            Vector3 d = point - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg + extraPitch;
            motor.Look(yaw, pitch);
        }

        IEnumerator Start()
        {
            // title screen
            yield return Wait(4f);
            yield return Shot("menu_titre");
            var title = FindAnyObjectByType<TitleScreen>();
            title.DebugEnter();

            // landing cinematic
            yield return Wait(6.5f);
            yield return Shot("atterrissage");
            while (IntroSequence.Playing) yield return null;
            yield return Wait(2.5f);
            motor = FindAnyObjectByType<PlayerMotor>();
            var d = Game.I.Data;
            d.credits = 320; d.subsidies = 180;
            yield return Shot("arrivee_hud");

            // look back at the lander
            LookAt(W.ShipPos + Vector3.up * 5f);
            yield return Wait(1f);
            yield return Shot("vaisseau");

            // comet ice and nitrate crust
            IceRock ice = null, nitrate = null;
            foreach (var r in IceRock.All)
            {
                if (!r.nitrate && (!ice || (r.transform.position - W.ShipPos).sqrMagnitude < (ice.transform.position - W.ShipPos).sqrMagnitude)) ice = r;
                if (r.nitrate && (!nitrate || (r.transform.position - W.ShipPos).sqrMagnitude < (nitrate.transform.position - W.ShipPos).sqrMagnitude)) nitrate = r;
            }
            if (ice) { yield return Visit(ice.transform.position, 4.5f, W.ShipPos, 0.4f); yield return Shot("roche_glace"); }
            if (nitrate) { yield return Visit(nitrate.transform.position, 4.5f, W.ShipPos, 0.4f); yield return Shot("roche_nitrates"); }

            // footprints
            d.playTime = 700f;
            var signs = FindAnyObjectByType<MartianSigns>();
            if (ice)
            {
                yield return Visit(ice.transform.position + Vector3.right * 12f, 1f, W.ShipPos, 0f);
                signs.SpawnTrail(Player.position + Player.forward * 2f, 20f);
                LookAt(Player.position + Player.forward * 6f, 0f);
                yield return Wait(1f);
                yield return Shot("empreintes");
            }

            // landmarks by day
            d.dayTime = 0.42f;
            foreach (var p in Places.All)
            {
                if (p.kind == PlaceKind.Obelisk) { yield return Visit(p.pos, 16f, W.ShipPos, 5f); yield return Shot("obelisque_" + p.id); break; }
            }
            var sanct = Places.Find("sanctuary");
            if (sanct != null) { yield return Visit(sanct.pos, 34f, W.ShipPos, 4f); yield return Shot("sanctuaire"); }
            var canyon = Places.Find("canyon");
            if (canyon != null)
            {
                // stand on the rim, looking along the chasm
                Vector3 a = canyon.extra[2], b = canyon.extra[6];
                Vector3 side = Vector3.Cross(Vector3.up, (b - a).normalized);
                Vector3 rim = a + side * 52f;
                motor.Teleport(W.Ground(rim.x, rim.z) + Vector3.up * 0.3f);
                yield return Wait(0.5f);
                LookAt(Vector3.Lerp(a, b, 0.6f), 8f);
                yield return Wait(1.2f);
                yield return Shot("gouffre_eos");
            }
            var geysers = Places.Find("geysers");
            if (geysers != null)
            {
                yield return Visit(geysers.pos, 30f, W.ShipPos, 3f);
                yield return Wait(0.5f);
                foreach (var gz in FindObjectsByType<Geyser>(FindObjectsSortMode.None)) gz.Erupt();
                yield return Wait(1.6f);
                yield return Shot("geysers");
            }
            var glacier = Places.Find("glacier");
            if (glacier != null) { yield return Visit(glacier.pos, 40f, W.ShipPos, 0f, 6f); yield return Shot("glacier"); }

            // aerial view of the terrain
            var cam = Settings.GameCamera.transform;
            var camFx = cam.GetComponent<CameraFx>();
            if (camFx) camFx.enabled = false;
            var parent = cam.parent;
            cam.SetParent(null, true);
            cam.position = W.ShipPos + new Vector3(-180f, 170f, -260f);
            cam.rotation = Quaternion.LookRotation(W.ShipPos + new Vector3(-40f, 0f, 60f) - cam.position);
            UI.Cinematic = true;
            yield return Wait(1.5f);
            yield return Shot("terrain_vue_aerienne");
            cam.position = W.ShipPos + new Vector3(250f, 120f, -120f);
            var gxy = Places.Abs(Places.GeysersOff);
            cam.rotation = Quaternion.LookRotation(new Vector3(gxy.x, W.ShipPos.y - 20f, gxy.y) - cam.position);
            yield return Wait(1.2f);
            yield return Shot("terrain_plaines_crateres");
            cam.SetParent(parent, false);
            cam.localPosition = Vector3.zero; cam.localRotation = Quaternion.identity;
            if (camFx) camFx.enabled = true;
            UI.Cinematic = false;

            // night: glowing obelisk and a watcher on the ridge
            d.dayTime = 0.97f;
            foreach (var p in Places.All)
                if (p.kind == PlaceKind.Obelisk)
                {
                    yield return Visit(p.pos, 22f, W.ShipPos, 5f);
                    yield return Wait(1.5f);
                    yield return Shot("obelisque_nuit");
                    break;
                }
            {
                Vector3 fwd = Player.forward; fwd.y = 0f; fwd.Normalize();
                Vector3 wp = Player.position + Quaternion.Euler(0f, 25f, 0f) * fwd * 40f;
                var a = AlienTrooper.Spawn(null, W.Ground(wp.x, wp.z), Player.position + Vector3.up * 1.6f, 1f, false);
                var eye = Art.Emissive(new Color(1f, 0.9f, 0.5f), new Color(4f, 3f, 1f));
                for (int s = -1; s <= 1; s += 2) Art.Prim(PrimitiveType.Sphere, "Eye", a.transform, eye, new Vector3(s * 0.11f, 0.98f, 0.28f), Vector3.one * 0.06f);
                LookAt(a.transform.position + Vector3.up * 0.8f);
                yield return Wait(1.2f);
                yield return Shot("silhouette_nuit");
                Destroy(a.gameObject);
            }
            d.dayTime = 0.42f;

            // compass + objective HUD, then the notebook
            foreach (var p in Places.All) if (!d.places.Contains(p.id) && p.kind != PlaceKind.Wreck) d.places.Add(p.id);
            foreach (var id in new[] { "footprints", "silhouette", "glyph1", "glyph2", "gate0", "don_mask", "don_pottery" }) if (!d.clues.Contains(id)) d.clues.Add(id);
            d.objective = 7;
            d.flagPlanted = true;
            d.beacons.Add(W.Ground(W.ShipPos.x + 80f, W.ShipPos.z + 40f));
            motor.Teleport(W.SpawnPos, 0f);
            yield return Wait(1.5f);
            LookAt(W.ShipPos + new Vector3(0f, 2f, 200f), 6f);
            yield return Wait(1f);
            yield return Shot("boussole_objectif");
            Journal.I.OpenTab(0); yield return Wait(1.5f); yield return Shot("carte");
            Journal.I.OpenTab(1); yield return Wait(0.8f); yield return Shot("carnet_objectifs");
            Journal.I.OpenTab(2); yield return Wait(0.8f); yield return Shot("carnet_anomalies");
            Journal.I.Close();
            yield return Wait(0.5f);

            // the ending
            d.co2 = 150f; d.o2 = 420f; d.n2 = 1400f; d.h2o = 160f; d.nukeHeat = 40f;
            d.won = true; d.endingSeen = false;
            EndingSequence.Begin();
            yield return Wait(4.2f); yield return Shot("fin_visiere");
            yield return Wait(6f); yield return Shot("fin_casque_retire");
            yield return Wait(12.5f); yield return Shot("fin_encercle_1");
            yield return Wait(3f); yield return Shot("fin_encercle_2");
            yield return Wait(4f); yield return Shot("fin_lasers");
            yield return Wait(16f); yield return Shot("generique");
            yield return Wait(1f);
            Application.Quit();
        }
    }
}
