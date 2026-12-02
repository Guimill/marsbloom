using UnityEngine;

namespace MarsBloom
{
    /// An exploration rover: ordered from Earth (as many as one likes), it lands by capsule where the player chooses.
    /// [E] to climb aboard; at the wheel ZQSD drive (W/S throttle, S brakes then backs up, A/D steer), Space hops on its
    /// jetpack, [E] gets off. Taken fast, a crest throws it into the air (Mars's gravity brings it back). It
    /// runs on its own ergols tank (3 kg): to refill it, bring a cable from the lander's inlet or a plugged
    /// machine and plug it into its rear socket ([E] with the cable in hand). It rides the terrain on its four
    /// wheels (pitch and roll follow the ground) and stops against rocks, machines and the lander.
    public class LunarRover : MonoBehaviour, IInteractable, ISecondaryInteractable, ICableKeys
    {
        public const string Id = "lunar_rover";
        public static float MaxFuel => 3f + 1.5f * Lvl;
        public static float MaxSpeed => 9f * (1f + 0.25f * Lvl);
        static int Lvl => Game.I ? Game.I.Level("rover_boost") : 0;
        const float Accel = 3.5f, BrakeRate = 9f, TurnRate = 62f, BurnPerMetre = 0.0011f, RefuelRate = 0.15f;

        public static readonly System.Collections.Generic.List<LunarRover> All = new System.Collections.Generic.List<LunarRover>();
        /// The rover the astronaut drives, or last drove (PIP rides on it, the HUD reads it).
        public static LunarRover I;
        public static bool Driving => I && I.driver;

        /// The rover's jetpack: [Space] at the wheel makes it hop, once (no flying), on its own ergols. And Mars's
        /// gravity is all that holds it to the ground: taken fast, the top of a slope or a crest throws it into the air.
        const float JumpSpeed = 6.5f, JumpFuel = 0.06f, MarsG = 3.71f;
        bool airborne, jetBuilt;
        float vy, jetT;
        ParticleSystem[] jets;
        Transform steeringWheel;

        PlayerMotor driver;
        Transform[] wheels, steer;
        Transform seat;
        Vector3 socket;
        float speed, steerAngle, saveTimer, enteredAt, bumpCooldown, dryWarn;
        int pluggedFrom = -1;
        LineRenderer hose;
        AudioSource motorSound;
        RoverState S;                // this rover's saved state

        // ------------------------------------------------------------------ spawning

        /// A new rover just delivered (by capsule) at pos.
        public static LunarRover Deliver(Vector3 pos, float yaw)
        {
            var d = Game.I.Data;
            var s = d.rover;
            if (s.has) { s = new RoverState(); d.moreRovers.Add(s); }                   // the first one keeps its old slot
            s.has = true; s.pos = pos; s.yaw = yaw; s.fuel = MaxFuel * 0.5f;      // delivered half full
            return Build(s);
        }

        /// The rovers of a saved game, where they were parked.
        public static void SpawnSaved()
        {
            if (!Game.I || All.Count > 0) return;
            var d = Game.I.Data;
            if (d.rover.has) Build(d.rover);
            foreach (var s in d.moreRovers) if (s != null && s.has) Build(s);
        }

        static LunarRover Build(RoverState s)
        {
            var go = new GameObject("ExplorationRover");
            go.transform.SetPositionAndRotation(s.pos, Quaternion.Euler(0f, s.yaw, 0f));
            var r = go.AddComponent<LunarRover>();
            r.S = s;
            Toy.LunarRoverModel(go.transform, out r.wheels, out r.steer, out r.seat, out r.socket);
            r.steeringWheel = go.transform.Find("SteeringWheel/Spin");
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.78f, 0f);
            col.size = new Vector3(1.9f, 0.75f, 2.9f);
            // tyre tracks behind the four wheels (the rear ones run in the front ones' ruts, a little darker)
            var tracks = go.AddComponent<WheelTracks>();
            tracks.wheels = r.wheels;
            tracks.width = 0.2f;
            tracks.step = 0.35f;
            tracks.repeat = 0.3f;
            tracks.maxPoints = 1100;
            tracks.meshName = "RoverTracks";
            All.Add(r);
            if (!I) I = r;
            r.FitToGround();
            return r;
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (I == this) I = All.Count > 0 ? All[0] : null;
        }

        // ------------------------------------------------------------------ interaction

        public string Prompt
        {
            get
            {
                string fuel = (L.En ? $"propellant {S.fuel:0.0} / {MaxFuel:0} kg" : $"ergols {S.fuel:0.0} / {MaxFuel:0} kg");
                if (FuelNetwork.Carrying >= 0) return (L.En ? $"Exploration rover — [E] Plug in the cable (recharge)  ·  {fuel}" : $"Rover d'exploration — [E] Brancher le câble (recharge)  ·  {fuel}");
                if (pluggedFrom >= 0) return (L.En ? $"Exploration rover — recharging {fuel}" : $"Rover d'exploration — recharge {fuel}");
                return (L.En ? $"Exploration rover — [E] Get in  ·  {fuel}" : $"Rover d'exploration — [E] Monter  ·  {fuel}") + (S.fuel <= 0.01f ? "  " + UI.Col((L.En ? "· tank empty: plug a cable into it" : "· réservoir vide : branche-lui un câble"), UI.Red) : "");
            }
        }
        public bool HoldToUse => false;
        public float HoldDuration => 0f;

        public void Interact()
        {
            if (FuelNetwork.Carrying >= 0)
            {
                pluggedFrom = FuelNetwork.HandOver();
                Sfx.Play(Sfx.CablePlug, 0.85f, 0.05f);
                Game.I.Notify((L.En ? "Cable plugged into the rover: recharging." : "Câble branché au rover : recharge en cours."), UI.Green);
                return;
            }
            if (pluggedFrom >= 0) Unplug(null);                  // getting in: the cable comes off
            var m = ToolBelt.I ? ToolBelt.I.GetComponent<PlayerMotor>() : null;
            if (!m || m.Vehicle) return;
            I = this;                                    // the one driven now (PIP boards it, the HUD reads it)
            driver = m;
            m.EnterVehicle(this);
            enteredAt = Time.time;
            Sfx.Play(Sfx.Clink, 0.5f, 0.1f);
            if (motorSound == null) motorSound = Sfx.Loop3D(Sfx.JetLoop, transform, 0f, 120f);
        }

        /// [R]: lets go of the cable in hand, or unplugs the rover's.
        public void Secondary()
        {
            if (FuelNetwork.Carrying >= 0) FuelNetwork.DropCable();
            else if (pluggedFrom >= 0) Unplug(L.T("Câble débranché du rover.", "Cable unplugged from the rover."));
        }

        public void CableKeys(System.Collections.Generic.List<(string key, string label)> k)
        {
            if (FuelNetwork.Carrying >= 0) { k.Add(("E", L.T("brancher (recharge)", "plug in (recharge)"))); return; }
            if (pluggedFrom >= 0) k.Add(("R", L.T("débrancher", "unplug")));
        }

        void Unplug(string why)
        {
            if (pluggedFrom < 0) return;
            pluggedFrom = -1;
            Sfx.Play(Sfx.CableUnplug, 0.7f, 0.1f);
            if (why != null) Game.I.Notify(why, UI.Orange);
        }

        /// Gets off (also forced: death, a cinematic).
        public void GetOff()
        {
            if (!driver) return;
            var m = driver;
            driver = null;
            speed = 0f;
            Vector3 side = transform.position - transform.right * 1.9f;
            var b = World.I.Builder;
            m.ExitVehicle(b.Ground(side.x, side.z) + Vector3.up * 0.15f);
            Save();
        }

        // ------------------------------------------------------------------ driving

        void Update()
        {
            float dt = Time.deltaTime;
            bumpCooldown -= dt;
            if (driver && (UI.Cinematic || driver.Dying)) { GetOff(); return; }

            // the refuelling cable
            if (pluggedFrom >= 0)
            {
                Vector3 src = FuelNetwork.SourcePoint(pluggedFrom);
                if (!FuelNetwork.SourceAlive(pluggedFrom)) Unplug((L.En ? "The cable's source has no more power." : "La source du câble n'est plus alimentée."));
                else if (Vector2.Distance(new Vector2(src.x, src.z), new Vector2(transform.position.x, transform.position.z)) > FuelNetwork.Range + 2f)
                    Unplug((L.En ? "The cable was torn out of the rover." : "Le câble s'est arraché du rover."));
                else
                {
                    float take = Mathf.Min(Mathf.Min(MaxFuel - S.fuel, RefuelRate * dt), Game.I.Data.hydrogen);
                    if (take > 0f)
                    {
                        S.fuel += take; Game.I.Data.hydrogen -= take;
                        Sfx.Charging(0.7f, S.fuel / MaxFuel);
                        if (S.fuel >= MaxFuel - 0.001f) { Game.I.Notify((L.En ? "Rover full of propellant." : "Rover plein d'ergols."), UI.Green); Sfx.Play(Sfx.ChargeDone, 0.5f, 0f); }
                    }
                }
            }

            float throttle = 0f, steerIn = 0f;
            bool jump = false;
            if (!jetBuilt) BuildJet();
            if (driver && !UI.Blocking)
            {
                throttle = Input.GetAxisRaw("Vertical");                     // [S]: brakes, then backs up
                steerIn = Input.GetAxisRaw("Horizontal");
                jump = Input.GetKeyDown(KeyCode.Space);
                if (Input.GetKeyDown(KeyCode.E) && Time.time - enteredAt > 0.3f) { GetOff(); return; }
            }
            if (driver && pluggedFrom >= 0 && Mathf.Abs(throttle) > 0.1f) Unplug((L.En ? "The cable came loose from the rover." : "Le câble s'est détaché du rover."));

            bool fuel = S.fuel > 0.001f;
            dryWarn -= dt;
            if (!fuel && driver && Mathf.Abs(throttle) > 0.1f && dryWarn <= 0f)
            {
                dryWarn = 8f;
                Game.I.Notify((L.En ? "Rover out of propellant: plug a propellant cable into it (taken from the lander or a plugged-in machine)." : "Rover à sec : branche-lui un câble d'ergols (pris au vaisseau ou sur une machine branchée)."), UI.Orange);
            }
            // the jetpack: one hop from the ground, never a flight
            if (jump && !airborne)
            {
                if (S.fuel >= JumpFuel) Hop();
                else Sfx.Play(Sfx.Zap, 0.3f, 0.1f);
            }
            jetT = Mathf.Max(0f, jetT - dt);
            if (jets != null) foreach (var j in jets) if (j) { var em = j.emission; em.rateOverTime = jetT > 0f ? 90f : 0f; }
            if (!airborne)                                                     // (in the air the wheels have no grip)
            {
                if (fuel && throttle > 0.1f) speed = Mathf.MoveTowards(speed, MaxSpeed * throttle, (speed < 0f ? BrakeRate : Accel) * dt);
                else if (fuel && throttle < -0.1f) speed = Mathf.MoveTowards(speed, -3f, (speed > 0f ? BrakeRate : Accel) * dt);
                else speed = Mathf.MoveTowards(speed, 0f, 1.2f * dt);
                // gravity along the slope: slower uphill, faster downhill
                speed -= Mathf.Sin(transform.eulerAngles.x * -Mathf.Deg2Rad) * 3.71f * dt * 0.6f;
                if (!driver && Mathf.Abs(speed) < 0.05f) speed = 0f;
            }

            steerAngle = Mathf.MoveTowards(steerAngle, steerIn * 26f, dt * 90f);
            float turn = airborne ? 0f : steerIn * TurnRate * Mathf.Clamp01(Mathf.Abs(speed) / 2.5f) * Mathf.Sign(speed) * dt;
            if (Mathf.Abs(speed) > 0.01f || Mathf.Abs(turn) > 0f)
            {
                float yaw = transform.eulerAngles.y + turn;
                Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Vector3 step = fwd * speed * dt;
                if (Blocked(step))
                {
                    if (bumpCooldown <= 0f && Mathf.Abs(speed) > 2f) { Sfx.Play(Sfx.Thud, 0.5f, 0.1f); if (CameraFx.I) CameraFx.I.Shake(0.12f, 0.25f); bumpCooldown = 0.6f; }
                    speed = 0f;
                    step = Vector3.zero;
                }
                var p = transform.position + step;
                p.x = Mathf.Clamp(p.x, 32f, WorldBuilder.Size - 32f);
                p.z = Mathf.Clamp(p.z, 32f, WorldBuilder.Size - 32f);
                transform.SetPositionAndRotation(p, Quaternion.Euler(transform.eulerAngles.x, yaw, transform.eulerAngles.z));
                if (!airborne) FollowGround();
                if (driver && Mathf.Abs(turn) > 0f) driver.AddYaw(turn);
                S.fuel = Mathf.Max(0f, S.fuel - BurnPerMetre * step.magnitude * (throttle != 0f ? 1f : 0.2f));
                // the wheels roll, the front ones steer; dust behind when fast
                foreach (var w in wheels) if (w) w.Rotate(Vector3.right, speed * dt / Toy.RoverWheelR * Mathf.Rad2Deg, Space.Self);
                if (!airborne && Mathf.Abs(speed) > 4f && Random.value < dt * Mathf.Abs(speed) * 1.5f)
                    Juice.Dust(transform.position - transform.forward * 1.2f * Mathf.Sign(speed), Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.5f), 2, 2f, 1f, 0.05f);
            }
            if (airborne) Fly(dt);
            foreach (var s in steer) if (s) s.localRotation = Quaternion.Euler(0f, steerAngle, 0f);
            if (steeringWheel) steeringWheel.localRotation = Quaternion.Euler(0f, steerAngle * 4f, 0f);     // the driver's wheel turns with them
            if (motorSound)
            {
                motorSound.volume = Mathf.MoveTowards(motorSound.volume, driver ? 0.12f + Mathf.Abs(speed) / MaxSpeed * 0.35f : 0f, dt * 2f);
                motorSound.pitch = 0.5f + Mathf.Abs(speed) / MaxSpeed * 0.6f;
            }

            saveTimer -= dt;
            if (saveTimer <= 0f) { saveTimer = 1f; Save(); }
        }

        void LateUpdate()
        {
            // the driver sits in the left seat (feet below it: the eyes come at a seated height)
            if (driver) driver.transform.position = seat.position - transform.up * 0.85f;
            // the refuelling cable, from its source to the rear socket
            if (pluggedFrom < 0)
            {
                if (hose) hose.enabled = false;
                return;
            }
            if (!hose)
            {
                hose = new GameObject("RoverCable").AddComponent<LineRenderer>();
                hose.sharedMaterial = Toy.CableMaterial;
                hose.widthMultiplier = 0.085f;
                hose.numCapVertices = 2;
                hose.useWorldSpace = true;
            }
            hose.enabled = true;
            Vector3 a = FuelNetwork.SourcePoint(pluggedFrom), bpt = transform.TransformPoint(socket);
            var b = World.I.Builder;
            float len = Vector3.Distance(a, bpt);
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.8f), 3, 60);
            hose.positionCount = n + 1;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                Vector3 p = Vector3.Lerp(a, bpt, u);
                float g = b.Ground(p.x, p.z).y + 0.05f;
                float ends = Mathf.Max(Mathf.Clamp01(1f - u * len / 1f), Mathf.Clamp01(1f - (1f - u) * len / 1.2f));
                p.y = Mathf.Max(g, Mathf.Lerp(g, p.y, ends));
                hose.SetPosition(i, p);
            }
        }

        /// Something solid in the way (a rock, a machine, the lander, PIP)?
        bool Blocked(Vector3 step)
        {
            float d = step.magnitude;
            if (d < 1e-5f) return false;
            Vector3 dir = step / d;
            Vector3 c = transform.position + Vector3.up * 0.8f;
            var half = new Vector3(0.85f, 0.3f, 1.3f);
            foreach (var hit in Physics.BoxCastAll(c, half, dir, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), d + 0.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var col = hit.collider;
                if (col is TerrainCollider || col.transform.IsChildOf(transform) || col is CharacterController) continue;
                if (hit.distance <= 0f) continue;           // already touching: let it drive away
                return true;
            }
            return false;
        }

        /// The jetpack fires: the rover leaps (its ergols pay for it), a burst of dust under it.
        void Hop()
        {
            vy = GroundVy() + JumpSpeed;
            airborne = true;
            jetT = 0.35f;
            S.fuel = Mathf.Max(0f, S.fuel - JumpFuel);
            Sfx.Play(Sfx.Whoosh, 0.7f, 0.1f);
            Sfx.Play(Sfx.Hiss, 0.45f, 0.1f);
            Juice.Dust(transform.position + Vector3.up * 0.2f, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.6f), 14, 4f, 2f, 0.03f);
            if (driver && CameraFx.I) CameraFx.I.Shake(0.12f, 0.3f);
        }

        /// In the air: Mars's gravity brings it back down; it levels out, then lands with a thud and a cloud of dust.
        void Fly(float dt)
        {
            vy -= MarsG * dt;
            var p = transform.position;
            p.y += vy * dt;
            var level = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), dt * 1.5f);
            if (vy < 0f && p.y <= GroundUnder(p))
            {
                airborne = false;
                transform.position = p;
                FitToGround();
                float hard = Mathf.Clamp01(-vy / 8f);
                vy = 0f;
                speed *= 0.85f;
                Sfx.Play(Sfx.Thud, 0.5f + 0.5f * hard, 0.1f);
                Juice.Dust(transform.position + Vector3.up * 0.2f, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.6f), 10, 3f, 2f, 0.03f);
                if (driver && CameraFx.I) CameraFx.I.Shake(0.1f + 0.3f * hard, 0.35f);
                return;
            }
            transform.SetPositionAndRotation(p, level);
        }

        /// On the ground the wheels follow it, unless it falls away faster than Mars pulls the rover down (the top of
        /// a slope taken fast, a crest, a ledge): looking a moment ahead, if its momentum alone would carry it above the
        /// ground there, the rover takes off with it and flies until it lands (Fly).
        void FollowGround()
        {
            if (Mathf.Abs(speed) > 3f)
            {
                const float ahead = 0.22f;
                float v = GroundVy();
                Vector3 p = transform.position;
                Vector3 fwd = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Vector3.forward;
                float carried = p.y + v * ahead - 0.5f * MarsG * ahead * ahead;
                if (carried > GroundUnder(p + fwd * speed * ahead) + 0.06f)
                {
                    airborne = true;
                    vy = v;
                    return;
                }
            }
            FitToGround();
        }

        /// The vertical speed of the rover rolling on the ground: its speed times the slope under its wheels (2 m apart).
        float GroundVy()
        {
            var b = World.I ? World.I.Builder : null;
            if (b == null) return 0f;
            var q = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vector3 p = transform.position;
            float H(Vector3 l) { var w = p + q * new Vector3(l.x, 0f, l.z); return b.Ground(w.x, w.z).y; }
            float front = (H(Toy.RoverWheelPos[0]) + H(Toy.RoverWheelPos[1])) * 0.5f, rear = (H(Toy.RoverWheelPos[2]) + H(Toy.RoverWheelPos[3])) * 0.5f;
            return speed * (front - rear) * 0.5f;
        }

        /// The height FitToGround would give at p (the mean under the four wheels).
        float GroundUnder(Vector3 p)
        {
            var b = World.I ? World.I.Builder : null;
            if (b == null) return p.y;
            var q = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            float sum = 0f;
            foreach (var w in Toy.RoverWheelPos) { var g = p + q * new Vector3(w.x, 0f, w.z); sum += b.Ground(g.x, g.z).y; }
            return sum * 0.25f;
        }

        /// The jetpack's four nozzles under the chassis, with their flames.
        void BuildJet()
        {
            jetBuilt = true;
            jets = new ParticleSystem[4];
            int i = 0;
            foreach (float x in new[] { -0.5f, 0.5f })
                foreach (float z in new[] { -0.75f, 0.75f })
                {
                    var n = new GameObject("RoverJet").transform;
                    n.SetParent(transform, false);
                    n.localPosition = new Vector3(x, 0.42f, z);
                    Toy.Cyl(n, Toy.Steel, Vector3.zero, 0.07f, 0.12f);
                    Toy.Cyl(n, Toy.Bronze, new Vector3(0f, -0.07f, 0f), 0.085f, 0.04f);
                    var fx = Art.Particles("JetFlame", n, new Vector3(0f, -0.1f, 0f), new Color(1f, 0.6f, 0.25f, 0.9f), 0f, 0.35f, 7f, 0.35f, 0f);
                    fx.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);       // its cone points down
                    jets[i++] = fx;
                }
        }

        /// The four wheels on the ground: height from their mean, pitch and roll from front/back and left/right.
        void FitToGround()
        {
            var b = World.I ? World.I.Builder : null;
            if (b == null) return;
            var q = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vector3 p = transform.position;
            float H(Vector3 local) { var w = p + q * new Vector3(local.x, 0f, local.z); return b.Ground(w.x, w.z).y; }
            float fl = H(Toy.RoverWheelPos[0]), fr = H(Toy.RoverWheelPos[1]), rl = H(Toy.RoverWheelPos[2]), rr = H(Toy.RoverWheelPos[3]);
            p.y = (fl + fr + rl + rr) * 0.25f;
            float pitch = Mathf.Atan2((rl + rr) * 0.5f - (fl + fr) * 0.5f, 2f) * Mathf.Rad2Deg;
            float roll = Mathf.Atan2((fr + rr) * 0.5f - (fl + rl) * 0.5f, 1.7f) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(p, q * Quaternion.Euler(pitch, 0f, roll));
        }

        void Save()
        {
            S.pos = transform.position;
            S.yaw = transform.eulerAngles.y;
        }

        /// The line shown on the HUD while driving.
        public string HudLine
        {
            get
            {
                Color c = S.fuel < MaxFuel * 0.15f ? UI.Red : new Color(1f, 0.78f, 0.45f);
                return (L.En ? $"ROVER  {Mathf.Abs(speed) * 3.6f:0} km/h   ·   " : $"ROVER  {Mathf.Abs(speed) * 3.6f:0} km/h   ·   ") + UI.Col((L.En ? $"propellant {S.fuel:0.00} / {MaxFuel:0} kg" : $"ergols {S.fuel:0.00} / {MaxFuel:0} kg"), c)
;
            }
        }
    }
}
