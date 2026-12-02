using UnityEngine;

namespace MarsBloom
{
    /// A socket where the suit is plugged in to take ergols from the base's reserve ([E] plug / unplug): in the
    /// cabin (a wall unit beside the door), at the lander's cable inlet (a charging post) and on every
    /// refuelling station (its hose; the station must be on the ergols network). This is the only way to refill
    /// the suit: a hose then runs from the socket to the astronaut, and pulling away (more than 3 m, or taking
    /// off with the jetpack) unplugs it.
    public class SuitDock : MonoBehaviour, IInteractable
    {
        public Vector3 socketLocal;
        public string label = (L.En ? "Suit socket" : "Prise de combinaison");
        public Machine station;              // a refuelling station: it must be plugged into the network
        public float rate = 0.15f;           // kg/s

        public bool Available => !station || FuelNetwork.Linked(station);
        public Vector3 Socket => transform.TransformPoint(socketLocal);
        static PlayerMotor Motor => ToolBelt.I ? ToolBelt.I.GetComponent<PlayerMotor>() : null;

        public string Prompt
        {
            get
            {
                var m = Motor;
                if (!m) return label;
                if (m.Plugged == this) return (L.En ? $"{label} — [E] Unplug the suit  <color=#ffcc80>({m.Fuel:0.00} / {m.MaxFuel:0.0} kg)</color>" : $"{label} — [E] Débrancher la combinaison  <color=#ffcc80>({m.Fuel:0.00} / {m.MaxFuel:0.0} kg)</color>");
                if (!Available) return $"{label} — " + UI.Col((L.En ? "the station isn't plugged into the propellant network" : "la station n'est pas branchée au réseau d'ergols"), UI.Red);
                string empty = Game.I.Data.hydrogen < 0.05f ? "  " + UI.Col((L.En ? "· propellant reserves empty" : "· réserves d'ergols vides"), UI.Red) : "";
                return (L.En ? $"{label} — [E] Plug in the suit{empty}" : $"{label} — [E] Brancher la combinaison{empty}");
            }
        }
        public bool HoldToUse => false;
        public float HoldDuration => 0f;

        public void Interact()
        {
            var m = Motor;
            if (!m) return;
            if (m.Plugged == this) m.Unplug(null);
            else if (Available) m.PlugInto(this);
        }

        // ------------------------------------------------------------------ the sockets

        /// The cabin's wall unit, by the door: a two-tone housing, a hose reel, the connector in its holster, a gauge.
        public static SuitDock CabinUnit(Transform lander, float angle, float height)
        {
            var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            var t = new GameObject("SuitDock_Cabin").transform;
            t.SetParent(lander, false);
            t.localPosition = dir * (Ship.Radius - 0.2f) + Vector3.up * height;
            t.localRotation = Quaternion.LookRotation(dir, Vector3.up);        // front (-Z) faces the cabin
            Toy.Shell(t, Toy.White, Toy.Orange, new Vector3(0f, 0f, 0f), new Vector3(0.5f, 0.7f, 0.2f), 0.06f, 0.18f);
            Toy.Panel(t, new Vector3(0f, 0.2f, -0.105f), new Vector2(0.26f, 0.14f));
            Toy.Dial(t, new Vector3(-0.15f, -0.02f, -0.105f), 0.11f);
            Toy.Lamp(t, new Vector3(0.15f, 0.36f, -0.02f), 0.07f, Toy.Glow(new Color(0.35f, 1f, 0.45f), 2.6f));
            // hose reel on the side, the hose hanging to the connector in its holster
            Toy.Cyl(t, Toy.Bronze, new Vector3(0.31f, -0.02f, -0.02f), 0.04f, 0.1f, new Vector3(0f, 0f, 90f));
            for (int k = 0; k < 4; k++) Toy.Hoop(t, Toy.Rubber, new Vector3(0.3f + k * 0.022f, -0.02f, -0.02f), 0.1f, 0.018f, new Vector3(0f, 0f, 90f));
            Toy.Hose(t, Toy.Rubber, 0.022f, new Vector3(0.33f, -0.12f, -0.04f), new Vector3(0.12f, -0.2f, -0.14f), 0.12f);
            Toy.Box(t, Toy.Bronze, new Vector3(0.08f, -0.2f, -0.12f), new Vector3(0.1f, 0.05f, 0.06f), 0.015f);       // holster
            Toy.Cyl(t, Toy.Orange, new Vector3(0.08f, -0.25f, -0.15f), 0.03f, 0.12f);                                 // connector
            Toy.Cyl(t, Toy.Bronze, new Vector3(0.08f, -0.32f, -0.15f), 0.022f, 0.04f);
            Toy.Plate(t, new Vector3(-0.08f, -0.24f, -0.105f), new Vector2(0.18f, 0.05f));
            Toy.Bake(t);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.75f, 0.8f, 0.3f);
            var d = t.gameObject.AddComponent<SuitDock>();
            d.socketLocal = new Vector3(0.08f, -0.32f, -0.15f);
            d.label = (L.En ? "Lander suit socket" : "Prise de combinaison du vaisseau");
            return d;
        }

        /// The charging post beside the cable inlet under the lander (lander space).
        public static SuitDock InletPost(Transform lander, Vector3 at, float yaw = 180f)
        {
            var t = new GameObject("SuitDock_Inlet").transform;
            t.SetParent(lander, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);         // front (-Z) faces away from the lander
            Toy.Turn(t, Toy.Dark, new Vector3(0f, -0.1f, 0f), Toy.SoftCylProfile(0.22f, 0f, 0.14f, 0.03f), default, 1f, 24);
            Toy.Turn(t, Toy.White, new Vector3(0f, 0.04f, 0f), Toy.SoftCylProfile(0.08f, 0f, 1.0f, 0.02f), default, 1f, 20);
            Toy.Hoop(t, Toy.Orange, new Vector3(0f, 0.4f, 0f), 0.085f, 0.014f);
            Toy.Hoop(t, Toy.Orange, new Vector3(0f, 0.75f, 0f), 0.085f, 0.014f);
            Toy.Shell(t, Toy.Orange, Toy.White, new Vector3(0f, 1.18f, 0f), new Vector3(0.36f, 0.34f, 0.26f), 0.06f, 0.1f);
            Toy.Panel(t, new Vector3(0f, 1.22f, -0.135f), new Vector2(0.2f, 0.12f));
            Toy.Lamp(t, new Vector3(0f, 1.35f, 0f), 0.08f, Toy.Glow(new Color(0.35f, 1f, 0.45f), 2.6f));
            for (int k = 0; k < 4; k++) Toy.Hoop(t, Toy.Rubber, new Vector3(0.2f + k * 0.02f, 1.12f, 0f), 0.08f, 0.016f, new Vector3(0f, 0f, 90f));
            Toy.Hose(t, Toy.Rubber, 0.02f, new Vector3(0.22f, 1.03f, -0.02f), new Vector3(0.1f, 0.98f, -0.16f), 0.1f);
            Toy.Cyl(t, Toy.Orange, new Vector3(0.1f, 0.93f, -0.17f), 0.028f, 0.1f);
            Toy.Cyl(t, Toy.Bronze, new Vector3(0.1f, 0.86f, -0.17f), 0.02f, 0.04f);
            Toy.Bake(t);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(0.5f, 1.6f, 0.5f);
            var d = t.gameObject.AddComponent<SuitDock>();
            d.socketLocal = new Vector3(0.1f, 0.86f, -0.17f);
            d.label = (L.En ? "Lander charging post" : "Borne de recharge du vaisseau");
            return d;
        }

        /// A refuelling station's hose: the socket of the station (works while the station is on the network).
        public static SuitDock OnStation(Machine station)
        {
            var t = new GameObject("SuitDock_Station").transform;
            t.SetParent(station.transform, false);
            t.localPosition = new Vector3(-0.37f, 0.9f, 0.04f);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.4f, 0.6f, 0.4f);
            var d = t.gameObject.AddComponent<SuitDock>();
            d.station = station;
            d.socketLocal = new Vector3(0f, -0.08f, -0.04f);
            d.label = (L.En ? "Charging station" : "Station de recharge");
            d.rate = 0.2f;
            return d;
        }
    }
}
