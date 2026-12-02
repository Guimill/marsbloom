using System.Collections;
using UnityEngine;

namespace MarsBloom
{
    /// When the suit's survival runs out: the commander dies. The body falls where it stood (a ragdoll, in the
    /// colours of the suit it wore) and stays there for good; the view drifts away from it, the screen goes
    /// dark, five sols go by, and the UN sends a replacement who lands in a capsule beside the lander and takes
    /// over (the game goes on, five sols later).
    public static class Death
    {
        public static bool Running { get; private set; }
        public const int SolsLost = 5;

        static readonly string[] Names =
        {
            "Cdt. Élise Marchand", "Cdt. Kenji Arai", "Cdt. Amara Diallo", "Cdt. Tomás Herrera", "Cdt. Ingrid Solberg",
            "Cdt. Yusuf Kaya", "Cdt. Mei Lin", "Cdt. Rafael Duarte", "Cdt. Nadia Benali", "Cdt. Oskar Lindqvist",
            "Cdt. Priya Raman", "Cdt. Malik Osei",
        };
        public static string Name(int n) => Names[(Mathf.Max(1, n) - 1) % Names.Length] + (n > Names.Length ? $" {n / Names.Length + 1}" : "");
        public static string Current => Name(Game.I ? Game.I.Data.commander : 1);

        public static void Begin(PlayerMotor motor, string cause)
        {
            if (Running || !motor) return;
            motor.Dying = true;
            motor.StartCoroutine(Sequence(motor, cause));
        }

        static IEnumerator Sequence(PlayerMotor motor, string cause)
        {
            Running = true;
            var d = Game.I.Data;
            string who = Current;
            int sol = d.sol;
            if (FuelNetwork.Carrying >= 0) FuelNetwork.DropCable();
            if (motor.Vehicle) motor.Vehicle.GetOff();          // falls off the rover where it stands
            if (Journal.I && Journal.I.IsOpen) Journal.I.Close();
            if (ShipMenu.I && ShipMenu.I.IsOpen) ShipMenu.I.Close();
            UI.Cinematic = true;
            UI.UpdateCursor();

            // ---- the view leaves the helmet (the camera stays where it was, the controller is put away at the
            // lander so it does not shove the body)
            var cam = Settings.GameCamera ? Settings.GameCamera : Camera.main;
            Transform camParent = cam ? cam.transform.parent : null;
            Vector3 camLocal = cam ? cam.transform.localPosition : Vector3.zero;
            Quaternion camLocalRot = cam ? cam.transform.localRotation : Quaternion.identity;
            var shake = cam ? cam.GetComponent<CameraFx>() : null;
            if (shake) shake.enabled = false;
            if (cam) cam.transform.SetParent(null, true);
            Vector3 fwd = motor.transform.forward;
            var rec = new FallenAstronaut { name = who, sol = sol, cause = cause, suit = Suits.Worn.id, pos = motor.transform.position, yaw = motor.transform.eulerAngles.y };
            motor.Teleport(World.I.Builder.SpawnPos, 0f);

            // ---- the body falls where the astronaut stood: a stagger forward, onto the knees, then down
            d.fallen.Add(rec);
            // the UN keeps a fifth of the money; the tools stay on the body (unless an earlier body still has them)
            int lostCredits = Mathf.RoundToInt(d.credits * 0.2f), lostGrants = Mathf.RoundToInt(d.subsidies * 0.2f);
            d.credits -= lostCredits;
            d.subsidies -= lostGrants;
            bool toolsLeft = false;
            if (d.toolsBody < 0 && d.flagPlanted) { d.toolsBody = d.fallen.Count - 1; toolsLeft = true; }
            var body = SpawnBody(rec, false);
            var chest = body.Rig.bodies.Count > 1 ? body.Rig.bodies[1] : null;
            foreach (var rb in body.Rig.bodies) rb.linearVelocity = fwd * 0.6f;
            if (chest) chest.AddForce(fwd * 60f + Vector3.down * 20f, ForceMode.Impulse);
            Sfx.Play(Sfx.Exhale, 0.9f, 0f);
            Vector3 from = cam ? cam.transform.position : Vector3.zero;
            Quaternion fromRot = cam ? cam.transform.rotation : Quaternion.identity;
            var fade = Overlay(out var black, out var text);
            float yaw0 = motor.transform.eulerAngles.y + 150f;
            for (float t = 0f; t < 6f; t += Time.unscaledDeltaTime)
            {
                if (cam)
                {
                    Vector3 c = body.Centre;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 3f));
                    Vector3 orbit = c + Quaternion.Euler(0f, yaw0 + t * 9f, 0f) * new Vector3(0f, 0f, 3.6f + t * 0.5f) + Vector3.up * (1.6f + t * 0.45f);
                    cam.transform.position = Vector3.Lerp(from, orbit, k);
                    cam.transform.rotation = Quaternion.Slerp(fromRot, Quaternion.LookRotation(c - cam.transform.position), k);
                }
                black.color = new Color(0f, 0f, 0f, Mathf.Clamp01((t - 3.8f) / 2.2f));
                yield return null;
            }
            black.color = Color.black;

            // ---- five sols later
            yield return Say(text, (L.En ? $"{who} died on sol {sol},\n{cause}." : $"{who} est mort au sol {sol},\n{cause}."), new Color(1f, 0.45f, 0.38f), 3.2f);
            int skippedFrom = d.sol;
            d.sol += SolsLost;
            d.dayTime = 0.3f;
            if (d.suitOnline) Game.I.AddErgols(Game.ShipErgolsPerSol * SolsLost);       // the lander's plant kept running
            d.commander++;
            string next = Current;
            yield return Say(text, (L.En ? $"{SolsLost} sols later…" : $"{SolsLost} sols plus tard…"), UI.Text, 2.2f);
            yield return Say(text, (L.En ? $"The UN sends a replacement.\n<size=26><color=#ffcc80>{next}</color> takes command of the base.</size>" : $"L'ONU envoie un remplaçant.\n<size=26><color=#ffcc80>{next}</color> prend le commandement de la base.</size>"), UI.Text, 3.2f);

            if (lostCredits > 0 || lostGrants > 0 || toolsLeft)
                yield return Say(text, L.T($"L'ONU retient 20 % pour le rapatriement :\n<size=26><color=#ffcc80>-{lostCredits} crédits du musée   ·   -{lostGrants} subventions</color></size>"
                                           + (toolsLeft ? $"\n<size=24>Les outils de {who} sont restés sur son corps. Va les chercher.</size>" : ""),
                                           $"The UN keeps 20 % for the repatriation:\n<size=26><color=#ffcc80>-{lostCredits} museum credits   ·   -{lostGrants} grants</color></size>"
                                           + (toolsLeft ? $"\n<size=24>{who}'s tools are still on the body. Go and get them.</size>" : "")), UI.Text, 3.6f);

            // ---- the replacement: lands in a capsule beside the lander
            if (cam)
            {
                cam.transform.SetParent(camParent, false);
                cam.transform.localPosition = camLocal;
                cam.transform.localRotation = camLocalRot;
            }
            if (shake) shake.enabled = true;
            if (ShipHatch.I) ShipHatch.I.OpenNow();
            var b = World.I.Builder;
            Vector3 spawn = b.SpawnPos;
            // the capsule's opened petals reach ~6 m from its centre: it lands 10 m away, behind the new commander
            // (who walked out of it and turns towards the base), so no petal fills the view
            Vector3 capsuleAt = b.Ground(spawn.x + 12f, spawn.z - 6f);
            ArrivalCapsule(capsuleAt);
            Vector3 standAt = b.Ground(spawn.x + 3.2f, spawn.z - 1.5f);
            Vector3 toBase = new Vector3(spawn.x - standAt.x, 0f, spawn.z - standAt.z);
            float faceYaw = toBase.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toBase).eulerAngles.y + 35f : 15f;
            motor.Teleport(standAt + Vector3.up * 0.2f, faceYaw);
            motor.Revive();
            d.suitErgols = -1f;
            Game.I.Save();

            for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime) { black.color = new Color(0f, 0f, 0f, 1f - t / 1.8f); yield return null; }
            Object.Destroy(fade);
            UI.Cinematic = false;
            UI.UpdateCursor();
            Running = false;
            Game.I.ShowBanner($"SOL {d.sol} · {next.ToUpperInvariant()}", (L.En ? $"{who} rests where they fell. The base carries on." : $"{who} repose à l'endroit de sa chute. La base continue."), UI.Orange);
            if (Rover.I) Rover.I.Say((L.En ? $"Beep… Welcome, {next}. I'm PIP. I won't forget {who}. The base is waiting for you." : $"Bip… Bienvenue, {next}. Je suis PIP. Je n'oublierai pas {who}. La base vous attend."));
        }

        static IEnumerator Say(UnityEngine.UI.Text text, string s, Color c, float hold)
        {
            text.text = s;
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime) { text.color = new Color(c.r, c.g, c.b, t / 0.8f); yield return null; }
            yield return new WaitForSecondsRealtime(hold);
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) { text.color = new Color(c.r, c.g, c.b, 1f - t / 0.6f); yield return null; }
            text.text = "";
        }

        static GameObject Overlay(out UnityEngine.UI.Image black, out UnityEngine.UI.Text text)
        {
            var canvas = HUD.CreateCanvas("Death", 45);
            black = UI.Panel(canvas.transform, "Black", new Color(0f, 0f, 0f, 0f));
            black.sprite = null;
            black.rectTransform.Stretch();
            text = UI.Label(canvas.transform, "", 34, UI.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Stretch(200f, 0f, 200f, 0f);
            text.color = Color.clear;
            return canvas.gameObject;
        }

        /// The capsule the replacement came in: open, beside the lander; it sinks into the regolith a while later.
        static void ArrivalCapsule(Vector3 at)
        {
            var go = new GameObject("ArrivalCapsule");
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var parts = Toy.Capsule(1, go.transform);
            if (parts.shield) Object.Destroy(parts.shield.gameObject);
            for (int i = 0; i < parts.petals.Length; i++) parts.petals[i].localRotation = parts.petalYaw[i] * Quaternion.Euler(96f, 0f, 0f);
            go.AddComponent<Sinker>();
        }

        class Sinker : MonoBehaviour
        {
            float t;
            Vector3 p0;
            void Start() => p0 = transform.position;
            void Update()
            {
                t += Time.deltaTime;
                if (t < 45f) return;
                float k = (t - 45f) / 4f;
                transform.position = p0 - Vector3.up * 2.5f * k * k;
                if (k >= 1f) Destroy(gameObject);
            }
        }

        // ------------------------------------------------------------------ the bodies

        /// Every commander who fell, where they fell (on load).
        public static void SpawnAll()
        {
            if (!Game.I) return;
            // bodies an earlier version sent to the corner of the map (their real place was lost): removed
            Game.I.Data.fallen.RemoveAll(f => f.pos.x < 20f && f.pos.z < 20f);
            foreach (var f in Game.I.Data.fallen) SpawnBody(f, true);
        }

        static FallenBody SpawnBody(FallenAstronaut rec, bool lyingAlready)
        {
            var rig = Toy.Astronaut(Suits.Get(rec.suit), null, true);
            var root = rig.root;
            root.name = "Fallen_" + rec.name;
            if (lyingAlready)
            {
                // back from a save (rec.pos is where its pelvis came to rest): lying on its back, it only settles a little
                var rot = Quaternion.Euler(-85f, rec.yaw, 0f);
                root.SetPositionAndRotation(rec.pos + Vector3.up * 0.3f - rot * new Vector3(0f, 0.95f, 0f), rot);
            }
            else root.SetPositionAndRotation(rec.pos, Quaternion.Euler(0f, rec.yaw, 0f));
            // the parts were built at the world's origin: hand the new pose to the physics now (otherwise the
            // first physics step still sees them in the corner of the map)
            Physics.SyncTransforms();
            var body = root.gameObject.AddComponent<FallenBody>();
            body.Rig = rig;
            body.Record = rec;
            // back from a save with its resting pose: every part exactly where it lay, frozen
            if (lyingAlready && rec.partPos.Count == rig.bodies.Count && rec.partRot.Count == rig.bodies.Count)
            {
                for (int i = 0; i < rig.bodies.Count; i++)
                {
                    var rb = rig.bodies[i];
                    rb.transform.SetPositionAndRotation(rec.partPos[i], rec.partRot[i]);
                    rb.isKinematic = true;
                }
                Physics.SyncTransforms();
                body.Freeze(false);
            }
            return body;
        }
    }

    /// A fallen commander's body: settles (ragdoll), then freezes in place; [E] to pay one's respects.
    public class FallenBody : MonoBehaviour, IInteractable
    {
        [System.NonSerialized] public Toy.AstronautRig Rig;
        public FallenAstronaut Record;
        float age;
        bool frozen;
        int physicsSteps;

        public Vector3 Centre => Rig != null && Rig.bodies.Count > 1 && Rig.bodies[1] ? Rig.bodies[1].worldCenterOfMass : transform.position;

        public string Prompt => Record == null ? "" : HasTools
            ? L.T($"{Record.name} — ses outils sont là  ·  [E] récupérer les outils", $"{Record.name} — the tools are here  ·  [E] take the tools back")
            : (L.En ? $"{Record.name} — died on sol {Record.sol}, {Record.cause}  ·  [E] kick" : $"{Record.name} — mort au sol {Record.sol}, {Record.cause}  ·  [E] coup de pied");
        public bool HoldToUse => false;
        public float HoldDuration => 0f;

        /// Is this the body the tools were left on?
        public bool HasTools => Record != null && Game.I && Game.I.Data.toolsBody >= 0
                                && Game.I.Data.toolsBody < Game.I.Data.fallen.Count && Game.I.Data.fallen[Game.I.Data.toolsBody] == Record;

        public void Interact()
        {
            if (HasTools)
            {
                Game.I.Data.toolsBody = -1;
                Sfx.Play(Sfx.Clink, 0.5f, 0.1f);
                Sfx.Play(Sfx.Found, 0.5f, 0f);
                Game.I.Notify(L.T($"Tu récupères les outils de {Record.name}. Merci, commandant.", $"You take back {Record.name}'s tools. Thank you, commander."), UI.Gold);
                Game.I.RaiseChanged();
                Game.I.Save();
                return;
            }
            Kick();
        }

        static bool pipSawIt;

        /// [E]: a kick. The ragdoll wakes up, flies a little, settles again (and keeps its new pose).
        void Kick()
        {
            if (Rig == null || Rig.bodies.Count == 0) return;
            var from = ToolBelt.I ? ToolBelt.I.transform.position : transform.position - transform.forward;
            Vector3 dir = Centre - from; dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : transform.forward;
            foreach (var rb in Rig.bodies)
            {
                if (!rb) continue;
                rb.isKinematic = false;
                var cf = rb.GetComponent<ConstantForce>();
                if (cf) cf.enabled = true;
            }
            frozen = false;
            age = 0f;
            physicsSteps = 3;
            var hit = Rig.bodies.Count > 1 && Rig.bodies[1] ? Rig.bodies[1] : Rig.bodies[0];
            hit.AddForce(dir * 55f + Vector3.up * 28f, ForceMode.Impulse);
            Sfx.Play(Sfx.Thud, 0.75f, 0.15f);
            Juice.Dust(Centre, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.6f), 6, 1f);
            Juice.Shake(0.03f, 0.1f);
            if (!pipSawIt && Rover.I && (Rover.I.transform.position - Centre).sqrMagnitude < 25f * 25f)
            {
                pipSawIt = true;
                Rover.I.Say(L.T("Bip… Je n'ai rien vu. Je regardais un caillou. Un très beau caillou.", "Beep… I saw nothing. I was looking at a rock. A very nice rock."));
            }
        }

        /// A safety net under the ragdoll: no part may sink below the terrain (the heightfield only stops what
        /// comes from above; a joint can snap a limb under it).
        void FixedUpdate()
        {
            if (frozen || Rig == null || !World.I) return;
            if (++physicsSteps < 3) return;            // let the physics take the spawn pose first
            var b = World.I.Builder;
            foreach (var rb in Rig.bodies)
            {
                if (!rb || rb.isKinematic) continue;
                var col = rb.GetComponent<CapsuleCollider>();
                float r = col ? col.radius : 0.1f;
                Vector3 c = rb.worldCenterOfMass;
                float g = b.Ground(c.x, c.z).y;
                if (c.y < g + r * 0.8f)
                {
                    rb.position += Vector3.up * (g + r - c.y);
                    var v = rb.linearVelocity;
                    if (v.y < 0f) v.y = 0f;
                    rb.linearVelocity = v * 0.6f;
                }
            }
        }

        void Update()
        {
            if (frozen || Rig == null) return;
            age += Time.deltaTime;
            bool still = age > 3f;
            foreach (var rb in Rig.bodies) if (rb && rb.linearVelocity.sqrMagnitude > 0.01f) { still = false; break; }
            if (!still && age < 12f) return;
            Freeze(true);
        }

        /// Settled: no more physics; remember the pose it lies in (saved with the game).
        public void Freeze(bool record)
        {
            foreach (var rb in Rig.bodies) if (rb) { rb.isKinematic = true; var cf = rb.GetComponent<ConstantForce>(); if (cf) cf.enabled = false; }
            frozen = true;
            if (!record || Record == null) return;
            if (Rig.bodies.Count > 0 && Rig.bodies[0]) Record.pos = Rig.bodies[0].position;
            Record.partPos.Clear();
            Record.partRot.Clear();
            foreach (var rb in Rig.bodies)
            {
                Record.partPos.Add(rb ? rb.transform.position : Vector3.zero);
                Record.partRot.Add(rb ? rb.transform.rotation : Quaternion.identity);
            }
        }
    }
}
