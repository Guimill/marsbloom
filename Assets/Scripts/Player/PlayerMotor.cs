using UnityEngine;

namespace MarsBloom
{
    /// First-person astronaut in Martian gravity (3.71 m/s²) with an upgradable jetpack.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        public Transform head;
        public float walkSpeed = 4.5f;
        public float sprintSpeed = 7.5f;
        public float gravity = 3.71f;
        public float jumpSpeed = 4.4f;
        public float sensitivity = 2f;
        public Vector3 spawn;

        CharacterController cc;
        float pitch, yaw;
        Vector3 vel;
        Vector3 shove;        // a blow from outside (the dust storm's gusts): carries the commander off, fades out
        float airTime;
        ParticleSystem jetFx, jetFlame;
        AudioSource jetLoop;
        float jetBeep, fallSpeed;
        bool wasJetting, wasGrounded = true;
        float saveTimer;
        int lookGrace = 6;

        /// The suit's own ergols tank (kg). Its life support makes the astronaut's oxygen from ergols, and the
        /// jetpack burns the same tank. It refills from the base's reserve inside / at the foot of the lander or
        /// on a refuelling station. Before the first ergols are ever made (the start of the game, "tutorial"),
        /// the suit runs on its factory charge and nothing is consumed.
        public float Fuel { get; private set; }
        public float MaxFuel => Suits.Worn.tank + 0.5f * Game.I.Level("jet_tank");
        const float BurnRate = 0.2f;          // kg of ergols per second of thrust
        public const float LifeRate = 0.0042f; // kg of ergols per second of breathing (0,25 kg/min: 8 min on a standard suit)
        public const float ReserveTime = 30f; // emergency oxygen once the tank is empty (s)
        float emptyWarn;
        public bool HasJetpack => Game.I.Level("jetpack") > 0;
        public bool Jetting { get; private set; }
        /// Taking ergols this frame (at the lander or a refuelling station).
        public bool Refuelling { get; private set; }
        bool wasRefuelling;
        float alarmTimer;
        /// Life support running on ergols (from the landing on; old saves: from the first ergols made).
        public static bool SuitOnline => Game.I && (Game.I.Data.suitLive || Game.I.Data.suitOnline);
        /// Near / inside the lander: the suit is fed by the ship.
        public bool AtBase { get; private set; }
        /// Emergency oxygen left (s), counting down while the tank is empty away from the base.
        public float Reserve { get; private set; } = ReserveTime;
        public bool Suffocating => SuitOnline && Fuel <= 0f && !AtBase && !Refuelling;
        /// Dead, during the death sequence (no control, no consumption).
        public bool Dying { get; set; }
        /// In the cabin with the hatch closed (the only shelter in a dust storm).
        public bool Sealed { get; private set; }
        /// A dust storm is blowing and the astronaut is not in the sealed cabin.
        public bool StormExposed { get; private set; }

        // ---- how fast the life support burns its ergols (1 = the base rate, 0.25 kg/min):
        //      a base set by the temperature (the warmer, the less it burns; the suit's insulation shifts the
        //      curve), weighted a little by the air's pressure and humidity (a thicker, wetter air helps), then
        //      multiplied by each event the astronaut is in (dust storm, the dust ring round the base, a gas
        //      cloud, the heat of a hot machine), each one softened by the suit's matching resistance.
        public float Drain { get; private set; } = 1f;
        /// The temperature part (with the air's weighting), before the events.
        public float TempFactor { get; private set; } = 1f;
        public float StormMult { get; private set; } = 1f;
        public float MurkMult { get; private set; } = 1f;
        public float GasMult { get; private set; } = 1f;
        public float HeatMult { get; private set; } = 1f;
        /// The air temperature the suit is in (°C): day/night swing, hotter close to a hot machine.
        public float AirC { get; private set; }

        /// The temperature curve: 1 at +20 °C, rising steadily into the cold (about x6.5 at -100 °C for the
        /// standard suit), easing below 1 in warmer air. `t` is the temperature as the suit feels it.
        public static float TemperatureCurve(float t) => t < 20f ? 1f + (20f - t) / 22f : Mathf.Max(0.6f, 1f - (t - 20f) / 50f);

        /// How the air itself helps (0.6 .. 1): a higher pressure and a wetter air cost the suit less.
        public static float AirWeight(Game g)
        {
            float pressure = Mathf.InverseLerp(0.6f, 2.2f, g.PressureKPa);
            float humid = Mathf.Clamp01(g.Humidity / 100f);
            return 1f - 0.25f * pressure - 0.15f * humid;
        }

        void UpdateHazards(bool inCabin, float storm)
        {
            var s = Suits.Worn;
            var g = Game.I;
            float local = LocalHeat();
            AirC = (inCabin ? 18f : g.SurfaceTempC) + local;                      // the cabin is heated
            // the suit's insulation: every degree of cold rating below the standard suit's -65 °C shifts the curve
            float insulation = -65f - s.cold;
            TempFactor = TemperatureCurve(AirC - local + insulation) * AirWeight(g);
            // events
            float dustRes = 1f - s.dust;
            StormMult = 1f + storm * 4f * dustRes * (inCabin ? (Sealed ? 0f : 0.35f) : 1f);
            MurkMult = inCabin ? 1f : 1f + DustFog.Murk * 1.5f * dustRes;
            GasMult = inCabin ? 1f : 1f + GasExposure() * 6f * (1f - s.gas);
            HeatMult = 1f + Mathf.Max(0f, AirC - s.heat) / 12f;                   // a hot machine close by
            Drain = TempFactor * StormMult * MurkMult * GasMult * HeatMult;
        }

        /// Heat close to the hot machines (°C added): the orbital mirror's sunbeam, the fusion reactor.
        float LocalHeat()
        {
            float h = 0f;
            Vector3 p = transform.position;
            foreach (var m in Machine.All)
            {
                if (!m || m.def == null || !m.Powered) continue;
                float d = Vector3.Distance(p, m.transform.position);
                if (m.def.id == "mirror" && d < 11f) h = Mathf.Max(h, 140f * (1f - d / 11f));
                else if (m.def.id == "reactor" && d < 8f) h = Mathf.Max(h, 95f * (1f - d / 8f));
                else if (m.def.id == "ghg_factory" && d < 5f) h = Mathf.Max(h, 30f * (1f - d / 5f));
            }
            return h;
        }

        /// How deep in a CO / CO₂ cloud (0..1+; monoxide counts more).
        float GasExposure()
        {
            float g = GasCloud.FogAt(transform.position + Vector3.up, out _, out bool monoxide);
            return g * (monoxide ? 1.5f : 1f);
        }

        /// The main things burning the suit's ergols, for the HUD ("" when nothing out of the ordinary).
        public string HazardText
        {
            get
            {
                var l = new System.Collections.Generic.List<string>();
                if (TempFactor > 1.6f) l.Add((L.En ? $"COLD ×{TempFactor:0.0}" : $"FROID ×{TempFactor:0.0}"));
                if (StormMult > 1.2f) l.Add((L.En ? $"STORM ×{StormMult:0.0}" : $"TEMPÊTE ×{StormMult:0.0}"));
                if (MurkMult > 1.2f) l.Add((L.En ? $"DUST ×{MurkMult:0.0}" : $"POUSSIÈRE ×{MurkMult:0.0}"));
                if (GasMult > 1.2f) l.Add((L.En ? $"GAS ×{GasMult:0.0}" : $"GAZ ×{GasMult:0.0}"));
                if (HeatMult > 1.2f) l.Add((L.En ? $"HEAT ×{HeatMult:0.0}" : $"CHALEUR ×{HeatMult:0.0}"));
                return string.Join(" · ", l);
            }
        }

        string DeathCause()
        {
            float cold = TempFactor - 1f, storm = StormMult - 1f, murk = MurkMult - 1f, gas = GasMult - 1f, heat = HeatMult - 1f;
            float max = Mathf.Max(cold, storm, murk, gas, heat);
            if (max < 0.4f) return (L.En ? "out of propellant, far from the lander" : "à court d'ergols, loin du vaisseau");
            if (max == storm) return (L.En ? "caught in a dust storm" : "pris dans une tempête de poussière");
            if (max == murk) return (L.En ? "lost in the dust" : "perdu dans la poussière");
            if (max == gas) return (L.En ? "suffocated in a gas cloud" : "asphyxié dans un nuage de gaz");
            if (max == heat) return (L.En ? "struck down by the heat" : "terrassé par la chaleur");
            return (L.En ? "in a cold of " : "par un froid de ") + Mathf.RoundToInt(AirC) + " °C";
        }

        // ---- plugged into a socket (SuitDock): a hose to the suit, the base's ergols flow in

        public SuitDock Plugged { get; private set; }
        /// Length of the suit's refuelling hose (m): plugged in, the commander cannot walk farther than this.
        public const float HoseLength = 2.5f;
        float hoseWarn;
        LineRenderer hose;

        public void PlugInto(SuitDock d)
        {
            if (!d) return;
            Plugged = d;
            Sfx.Play(Sfx.Clink, 0.6f, 0.05f);
            Game.I.Notify(Game.I.Data.hydrogen < 0.05f ? (L.En ? "Suit plugged in… but the lander's propellant reserves are empty." : "Combinaison branchée… mais les réserves d'ergols du vaisseau sont vides.")
                : (L.En ? "Suit plugged in: recharging." : "Combinaison branchée : recharge en cours."), Game.I.Data.hydrogen < 0.05f ? UI.Orange : UI.Green);
        }

        public void Unplug(string why)
        {
            if (!Plugged) return;
            Plugged = null;
            Sfx.Play(Sfx.Clink, 0.45f, 0.2f);
            if (why != null) Game.I.Notify(why, UI.Orange);
        }

        void LateUpdate()
        {
            if (!Plugged)
            {
                if (hose) hose.enabled = false;
                return;
            }
            if (!hose)
            {
                var go = new GameObject("SuitHose");
                hose = go.AddComponent<LineRenderer>();
                hose.sharedMaterial = Toy.CableMaterial;
                hose.widthMultiplier = 0.05f;
                hose.numCapVertices = 2;
                hose.numCornerVertices = 2;
                hose.useWorldSpace = true;
                hose.positionCount = 14;
            }
            hose.enabled = !UI.Cinematic;
            // a sagging hose from the socket to the suit's chest connector
            Vector3 a = Plugged.Socket, b = transform.position + transform.right * 0.12f + transform.forward * 0.15f + Vector3.up * 1.05f;
            float sag = Mathf.Lerp(0.6f, 0.05f, Mathf.Clamp01(Vector3.Distance(a, b) / 3.2f));
            for (int i = 0; i < 14; i++)
            {
                float u = i / 13f;
                hose.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4f * u * (1f - u)));
            }
        }

        /// Propellant poured into the suit from outside (PIP's emergency reserve).
        public void GiveFuel(float kg)
        {
            if (kg > 0f) Fuel = Mathf.Min(MaxFuel, Fuel + kg);
        }

        /// A full suit tank (life support coming online at the landing).
        /// A blow that carries the commander along (horizontal, m/s), dying down in a second or two.
        public void Shove(Vector3 v) { v.y = 0f; if (!Vehicle) shove = v; }

        public void FillSuit() { Fuel = MaxFuel; Reserve = ReserveTime; }

        /// The new commander, at the lander: full suit, no emergency.
        public void Revive()
        {
            Plugged = null;
            Fuel = MaxFuel;
            Reserve = ReserveTime;
            Dying = false;
            vel = Vector3.zero;
        }
        bool jumped;          // a jump was made since the feet left the ground (no second coyote jump)
        public const float StartLeash = 50f;   // how far from the lander before the first ergols are made
        /// The start's 50 m perimeter is lifted (2026-12-06): the commander may roam from the landing, the suit's
        /// survival bar being the limit. Set true to bring the perimeter back.
        public const bool StartLeashOn = false;
        float leashWarn;

        void Start()
        {
            cc = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            float saved = Game.I.Data.suitErgols;
            Fuel = saved < 0f ? MaxFuel : Mathf.Min(saved, MaxFuel);
            jetFx = Art.Particles("Jet", transform, new Vector3(0f, 1f, -0.35f), new Color(0.6f, 0.8f, 1f, 0.8f), 0f, 0.25f, 4f, 0.5f, 0f);
            jetFx.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            jetFlame = Art.Particles("JetFlame", transform, new Vector3(0f, 1.05f, -0.38f), new Color(1f, 0.6f, 0.25f, 0.9f), 0f, 0.14f, 7f, 0.18f, 0f);
            jetFlame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            jetLoop = Sfx.Loop(Sfx.JetLoop);
            if (!GetComponent<Footprints>()) gameObject.AddComponent<Footprints>();       // boot prints in the regolith
        }

        /// Sprinting on the ground this frame (for the breathing on the visor).
        public bool Sprinting { get; private set; }

        /// Dev: walks without the keyboard (x = strafe, y = forward) and holds a heading (NaN: the mouse's), for the
        /// measurements driven from the editor; DevTrace, when not null, records every frame of the walk.
        public static Vector2 DevMove;
        public static float DevYaw = float.NaN;
        public static System.Collections.Generic.List<string> DevTrace;
        string devHit = "";

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (DevTrace != null && !(hit.collider is TerrainCollider)) devHit = hit.collider.name + "@" + hit.normal.y.ToString("0.00");
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool input = !UI.Blocking;

            // Ignore the mouse for a few frames after the cursor gets (re)locked: the first
            // delta after a lock is often a huge jump that would snap the view to the sky/ground.
            if (!input) lookGrace = 4;
            if (input && lookGrace > 0) lookGrace--;
            else if (input)
            {
                float mx = Mathf.Clamp(Input.GetAxis("Mouse X"), -25f, 25f);
                float my = Mathf.Clamp(Input.GetAxis("Mouse Y"), -25f, 25f);
                if (Settings.InvertY) my = -my;
                yaw += mx * Settings.Sensitivity;
                pitch = Mathf.Clamp(pitch - my * Settings.Sensitivity, -85f, 85f);
            }
            if (!float.IsNaN(DevYaw)) yaw = DevYaw;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            Vector3 move = Vector3.zero;
            bool sprint = false;
            if (input && !Vehicle)
            {
                move = Vector3.ClampMagnitude(transform.right * (Input.GetAxisRaw("Horizontal") + DevMove.x)
                                              + transform.forward * (Input.GetAxisRaw("Vertical") + DevMove.y), 1f);
                sprint = Input.GetKey(KeyCode.LeftShift) && Fuel > MaxFuel * 0.2f;     // under 20 % the suit can't keep up a run
            }
            Sprinting = sprint && move.sqrMagnitude > 0.1f;
            float speed = (sprint ? sprintSpeed : walkSpeed) * (1f + 0.2f * Game.I.Level("suit")) * (Suffocating ? 0.6f : 1f);

            bool grounded = Vehicle || cc.isGrounded;          // seated in the rover: as good as on the ground
            if (grounded) jumped = false;
            airTime = grounded ? 0f : airTime + dt;
            // going down a slope the controller leaves the ground for a frame now and then: a short grace time
            // keeps the jump available (and the ground snap below keeps it on the slope)
            bool coyote = !grounded && !jumped && airTime < 0.2f && vel.y <= 0.5f;
            Vector3 hv = Vector3.MoveTowards(new Vector3(vel.x, 0f, vel.z), move * speed, (grounded ? 40f : 9f) * dt);

            // ---- survival: the suit makes the astronaut's oxygen from ergols. It refills from the base's reserve
            // at the lander (inside or at its foot) or on a refuelling station; elsewhere the life support burns
            // it, faster the harsher the conditions are beyond what the worn suit was made for. In a dust storm
            // only the cabin with its hatch closed shelters (the lander's surroundings no longer do).
            bool inCabin = ShipInterior.I && ShipInterior.I.Inside;
            float storm = EventDirector.I ? EventDirector.I.Storm : 0f;
            Sealed = inCabin && Ship.HatchClosed;
            StormExposed = storm > 0.2f && !Sealed;
            UpdateHazards(inCabin, storm);
            if (MaxFuel < Fuel) Fuel = MaxFuel;                     // (a smaller suit was put on)
            // the suit only takes ergols plugged into a socket (cabin, the lander's charging post, a station)
            Refuelling = false;
            if (Plugged)
            {
                if (!Plugged.Available) Unplug((L.En ? "The station has no more power: suit unplugged." : "La station n'est plus alimentée : combinaison débranchée."));
                else
                {
                    // the hose holds the commander within 2,5 m of the socket ([E] at the socket to unplug)
                    Vector3 sock = Plugged.Socket, off = transform.position - sock;
                    off.y = 0f;
                    if (off.magnitude > HoseLength)
                    {
                        // held at the hose's length: it slides round the socket instead of being yanked back (no jolt)
                        Vector3 hn = off.normalized, back = sock + hn * HoseLength;
                        Vector3 pull = back - transform.position;
                        pull.y = 0f;
                        cc.Move(pull);
                        float outward = vel.x * hn.x + vel.z * hn.z;
                        if (outward > 0f) { vel.x -= hn.x * outward; vel.z -= hn.z * outward; }
                        if (hoseWarn <= 0f) { hoseWarn = 6f; Game.I.Notify((L.En ? "The propellant hose is holding you back: unplug yourself at the socket [E] to leave." : "Le tuyau d'ergols te retient : débranche-toi à la prise [E] pour partir."), UI.Orange); }
                    }
                    float take = Mathf.Min(Mathf.Min(MaxFuel - Fuel, dt * Plugged.rate), Game.I.Data.hydrogen);
                    if (take > 0f) { Fuel += take; Game.I.Data.hydrogen -= take; Refuelling = true; }
                    if (wasRefuelling && !Refuelling && Fuel >= MaxFuel - 0.001f) Game.I.Notify((L.En ? "Suit full." : "Combinaison pleine."), UI.Green);
                }
            }
            // the pressurised (sealed) cabin is the only place the suit needs nothing; plugged in, the base feeds it
            bool sheltered = Sealed || Plugged;
            AtBase = sheltered;
            if (!sheltered && SuitOnline && !IntroSequence.Playing && !UI.Cinematic && !UI.Title && !Dying)
                Fuel = Mathf.Max(0f, Fuel - LifeRate * Drain * dt);
            hoseWarn -= dt;
            if (Refuelling && !wasRefuelling) Sfx.Play(Sfx.Hiss, 0.3f, 0.1f);
            if (Refuelling) Sfx.Charging(1f, Fuel / Mathf.Max(0.01f, MaxFuel));
            if (wasRefuelling && !Refuelling && Fuel >= MaxFuel * 0.99f) Sfx.Play(Sfx.ChargeDone, 0.5f, 0f);
            wasRefuelling = Refuelling;
            // the suit's alarm: now and then when it runs low out there, fast once it is dry (emergency oxygen)
            alarmTimer -= dt;
            bool outside = !sheltered && SuitOnline && !IntroSequence.Playing && !UI.Cinematic && !UI.Title && !Dying;
            if (outside && alarmTimer <= 0f)
            {
                if (Suffocating) { Sfx.Play(Sfx.Alarm, 0.45f, 0f); alarmTimer = 2.2f; }
                else if (Fuel < MaxFuel * 0.15f) { Sfx.Play(Sfx.Alarm, 0.25f, 0f); alarmTimer = 9f; }
            }
            Game.I.Data.suitErgols = Fuel;

            // empty tank away from shelter: a minute of emergency oxygen, then death
            if (Suffocating && !Dying)
            {
                if (Reserve >= ReserveTime) Game.I.Notify((L.En ? "PROPELLANT EXHAUSTED: emergency oxygen, 30 seconds! Plug into a socket or shut yourself in the lander." : "ERGOLS ÉPUISÉS : oxygène de secours, 30 secondes ! Branche-toi à une prise ou ferme-toi dans le vaisseau."), UI.Red);
                Reserve = Mathf.Max(0f, Reserve - dt * (StormExposed ? 1.5f : 1f));
                if (Reserve <= 0f) Death.Begin(this, DeathCause());
            }
            else if (!Suffocating) Reserve = Mathf.Min(ReserveTime, Reserve + dt * 10f);
            bool jumpNow = false;
            if (grounded)
            {
                if (vel.y < 0f) vel.y = -1f;
            }
            else
            {
                vel.y -= gravity * dt;
            }
            if ((grounded || coyote) && input && !Vehicle && Input.GetButtonDown("Jump"))
            {
                vel.y = jumpSpeed;
                jumped = jumpNow = true;
            }

            Jetting = input && !Vehicle && HasJetpack && !grounded && airTime > 0.25f && Input.GetButton("Jump") && Fuel > 0f;
            if (Jetting && Plugged) Unplug((L.En ? "Take-off: the hose came loose." : "Décollage : le tuyau s'est détaché."));
            if (Jetting)
            {
                float lvl = Game.I.Level("jetpack");
                vel.y = Mathf.Min(vel.y + (9f + lvl) * dt, 6f + lvl);
                Fuel = Mathf.Max(0f, Fuel - BurnRate * dt);
            }
            emptyWarn -= dt;
            if (input && HasJetpack && !grounded && Input.GetButtonDown("Jump") && Fuel <= 0.01f && emptyWarn <= 0f)
            {
                emptyWarn = 10f;
                Game.I.Notify(Game.I.Data.hydrogen < 0.05f ? (L.En ? "Suit dry and reserves empty: ice into the lander's hopper, then the PROPELLANT button." : "Combinaison à sec et réserves vides : de la glace dans la trémie du vaisseau, puis le bouton ERGOLS.")
                    : (L.En ? "Suit dry: plug it into a socket (cabin, lander post or charging station)." : "Combinaison à sec : branche-la à une prise (cabine, borne du vaisseau ou station de recharge)."), UI.Orange);
            }
            var em = jetFx.emission;
            em.rateOverTime = Jetting ? 90f : 0f;
            JetJuice(dt, grounded);

            // knocked by a gust: the legs hardly answer until the shove has died down
            float footing = 1f - 0.75f * Mathf.InverseLerp(1f, 6f, shove.magnitude);
            vel.x = hv.x * footing;
            vel.z = hv.z * footing;
            Vector3 wind = EventDirector.I && !(ShipInterior.I && ShipInterior.I.Inside) ? EventDirector.I.StormWind * (grounded ? 0.25f : 0.5f) : Vector3.zero;
            if (!Vehicle) cc.Move((vel + wind + shove) * dt);
            shove = Vector3.MoveTowards(shove, Vector3.zero, 9f * dt);

            // stick to the ground when walking down a slope (instead of hopping off it every few frames)
            if (!Vehicle && (grounded || coyote) && !jumpNow && !Jetting && !cc.isGrounded && vel.y <= 0f)
            {
                float r = cc.radius * 0.9f;
                Vector3 origin = transform.position + Vector3.up * (r + 0.2f);      // the sphere's bottom 0.2 m above the feet
                if (Physics.SphereCast(origin, r, Vector3.down, out var hit, 0.2f + 0.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > 0.55f)
                {
                    float drop = hit.distance - 0.2f;
                    if (drop > 0.005f) cc.Move(Vector3.down * (drop + cc.skinWidth));
                }
            }

            // the start: until the first ergols are made (ice -> ergols), the suit runs on its factory charge and
            // the commander may not go farther than 50 m from the lander
            leashWarn -= dt;
            if (StartLeashOn && !Vehicle && !Game.I.Data.suitOnline && World.I && !IntroSequence.Playing && !UI.Cinematic && !(ShipInterior.I && ShipInterior.I.Inside))
            {
                Vector3 c = World.I.Builder.ShipPos, d = transform.position - c;
                d.y = 0f;
                if (d.magnitude > StartLeash)
                {
                    // a soft wall: the commander slides along it (no teleport, no jolt)
                    Vector3 ln = d.normalized, back = c + ln * StartLeash;
                    Vector3 pull = back - transform.position;
                    pull.y = 0f;
                    cc.Move(pull);
                    float outward = vel.x * ln.x + vel.z * ln.z;
                    if (outward > 0f) { vel.x -= ln.x * outward; vel.z -= ln.z * outward; }
                    if (leashWarn <= 0f)
                    {
                        leashWarn = 8f;
                        if (Rover.I) Rover.I.Say((L.En ? "Beep! No further, commander: your suit is running on its factory charge. We need propellant first: ice, quickly!" : "Bip ! Pas plus loin, commandant : ta combinaison tourne sur sa charge d'usine. Il nous faut d'abord des ergols : de la glace, vite !"));
                        else Game.I.Notify((L.En ? "Too far from the lander: you need to make propellant first (ice → propellant)." : "Trop loin du vaisseau : il faut d'abord fabriquer des ergols (glace → ergols)."), UI.Orange);
                    }
                }
            }

            // keep inside the map
            var p = transform.position;
            float min = 30f, max = WorldBuilder.Size - 30f;
            if (!Vehicle && !(ShipInterior.I && ShipInterior.I.Inside) && (p.x < min || p.x > max || p.z < min || p.z > max))
            {
                p.x = Mathf.Clamp(p.x, min, max);
                p.z = Mathf.Clamp(p.z, min, max);
                cc.enabled = false; transform.position = p; cc.enabled = true;
            }
            bool inside = ShipInterior.I && ShipInterior.I.Inside;
            if (!Vehicle && !inside && p.y < World.I.Builder.Terrain.SampleHeight(p) - 30f) Teleport(spawn);

            if (DevTrace != null && DevTrace.Count < 4000)
            {
                var tp = transform.position;
                DevTrace.Add($"{Time.time:0.000} {tp.x:0.00} {tp.z:0.00} {tp.y - World.I.Builder.Terrain.SampleHeight(tp) - World.I.Builder.Terrain.transform.position.y:0.000} "
                             + $"{(cc.isGrounded ? 1 : 0)} {new Vector2(cc.velocity.x, cc.velocity.z).magnitude:0.00} {cc.velocity.y:0.00} {devHit}");
                devHit = "";
            }

            saveTimer -= dt;
            if (saveTimer <= 0f)
            {
                saveTimer = 1f;
                Game.I.Data.hasPlayerPos = true;
                Game.I.Data.playerPos = transform.position;
                Game.I.Data.playerYaw = yaw;
            }
        }

        /// Jetpack feedback: ignition puff, roaring loop, flame, ground dust, low-fuel beeps, heavy landings.
        void JetJuice(float dt, bool grounded)
        {
            var fem = jetFlame.emission;
            fem.rateOverTime = Jetting ? 140f : 0f;
            if (jetLoop)
            {
                jetLoop.volume = Mathf.MoveTowards(jetLoop.volume, Jetting ? 0.55f : 0f, dt * (Jetting ? 6f : 3f));
                jetLoop.pitch = 0.85f + 0.3f * Mathf.Clamp01(vel.y / 7f);
            }
            Vector3 nozzle = transform.position + Vector3.up * 1f - transform.forward * 0.4f;
            if (Jetting && !wasJetting)
            {
                Juice.Puff(nozzle, Vector3.down, new Color(0.8f, 0.85f, 1f, 0.6f), 8, 3f);
                Sfx.Play(Sfx.Whoosh, 0.35f, 0.15f);
            }
            if (Jetting)
            {
                Juice.Shake(0.012f, 0.1f);
                if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out var hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Random.value < dt * 20f)
                    Juice.Dust(hit.point, Vector3.up, new Color(0.78f, 0.52f, 0.38f, 0.55f), 2, 2.5f, 1.2f);
                if (Fuel < MaxFuel * 0.25f)
                {
                    jetBeep -= dt;
                    if (jetBeep <= 0f) { jetBeep = 0.35f; Sfx.Play(Sfx.Beep, 0.25f, 0f); }
                }
            }
            if (!grounded) fallSpeed = Mathf.Max(fallSpeed, -vel.y);
            if (grounded && !wasGrounded && fallSpeed > 5f)
            {
                float k = Mathf.Clamp01((fallSpeed - 5f) / 6f);
                Juice.Dust(transform.position, Vector3.up, new Color(0.78f, 0.52f, 0.38f, 0.6f), 6 + (int)(10 * k), 2f, 1.5f);
                Juice.Shake(0.05f + 0.15f * k, 0.25f);
                Sfx.Play(Sfx.Thud, 0.3f + 0.4f * k, 0.1f);
            }
            if (grounded) fallSpeed = 0f;
            wasGrounded = grounded;
            wasJetting = Jetting;
        }

        /// Sets the view direction directly (used by the screenshot tour).
        public void Look(float newYaw, float newPitch)
        {
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, -85f, 85f);
        }

        // ---- at the wheel of the rover: the controller is off, the rover carries the astronaut; the head still looks round

        public LunarRover Vehicle { get; private set; }

        public void EnterVehicle(LunarRover v)
        {
            if (!cc) cc = GetComponent<CharacterController>();
            if (Plugged) Unplug(null);
            Vehicle = v;
            cc.enabled = false;
            vel = Vector3.zero;
        }

        public void ExitVehicle(Vector3 at)
        {
            Vehicle = null;
            Teleport(at);
        }

        /// The rover turned: the view turns with it.
        public void AddYaw(float d) => yaw += d;

        public void Teleport(Vector3 pos, float? newYaw = null)
        {
            if (!cc) cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            vel = Vector3.zero;
            if (newYaw.HasValue) yaw = newYaw.Value;
        }
    }
}
