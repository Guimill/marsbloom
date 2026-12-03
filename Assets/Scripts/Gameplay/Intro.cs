using System.Collections;
using UnityEngine;

namespace MarsBloom
{
    /// Opening cinematic: the lander descends on its retro-rockets and touches down in a dust cloud.
    /// Skippable with Space / Enter / Escape / click.
    public class IntroSequence : MonoBehaviour
    {
        public static bool Playing { get; private set; }
        public Transform cam, head;

        IEnumerator Start()
        {
            Playing = true;
            UI.Cinematic = true;
            UI.UpdateCursor();
            var lander = Ship.Root;
            Vector3 final = lander.position;
            var terminal = lander.Find("Terminal");
            var airlock = lander.Find("AirlockModule");
            if (terminal) terminal.gameObject.SetActive(false);
            if (airlock) airlock.gameObject.SetActive(false);

            Ship.SetDeploy(0f, 0f);
            var camFx = cam.GetComponent<CameraFx>();
            if (camFx) camFx.enabled = false;
            cam.SetParent(null, true);

            // engine flames
            var flames = new GameObject("Retros").transform;
            flames.SetParent(lander, false);
            var mpb = new MaterialPropertyBlock();
            var flameRs = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                var f = Art.MeshObject("Flame", flames, Art.Cone, Art.A.glowMaterial, q * Vector3.forward * 2.2f + Vector3.up * 1.6f,
                    new Vector3(0.9f, 4f, 0.9f), Quaternion.Euler(180f, 0f, 0f));
                flameRs.Add(f.GetComponent<Renderer>());
            }
            var flameLight = new GameObject("FlameLight").AddComponent<Light>();
            flameLight.transform.SetParent(flames, false);
            flameLight.transform.localPosition = Vector3.down * 1f;
            flameLight.type = LightType.Point; flameLight.color = new Color(1f, 0.7f, 0.4f); flameLight.range = 45f;
            var exhaust = Art.Particles("Exhaust", flames, Vector3.up * 0.5f, new Color(1f, 0.75f, 0.5f, 0.6f), 60f, 1.2f, 6f, 1f, 0f);
            exhaust.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.NoShadows(flames.gameObject);
            var dust = Art.Particles("TouchdownDust", null, Vector3.zero, new Color(0.75f, 0.5f, 0.35f, 0.7f), 0f, 4f, 9f, 4f, 0.02f);
            dust.transform.position = final + Vector3.up * 0.3f;
            var dsh = dust.shape; dsh.shapeType = ParticleSystemShapeType.Circle; dsh.radius = 4f;
            dust.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var dmain = dust.main; dmain.maxParticles = 1500;

            Sfx.Play(Sfx.Whoosh, 0.8f, 0f);
            Game.I.ShowBanner("MARS BLOOM", (L.En ? "Ultra-fizzy Nations  ·  Sol 1  ·  Arcadia Planitia" : "Organisation des Nations Ultra-pétillantes  ·  Sol 1  ·  Arcadia Planitia"), UI.Orange);

            const float descent = 11f;
            bool skip = false;
            var roar = Sfx.Loop(Sfx.RocketLoop);                   // the retro-rockets, roaring louder as the ground comes up
            var blast = Sfx.Loop(Sfx.JetLoop);                     // and their blast over it: the engines working hard
            float t = 0f;
            for (; t < descent && !skip; t += Time.deltaTime)
            {
                float kk = t / descent;
                if (roar) { roar.volume = Mathf.Lerp(0.6f, 1f, kk); roar.pitch = Mathf.Lerp(0.7f, 1f, kk); }
                // the braking burn: strong all the way down, hardest in the last seconds
                if (blast) { blast.volume = Mathf.Lerp(0.35f, 0.95f, kk * kk) * (0.9f + 0.1f * Mathf.PerlinNoise(t * 6f, 1f)); blast.pitch = Mathf.Lerp(0.75f, 1.1f, kk); }
                skip = SkipPressed();
                float k = t / descent;
                float h = 420f * Mathf.Pow(1f - k, 2.3f);
                lander.position = final + Vector3.up * h;
                lander.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 2f * (1f - k), t * 4f * (1f - k), Mathf.Cos(t) * 2f * (1f - k));

                float flick = 0.85f + 0.15f * Mathf.PerlinNoise(t * 20f, 0f);
                mpb.SetColor("_Color", new Color(6f, 3f, 1.2f) * flick);
                foreach (var r in flameRs) { r.SetPropertyBlock(mpb); r.transform.localScale = new Vector3(0.9f, 3f + 2f * flick, 0.9f); }
                flameLight.intensity = 8f * flick;
                var em = dust.emission;
                em.rateOverTime = Mathf.Lerp(0f, 260f, Mathf.InverseLerp(60f, 3f, h));

                // camera: low wide shot, then a closer orbit
                Vector3 look = lander.position + Vector3.up * 4f;
                Vector3 camPos = k < 0.55f
                    ? final + new Vector3(-55f, 6f, -70f)
                    : final + Quaternion.Euler(0f, Mathf.Lerp(-35f, -5f, (k - 0.55f) / 0.45f), 0f) * new Vector3(0f, 7f, -32f);
                camPos.y = Mathf.Max(camPos.y, World.I.Builder.Terrain.SampleHeight(camPos) + 2f);
                cam.position = Vector3.Lerp(cam.position, camPos, k < 0.05f ? 1f : Time.deltaTime * 2f);
                cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(look - cam.position), k < 0.05f ? 1f : Time.deltaTime * 4f);
                yield return null;
            }

            // touchdown
            lander.position = final;
            lander.rotation = Quaternion.identity;
            if (roar) Destroy(roar);
            if (blast) Destroy(blast);
            Sfx.Play(Sfx.Thud, 1f, 0f);                              // the legs take the weight
            Destroy(flames.gameObject);
            dust.Emit(400);
            var dem = dust.emission; dem.rateOverTime = 0f;
            Destroy(dust.gameObject, 8f);
            Sfx.Play(Sfx.Thud, 1f, 0f);
            for (int i = 0; i < 12; i++) { cam.position += Random.insideUnitSphere * 0.25f * (1f - i / 12f); yield return null; }
            if (terminal) terminal.gameObject.SetActive(true);
            if (airlock) airlock.gameObject.SetActive(true);

            if (!skip)
            {
                Game.I.ShowBanner((L.En ? "CONTACT CONFIRMED" : "CONTACT CONFIRMÉ"), (L.En ? "Successful landing on the edge of the ice crater, the reason for this base. Deploying the solar panels and the ramp." : "Atterrissage réussi au bord du cratère de glace, la raison de cette base. Déploiement des panneaux solaires et de la rampe."), UI.Gold);
                // camera frames the hatch while the lander unfolds
                Vector3 doorView = final + new Vector3(9f, 4.5f, -17f);
                const float unfold = 4.5f;
                for (float w = 0f; w < unfold && !SkipPressed(); w += Time.deltaTime)
                {
                    float solar = Mathf.Clamp01((w - 0.4f) / 2.2f);
                    float ramp = Mathf.Clamp01((w - 1.6f) / 2.6f);
                    Ship.SetDeploy(ramp, solar);
                    if (Random.value < Time.deltaTime * 6f) Sfx.Play(Sfx.Click, 0.4f, 0.3f);
                    cam.position = Vector3.Lerp(cam.position, doorView, Time.deltaTime * 1.5f);
                    cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(final + Vector3.up * 3f - cam.position), Time.deltaTime * 3f);
                    yield return null;
                }
                Sfx.Play(Sfx.Thud, 0.5f, 0f);
            }
            Ship.SetDeploy(1f, 1f);

            // the astronaut starts inside the lander: the camera closes in on the open hatch, a short fade,
            // and we are in the cabin facing the ramp (PIP rolls out first)
            var fade = HUD.CreateCanvas("IntroFade", 50);
            var black = UI.Panel(fade.transform, "Black", new Color(0f, 0f, 0f, 0f));
            black.sprite = null;
            black.rectTransform.Stretch();
            Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
            Vector3 hatch = lander.TransformPoint(new Vector3(0f, Ship.FloorY + 1.6f, -(Ship.Radius + 3f)));
            for (float k = 0f; k < 1f; k += Time.deltaTime / 1.1f)
            {
                float e = Mathf.SmoothStep(0f, 1f, k);
                cam.position = Vector3.Lerp(p0, hatch, e);
                cam.rotation = Quaternion.Slerp(r0, Quaternion.LookRotation(lander.TransformPoint(new Vector3(0f, Ship.FloorY + 1.4f, 0f)) - cam.position), e);
                black.color = new Color(0f, 0f, 0f, Mathf.InverseLerp(0.55f, 1f, k));
                yield return null;
            }
            black.color = Color.black;
            var motor = FindAnyObjectByType<PlayerMotor>();
            if (motor) motor.Teleport(lander.TransformPoint(new Vector3(1.1f, Ship.FloorY + 0.1f, -1.5f)), lander.eulerAngles.y + 209f);   // beside PIP, facing the hatch
            yield return null;
            cam.SetParent(head, false);
            cam.localPosition = Vector3.zero;
            cam.localRotation = Quaternion.identity;
            if (camFx) camFx.enabled = true;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.7f) { black.color = new Color(0f, 0f, 0f, 1f - k); yield return null; }
            Destroy(fade.gameObject);

            Playing = false;
            UI.Cinematic = false;
            UI.UpdateCursor();
            Game.I.Data.introDone = true;
            Tutorial();
            if (Rover.I) Rover.I.Begin(true);
            Destroy(this);
        }

        static bool SkipPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0);

        public static void Tutorial()
        {
            var g = Game.I;
            if (!g.Data.flagPlanted)
            {
                // the first mission alone on screen: the rest of the tutorial comes once the flag stands
                g.ShowBanner((L.En ? "FIRST MISSION" : "PREMIÈRE MISSION"), (L.En ? "Step out of the lander and plant the UN flag in the Martian ground, wherever you like." : "Sors du vaisseau et plante le drapeau de l'ONU sur le sol martien, où tu veux."), UI.Blue);
                return;
            }
            g.ShowBanner((L.En ? "WELCOME TO MARS" : "BIENVENUE SUR MARS"), (L.En ? "Your launcher releases O₂ and N₂ bubbles, which burst into the atmosphere." : "Ton lanceur lâche des bulles d'O₂ et de N₂, qui éclatent dans l'atmosphère."), UI.Orange);
            // (the water mission is now explained by PIP, the rover)
            g.ShowBanner((L.En ? "DIG THE GROUND" : "FOUILLE LE SOL"), (L.En ? "Fossils are buried: the area scanner marks them with a flag, then you just have to dig." : "Les fossiles sont enfouis : le scanner de zone les marque d'un drapeau, il ne reste qu'à fouiller."), UI.Gold);
            g.ShowBanner((L.En ? "YOUR LANDER" : "TON VAISSEAU"), (L.En ? "Walk up the ramp to enter the lander: your collection is on display there and the terminal opens the museum and the UN." : "Monte la rampe pour entrer dans le vaisseau : ta collection y est exposée et le terminal ouvre le musée et l'ONU."), UI.Blue);
            g.ShowBanner((L.En ? "MISSION ORDERS" : "ORDRES DE MISSION"), (L.En ? "Your next step is at the top right. The UN contracts are in the logbook [J]." : "Ta prochaine étape est en haut à droite. Les contrats de l'ONU sont dans le carnet [J]."), UI.Gold);
        }
    }
}
