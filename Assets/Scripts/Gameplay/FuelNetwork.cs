using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The ergols network, laid by hand, always with [E]: the player takes a cable at the inlet under the lander or
    /// from a machine already plugged in (a cable relay too), walks it to another machine (32 m at most) and plugs it
    /// in. A machine only runs once it is plugged into the network (the living ones, trees and sprouts, excepted);
    /// the ergols then reach it down the cables, and it can feed other machines in turn. [E] held on a plugged
    /// machine pulls its cable out (and whatever was fed through it stops); [R] lets go of the cable in hand. The cables are saved (CableLink); their
    /// path is worked out on the ground, round the lander's legs, rocks and machines, and each machine gets a
    /// socket where its cable comes in.
    public class FuelNetwork : MonoBehaviour
    {
        public static FuelNetwork I;
        public const float Range = 32f;
        /// Centre of the cable inlet box at the foot of the lander (lander space, +Z = opposite the ramp).
        public static readonly Vector3 InletLocal = new Vector3(5.3f, 0f, 0f);          // the right flank, seen from the ramp
        public static readonly Quaternion InletRot = Quaternion.Euler(0f, 90f, 0f);    // its face looks away from the hull
        public const int Ship = 0;

        static readonly HashSet<Machine> linked = new HashSet<Machine>();
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        static readonly List<Machine> relays = new List<Machine>();       // plugged machines that can feed others
        static readonly Dictionary<string, List<Vector3>> pathCache = new Dictionary<string, List<Vector3>>();
        Transform cables;
        int signature = int.MinValue;
        float timer;

        public static void Ensure()
        {
            if (!I) I = new GameObject("FuelNetwork").AddComponent<FuelNetwork>();
        }

        /// Machines that must be plugged in to run (all but the living ones and the wind turbine).
        public static bool NeedsCable(ItemDef d) => d != null && d.id != "tree" && d.id != "sprout" && d.id != LunarRover.Id && d.id != BubbleTurbine.Id;

        /// Where a cable from `from` (the lander or a machine) comes out, and whether that source still has ergols to give.
        public static Vector3 SourcePoint(int from) => from == Ship ? InletWorld + Vector3.up * 0.42f : Find(from) ? Find(from).transform.position + Vector3.up * 0.35f : InletWorld;
        public static bool SourceAlive(int from) => from == Ship || Linked(Find(from));

        /// Hands the cable in hand over to something else that plugs it (the rover): returns where it comes from.
        public static int HandOver()
        {
            int from = Carrying;
            Carrying = -1;
            return from;
        }
        public static bool Uses(ItemDef d) => NeedsCable(d);
        public static bool Linked(Machine m) => m && linked.Contains(m);
        public static int ConnectedCount(string id) => counts.TryGetValue(id, out int n) ? n : 0;
        static List<CableLink> Links => Game.I.Data.cables;

        /// The cable feeding this machine (whether or not the network reaches it).
        public static bool HasFeed(Machine m) => m && Links.Exists(l => l.to == m.record.uid);

        public static Machine Find(int uid)
        {
            foreach (var m in Machine.All) if (m && m.record != null && m.record.uid == uid) return m;
            return null;
        }

        /// A connected refuelling station within r metres of p.
        public static bool StationNear(Vector3 p, float r)
        {
            foreach (var m in relays)
                if (m && m.def.id == "fuel_station" && Flat(m.transform.position - p) < r) return true;
            return false;
        }

        /// The nearest point a cable could come from for a machine placed at p (the lander or a plugged machine).
        public static bool Reach(Vector3 p, out Vector3 at)
        {
            at = default;
            float best = Range;
            bool ok = false;
            if (MarsBloom.Ship.Root)
            {
                Vector3 s = InletWorld;
                float d = Flat(s - p);
                if (d < best) { best = d; at = s; ok = true; }
            }
            foreach (var m in relays)
            {
                if (!m) continue;
                float d = Flat(m.transform.position - p);
                if (d < best) { best = d; at = m.transform.position; ok = true; }
            }
            return ok;
        }

        public static Vector3 InletWorld => MarsBloom.Ship.Root ? MarsBloom.Ship.Root.TransformPoint(InletLocal) : Vector3.zero;
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// Standing, active and fully unfolded (a machine still coming out of its capsule is not counted yet).
        static bool Ready(Machine m) => m && m.isActiveAndEnabled && m.record != null && NeedsCable(m.def) && Mathf.Abs(m.transform.localScale.y - 1f) < 0.001f;

        // ------------------------------------------------------------------ carrying a cable

        /// -1: no cable in hand; 0: a cable from the lander; otherwise the uid of the machine it comes from.
        public static int Carrying { get; private set; } = -1;
        LineRenderer carryLine;

        static Vector3 CarryOrigin => Carrying == Ship ? InletWorld : Find(Carrying) ? Find(Carrying).transform.position : InletWorld;
        static Transform Player => ToolBelt.I ? ToolBelt.I.transform : null;
        public static float CarryLength => Player ? Flat(Player.position - CarryOrigin) : 0f;

        public static bool CanTakeFrom(Machine m) => m && Linked(m) && NeedsCable(m.def) && HasFreePort(m.record.uid);

        /// Cables one source (the lander's inlet, a relay, a tank) can feed: four.
        public const int MaxCables = 4;
        public static int CablesFrom(int from)
        {
            int n = 0;
            foreach (var l in Links) if (l.from == from) n++;
            return n;
        }
        public static bool HasFreePort(int from) => CablesFrom(from) < MaxCables;

        public static void TakeCable(int from)
        {
            Ensure();
            if (!HasFreePort(from))
            {
                Sfx.Play(Sfx.Zap, 0.4f);
                Game.I.Notify(L.T($"Plus de prise libre : {MaxCables} câbles au maximum par point. Pose un relais pour aller plus loin.",
                                  $"No free socket: {MaxCables} cables at most per point. Place a relay to go further."), UI.Orange);
                return;
            }
            Carrying = from;
            Sfx.Play(Sfx.CableTake, 0.6f, 0.08f);
            Game.I.Notify(from == Ship ? (L.En ? $"Propellant cable in hand: pull it to a machine (32 m max) and [E] to plug it in. [R]: drop." : $"Câble d'ergols en main : tire-le jusqu'à une machine (32 m max) et [E] pour la brancher. [R] : lâcher.")
                : (L.En ? "Cable in hand from this machine: [E] on another machine to plug it in. [R]: drop." : "Câble en main depuis cette machine : [E] sur une autre machine pour la brancher. [R] : lâcher."), new Color(1f, 0.78f, 0.45f));
        }

        public static void DropCable(string why = null)
        {
            if (Carrying < 0) return;
            Carrying = -1;
            Sfx.Play(Sfx.Swish, 0.4f, 0.1f);
            if (why != null) Game.I.Notify(why, UI.Orange);
        }

        /// What [E] on machine m would do with the cable in hand (null: nothing to say).
        public static string PlugPrompt(Machine m)
        {
            if (Carrying < 0 || !m) return null;
            if (!NeedsCable(m.def)) return (L.En ? "A plant doesn't need a cable" : "Une plante n'a pas besoin de câble");
            if (Carrying == m.record.uid) return (L.En ? "[E] Stow the cable" : "[E] Ranger le câble");
            if (HasFeed(m)) return UI.Col((L.En ? "Already plugged in" : "Déjà branchée"), UI.Green) + (L.En ? "  ·  [R] drop the cable" : "  ·  [R] lâcher le câble");
            if (WouldLoop(Carrying, m.record.uid)) return UI.Col((L.En ? "This machine already feeds the cable's source" : "Cette machine alimente déjà la source du câble"), UI.Red);
            float len = Flat(m.transform.position - CarryOrigin);
            return len > Range + 2f ? UI.Col((L.En ? $"Cable too short: {len:0} m (32 m max)" : $"Câble trop court : {len:0} m (32 m max)"), UI.Red) : (L.En ? $"[E] Plug the cable in here  <color=#ffcc80>({len:0} m)</color>" : $"[E] Brancher le câble ici  <color=#ffcc80>({len:0} m)</color>");
        }

        /// Would [E] plug the cable in hand into machine m?
        public static bool CanPlug(Machine m) =>
            Carrying >= 0 && m && NeedsCable(m.def) && Carrying != m.record.uid && !HasFeed(m) && !WouldLoop(Carrying, m.record.uid)
            && Flat(m.transform.position - CarryOrigin) <= Range + 2f;

        /// [E] on machine m with a cable in hand.
        public static void PlugInto(Machine m)
        {
            if (Carrying < 0 || !m) return;
            if (Carrying == m.record.uid) { DropCable(); return; }
            if (!NeedsCable(m.def) || HasFeed(m) || WouldLoop(Carrying, m.record.uid)) return;
            float len = Flat(m.transform.position - CarryOrigin);
            if (len > Range + 2f) { Sfx.Play(Sfx.Zap, 0.4f); return; }
            Links.Add(new CableLink { from = Carrying, to = m.record.uid });
            Carrying = -1;
            Sfx.Play(Sfx.CablePlug, 0.85f, 0.05f);
            Sfx.Play(Sfx.Hiss, 0.35f, 0.1f);
            Game.I.Notify((L.En ? $"{m.def.name} plugged into the propellant network" : $"{m.def.name} branchée au réseau d'ergols"), UI.Green);
            Game.I.Save();
            if (I) I.timer = 0f;
        }

        /// A machine destroyed: every cable to or from it is gone.
        public static void Forget(Machine m)
        {
            if (!m) return;
            int uid = m.record.uid;
            if (Carrying == uid) DropCable();
            int n = Links.RemoveAll(l => l.to == uid || l.from == uid);
            if (n > 0 && I) I.timer = 0f;
        }

        /// [R] on a plugged machine: pulls its cable out.
        public static void Unplug(Machine m)
        {
            if (!m) return;
            int n = Links.RemoveAll(l => l.to == m.record.uid);
            if (n == 0) return;
            Sfx.Play(Sfx.CableUnplug, 0.7f, 0.1f);
            Game.I.Notify((L.En ? $"{m.def.name} unplugged: it stops (and so does whatever it was feeding)." : $"{m.def.name} débranchée : elle s'arrête (et ce qu'elle alimentait aussi)."), UI.Orange);
            Game.I.Save();
            if (I) I.timer = 0f;
        }

        /// Would plugging `to` from `from` close a loop (to already feeds from, directly or not)?
        static bool WouldLoop(int from, int to)
        {
            int cur = from, guard = 0;
            while (cur != Ship && guard++ < 500)
            {
                if (cur == to) return true;
                var l = Links.Find(x => x.to == cur);
                if (l == null) return false;
                cur = l.from;
            }
            return false;
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            var d = Game.I.Data;
            if (!d.cablesIntro && !IntroSequence.Playing)
            {
                bool any = false;
                foreach (var m in d.machines) if (NeedsCable(GameDB.Item(m.id))) { any = true; break; }
                if (any && d.cables.Count == 0)
                {
                    d.cablesIntro = true;
                    Game.I.ShowBanner((L.En ? "PLUG IN YOUR MACHINES" : "BRANCHE TES MACHINES"), (L.En ? "A machine only runs when plugged into the propellant network: [E] on the propellant inlet, on the lander's right flank, to take a cable." : "Une machine ne tourne que branchée au réseau d'ergols : [E] sur la prise d'ergols, sur le flanc droit du vaisseau, pour prendre un câble."), new Color(1f, 0.78f, 0.45f));
                }
            }

            // the cable in hand: drops off when pulled too far, [R] lets it go
            if (Carrying >= 0)
            {
                if (Carrying != Ship && !Find(Carrying)) DropCable();
                else if (CarryLength > Range + 6f) DropCable((L.En ? $"The cable came loose: too far ({Range:0} m max)." : $"Le câble s'est décroché : trop loin ({Range:0} m max)."));
                else if (Input.GetKeyDown(KeyCode.R) && !UI.Blocking && ToolBelt.I && !(ToolBelt.I.Target is ISecondaryInteractable)) DropCable();
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.5f;
            int h = MarsBloom.Ship.Root ? 17 : 3;
            unchecked
            {
                foreach (var m in Machine.All)
                {
                    if (!Ready(m)) continue;
                    var p = m.transform.position;
                    h = h * 31 + m.record.uid; h = h * 31 + Mathf.RoundToInt(p.x * 4f); h = h * 31 + Mathf.RoundToInt(p.z * 4f);
                }
                foreach (var l in d.cables) { h = h * 31 + l.from; h = h * 31 + l.to * 7; }
            }
            if (h != signature) { signature = h; Rebuild(); }
        }

        void LateUpdate()
        {
            // the cable in hand: from its plug, along the ground, up to the astronaut's hip
            if (Carrying < 0 || !Player || UI.Title)
            {
                if (carryLine) carryLine.enabled = false;
                return;
            }
            if (!carryLine)
            {
                var go = new GameObject("CableInHand");
                go.transform.SetParent(transform, false);
                carryLine = go.AddComponent<LineRenderer>();
                carryLine.sharedMaterial = Toy.CableMaterial;
                carryLine.widthMultiplier = 0.085f;
                carryLine.numCapVertices = 2;
                carryLine.numCornerVertices = 2;
                carryLine.useWorldSpace = true;
                carryLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            carryLine.enabled = true;
            Vector3 a = Carrying == Ship ? InletWorld + Vector3.up * 0.42f : CarryOrigin + Vector3.up * 0.35f;
            Vector3 hip = Player.position + Player.right * 0.22f + Vector3.up * 0.95f;
            var b = World.I.Builder;
            float len = Flat(hip - a);
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.8f), 3, 60);
            carryLine.positionCount = n + 1;
            bool taut = len > Range;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                Vector3 p = Vector3.Lerp(a, hip, u);
                float g = b.Ground(p.x, p.z).y + 0.05f;
                // lies on the ground, rises to the hand in the last metre and a half (straight when pulled taut)
                float rise = Mathf.Clamp01(1f - (1f - u) * len / 1.5f), start = Mathf.Clamp01(1f - u * len / 0.8f);
                p.y = taut ? Mathf.Lerp(Mathf.Max(g, p.y), p.y, 0.6f) : Mathf.Max(g, Mathf.Lerp(g, hip.y, rise * rise), Mathf.Lerp(g, a.y, start));
                carryLine.SetPosition(i, p);
            }
            carryLine.startColor = carryLine.endColor = taut ? new Color(1f, 0.5f, 0.4f) : Color.white;
        }

        // ------------------------------------------------------------------ the network

        /// Works out what the lander reaches through the cables, and lays every cable on the ground.
        void Rebuild()
        {
            linked.Clear();
            counts.Clear();
            relays.Clear();
            if (cables) Destroy(cables.gameObject);
            cables = new GameObject("Cables").transform;
            cables.SetParent(transform, false);
            if (!MarsBloom.Ship.Root) return;

            var byUid = new Dictionary<int, Machine>();
            foreach (var m in Machine.All) if (Ready(m)) byUid[m.record.uid] = m;

            // what the lander feeds, through the cables (a tree: one feed per machine)
            var frontier = new Queue<int>();
            frontier.Enqueue(Ship);
            var seen = new HashSet<int> { Ship };
            while (frontier.Count > 0)
            {
                int cur = frontier.Dequeue();
                foreach (var l in Links)
                {
                    if (l.from != cur || seen.Contains(l.to) || !byUid.TryGetValue(l.to, out var m)) continue;
                    seen.Add(l.to);
                    linked.Add(m);
                    relays.Add(m);
                    counts[m.def.id] = ConnectedCount(m.def.id) + 1;
                    frontier.Enqueue(l.to);
                }
            }

            // every cable laid (fed or not: a cable from an unplugged machine stays on the ground, dark)
            foreach (var l in Links)
            {
                if (!byUid.TryGetValue(l.to, out var to)) continue;
                Machine from = null;
                if (l.from != Ship && !byUid.TryGetValue(l.from, out from)) continue;
                Vector3 toCentre = to.transform.position;
                Vector3 a = from ? Plug(from, toCentre, cables, out _) : ShipPlug(toCentre);
                Vector3 b = Plug(to, a, cables, out _);
                string key = $"{l.from}>{l.to}:{a.x:0.0},{a.z:0.0}:{b.x:0.0},{b.z:0.0}";
                if (!pathCache.TryGetValue(key, out var path))
                    pathCache[key] = path = CablePath.Find(a, b, from ? from.transform : MarsBloom.Ship.Root, to.transform);
                var root = new GameObject($"Cable_{l.from}_{l.to}").transform;
                root.SetParent(cables, false);
                var line = Toy.Cable(root, path, l.from * 977 + l.to * 131);
                bool fed = l.from == Ship || (from && linked.Contains(from));
                if (fed && line.Count > 1) root.gameObject.AddComponent<CableFlow>().Init(line);
            }
        }

        /// The inlet box socket facing `toward` (world).
        static Vector3 ShipPlug(Vector3 toward)
        {
            var sockets = new[] { InletRot * new Vector3(-0.52f, 0.42f, 0.1f), InletRot * new Vector3(0.52f, 0.42f, 0.1f), InletRot * new Vector3(-0.25f, 0.42f, 0.37f), InletRot * new Vector3(0.25f, 0.42f, 0.37f) };
            return BestSocket(MarsBloom.Ship.Root, InletLocal, sockets, toward, out _);
        }

        /// Where a cable coming from `toward` plugs into machine m: one of its own sockets (network parts), or a
        /// socket box fitted on its body on that side (built under `parent`).
        static Vector3 Plug(Machine m, Vector3 toward, Transform parent, out Vector3 outward)
        {
            var t = m.transform;
            switch (m.def.id)
            {
                case "cable_relay": return BestSocket(t, Vector3.zero, Radial(0.38f, 0.27f), toward, out outward);
                case "fuel_tank": return BestSocket(t, Vector3.zero, Radial(0.36f, 0.25f), toward, out outward);
                case "fuel_station": return BestSocket(t, Vector3.zero, new[] { new Vector3(-0.15f, 0.16f, 0.55f), new Vector3(0.15f, 0.16f, 0.55f) }, toward, out outward);
            }
            // a machine: find its body on that side (a ray from outside onto its own colliders) and fit a socket box there
            Vector3 c = t.position, dir = toward - c;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : -t.forward;
            float g0 = World.I ? World.I.Builder.Ground(c.x, c.z).y : c.y;
            float y = g0 + 0.38f;
            float far = m.FootRadius * 2f + 2f;
            Vector3 from = new Vector3(c.x, y, c.z) + dir * far;
            Vector3 surface = new Vector3(c.x, y, c.z) + dir * m.FootRadius, normal = dir;
            float best = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(from, -dir, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(t) || hit.distance >= best) continue;
                best = hit.distance;
                surface = hit.point;
                normal = new Vector3(hit.normal.x, 0f, hit.normal.z);
                normal = normal.sqrMagnitude > 1e-4f ? normal.normalized : dir;
            }
            outward = normal;
            if (parent) Toy.CableSocket(parent, surface, normal);
            return surface + normal * 0.2f;
        }

        static Vector3[] Radial(float r, float y)
        {
            var s = new Vector3[4];
            for (int i = 0; i < 4; i++) { float a = i * 90f * Mathf.Deg2Rad; s[i] = new Vector3(Mathf.Sin(a) * r, y, -Mathf.Cos(a) * r); }
            return s;
        }

        static Vector3 BestSocket(Transform t, Vector3 offset, Vector3[] sockets, Vector3 toward, out Vector3 outward)
        {
            Vector3 best = t.TransformPoint(offset + sockets[0]);
            float bd = float.MinValue;
            Vector3 centre = t.TransformPoint(offset);
            Vector3 want = toward - centre; want.y = 0f;
            outward = Vector3.forward;
            foreach (var s in sockets)
            {
                Vector3 w = t.TransformPoint(offset + s);
                Vector3 o = w - centre; o.y = 0f;
                float d = Vector3.Dot(o.normalized, want.normalized);
                if (d > bd) { bd = d; best = w; outward = o.normalized; }
            }
            return best;
        }

        /// Glowing beads sliding along a fed cable, from the lander outwards, while there are ergols in the reserve.
        class CableFlow : MonoBehaviour
        {
            static Material bead;
            readonly List<Vector3> pts = new List<Vector3>();
            float[] cum;
            float length, offset;
            Transform[] beads;

            public void Init(List<Vector3> line)
            {
                pts.AddRange(line);
                cum = new float[pts.Count];
                for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
                length = cum[cum.Length - 1];
                if (!bead) bead = Toy.Glow(new Color(1f, 0.62f, 0.25f), 3.2f);
                int n = Mathf.Max(1, Mathf.RoundToInt(length / 6f));
                beads = new Transform[n];
                for (int i = 0; i < n; i++)
                {
                    var b = Toy.Ball(transform, bead, pts[0], new Vector3(0.1f, 0.1f, 0.1f));
                    b.name = "ErgolsPulse";
                    Art.NoShadows(b);
                    beads[i] = b.transform;
                }
                offset = Random.value * 6f;
            }

            void Update()
            {
                if (beads == null || length <= 0f) return;
                bool on = Game.I && Game.I.Data.hydrogen > 0.01f;
                offset += Time.deltaTime * 2.4f;
                float gap = length / beads.Length;
                for (int i = 0; i < beads.Length; i++)
                {
                    if (beads[i].gameObject.activeSelf != on) beads[i].gameObject.SetActive(on);
                    if (!on) continue;
                    beads[i].position = At(Mathf.Repeat(offset + i * gap, length));
                }
            }

            Vector3 At(float s)
            {
                int lo = 0, hi = cum.Length - 1;
                while (hi - lo > 1) { int mid = (lo + hi) / 2; if (cum[mid] < s) lo = mid; else hi = mid; }
                float seg = cum[hi] - cum[lo];
                return Vector3.Lerp(pts[lo], pts[hi], seg > 1e-5f ? (s - cum[lo]) / seg : 0f);
            }
        }
    }

    /// The cable inlet under the lander: [E] takes a cable (or puts back the one in hand).
    public class CableInlet : MonoBehaviour, IInteractable, ICableKeys
    {
        public void CableKeys(System.Collections.Generic.List<(string key, string label)> k)
        {
            if (FuelNetwork.Carrying >= 0) k.Add(("E", L.T("ranger le câble", "stow the cable")));
            else if (FuelNetwork.HasFreePort(FuelNetwork.Ship)) k.Add(("E", L.T("prendre un câble", "take a cable")));
        }

        public string Prompt
        {
            get
            {
                if (FuelNetwork.Carrying >= 0) return L.En ? "[E] Stow the cable" : "[E] Ranger le câble";
                int n = FuelNetwork.CablesFrom(FuelNetwork.Ship);
                string count = UI.Col(L.T($"câbles {n}/{FuelNetwork.MaxCables}", $"cables {n}/{FuelNetwork.MaxCables}"), n < FuelNetwork.MaxCables ? UI.Text : UI.Orange);
                return n < FuelNetwork.MaxCables
                    ? L.T($"Prise d'ergols du vaisseau — [E] Prendre un câble ({FuelNetwork.Range:0} m)  ·  {count}", $"Lander propellant inlet — [E] Take a cable ({FuelNetwork.Range:0} m)  ·  {count}")
                    : L.T($"Prise d'ergols du vaisseau — toutes les prises sont prises  ·  {count}  ·  pose un relais", $"Lander propellant inlet — every socket is taken  ·  {count}  ·  place a relay");
            }
        }
        public bool HoldToUse => false;
        public float HoldDuration => 0f;

        public void Interact()
        {
            if (FuelNetwork.Carrying >= 0) FuelNetwork.DropCable();
            else FuelNetwork.TakeCable(FuelNetwork.Ship);
        }
    }

    /// The path of a cable on the ground between two plugs: round the lander's hull and legs, rocks, props and
    /// machines (A* on a half-metre grid, then pulled straight where it can and rounded at the corners).
    public static class CablePath
    {
        const float Cell = 0.5f, Clear = 0.42f;

        public static List<Vector3> Find(Vector3 a, Vector3 b, Transform ignoreA, Transform ignoreB)
        {
            var straight = new List<Vector3> { a, b };
            memo.Clear();
            Vector2 fa = new Vector2(a.x, a.z), fb = new Vector2(b.x, b.z);
            if (Vector2.Distance(fa, fb) < 0.5f) return straight;
            Vector2 min = Vector2.Min(fa, fb) - Vector2.one * 9f, max = Vector2.Max(fa, fb) + Vector2.one * 9f;
            int w = Mathf.Clamp(Mathf.CeilToInt((max.x - min.x) / Cell), 2, 170), h = Mathf.Clamp(Mathf.CeilToInt((max.y - min.y) / Cell), 2, 170);
            var state = new sbyte[w * h];          // 0 unknown, 1 free, 2 blocked
            int Idx(int x, int y) => y * w + x;
            Vector2 Pos(int x, int y) => min + new Vector2((x + 0.5f) * Cell, (y + 0.5f) * Cell);
            (int, int) CellOf(Vector2 p) => (Mathf.Clamp(Mathf.FloorToInt((p.x - min.x) / Cell), 0, w - 1), Mathf.Clamp(Mathf.FloorToInt((p.y - min.y) / Cell), 0, h - 1));
            var (sx, sy) = CellOf(fa);
            var (gx, gy) = CellOf(fb);
            bool Free(int x, int y)
            {
                int i = Idx(x, y);
                if (state[i] == 0) state[i] = (sbyte)(Blocked(Pos(x, y), ignoreA, ignoreB, fa, fb) ? 2 : 1);
                return state[i] == 1;
            }

            // A*
            var gCost = new float[w * h];
            var parent = new int[w * h];
            for (int i = 0; i < gCost.Length; i++) { gCost[i] = float.MaxValue; parent[i] = -1; }
            var open = new SortedSet<(float f, int i)>();
            int start = Idx(sx, sy), goal = Idx(gx, gy);
            gCost[start] = 0f;
            open.Add((Vector2.Distance(fa, fb), start));
            var closed = new HashSet<int>();
            bool found = false;
            int guard = 0;
            while (open.Count > 0 && guard++ < 40000)
            {
                var cur = open.Min;
                open.Remove(cur);
                int ci = cur.i;
                if (ci == goal) { found = true; break; }
                if (!closed.Add(ci)) continue;
                int cx = ci % w, cy = ci / w;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int ni = Idx(nx, ny);
                        if (closed.Contains(ni)) continue;
                        if (ni != goal && !Free(nx, ny)) continue;
                        if (dx != 0 && dy != 0 && (!Free(cx + dx, cy) || !Free(cx, cy + dy))) continue;    // no corner cutting
                        float ng = gCost[ci] + ((dx != 0 && dy != 0) ? 1.4142f : 1f) * Cell;
                        if (ng >= gCost[ni]) continue;
                        if (gCost[ni] < float.MaxValue) open.Remove((gCost[ni] + Vector2.Distance(Pos(nx, ny), fb), ni));
                        gCost[ni] = ng;
                        parent[ni] = ci;
                        open.Add((ng + Vector2.Distance(Pos(nx, ny), fb), ni));
                    }
            }
            if (!found) return straight;

            var cells = new List<Vector2>();
            for (int i = goal; i != -1 && i != start; i = parent[i]) cells.Add(Pos(i % w, i / w));
            cells.Reverse();
            var pts = new List<Vector2> { fa };
            pts.AddRange(cells);
            pts[pts.Count - 1] = fb;

            // pull straight where the way is clear (greedy: as far ahead as the line stays clear)
            var pulled = new List<Vector2> { pts[0] };
            int k = 0;
            while (k < pts.Count - 1)
            {
                int far = k + 1;
                for (int j = k + 2; j < pts.Count; j++)
                {
                    if (!ClearLine(pts[k], pts[j], ignoreA, ignoreB, fa, fb)) break;
                    far = j;
                }
                pulled.Add(pts[far]);
                k = far;
            }
            memo.Clear();
            // round the corners (Chaikin), keeping the two plugs
            for (int it = 0; it < 2 && pulled.Count > 2; it++)
            {
                var sm = new List<Vector2> { pulled[0] };
                for (int i = 0; i < pulled.Count - 1; i++)
                {
                    sm.Add(Vector2.Lerp(pulled[i], pulled[i + 1], 0.25f));
                    sm.Add(Vector2.Lerp(pulled[i], pulled[i + 1], 0.75f));
                }
                sm.Add(pulled[pulled.Count - 1]);
                sm.RemoveAt(1); sm.RemoveAt(sm.Count - 2);
                pulled = sm;
            }
            var result = new List<Vector3>();
            for (int i = 0; i < pulled.Count; i++)
            {
                float y = i == 0 ? a.y : i == pulled.Count - 1 ? b.y : 0f;
                result.Add(new Vector3(pulled[i].x, y, pulled[i].y));
            }
            result[0] = a;
            result[result.Count - 1] = b;
            return result;
        }

        static readonly Dictionary<long, bool> memo = new Dictionary<long, bool>();

        static bool ClearLine(Vector2 p, Vector2 q, Transform ia, Transform ib, Vector2 fa, Vector2 fb)
        {
            float d = Vector2.Distance(p, q);
            int n = Mathf.CeilToInt(d / 0.3f);
            for (int i = 1; i < n; i++)
            {
                var s = Vector2.Lerp(p, q, i / (float)n);
                long key = ((long)Mathf.RoundToInt(s.x * 4f) << 32) ^ (uint)Mathf.RoundToInt(s.y * 4f);     // 25 cm buckets
                if (!memo.TryGetValue(key, out bool blocked)) memo[key] = blocked = Blocked(s, ia, ib, fa, fb);
                if (blocked) return false;
            }
            return true;
        }

        /// Whether a cable can lie at p: not under the lander (hull, legs, foot pads), not through a rock, a prop
        /// or a machine. The two ends' own objects don't count near their plug.
        static bool Blocked(Vector2 p, Transform ia, Transform ib, Vector2 fa, Vector2 fb)
        {
            var ship = MarsBloom.Ship.Root;
            if (ship)
            {
                Vector3 sl = ship.InverseTransformPoint(new Vector3(p.x, ship.position.y, p.y));
                Vector2 q = new Vector2(sl.x, sl.z);
                bool nearInlet = Vector2.Distance(q, new Vector2(FuelNetwork.InletLocal.x, FuelNetwork.InletLocal.z)) < 0.9f;
                if (!nearInlet)
                {
                    if (q.magnitude < MarsBloom.Ship.Radius + 0.55f) return true;              // under the hull
                    if (Mathf.Abs(q.x) < 1.35f && q.y < -MarsBloom.Ship.Radius + 0.5f && q.y > -MarsBloom.Ship.Radius - 6.4f) return true;   // under the ramp
                    for (int i = 0; i < 4; i++)
                    {
                        float yaw = (45f + i * 90f) * Mathf.Deg2Rad;
                        var outDir = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
                        float footR = MarsBloom.Ship.Radius + 1.75f;
                        if (Vector2.Distance(q, outDir * footR) < 0.65f + Clear) return true;   // foot pad
                        if (DistSeg(q, outDir * (MarsBloom.Ship.Radius - 0.1f), outDir * footR) < 0.25f + Clear) return true;   // leg
                    }
                }
            }
            if (World.I == null) return false;
            var g = World.I.Builder.Ground(p.x, p.y);
            foreach (var c in Physics.OverlapSphere(g + Vector3.up * 0.4f, Clear * 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (c is TerrainCollider || c is CharacterController) continue;
                var t = c.transform;
                if (ia && t.IsChildOf(ia) && Vector2.Distance(p, fa) < 2.5f) continue;
                if (ib && t.IsChildOf(ib) && Vector2.Distance(p, fb) < 2.5f) continue;
                if (ship && t.IsChildOf(ship)) continue;       // the lander itself is handled above (its ramp, inlet box)
                return true;
            }
            return false;
        }

        static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
