using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The first mission: the commander lands holding nothing but the ONU flag (Organisation des Nations
    /// Ultra-pétillantes) and plants it wherever they like on
    /// the Martian ground. Once it stands, the base equipment (bubble cannon, pick, vacuum) is handed out.
    public class UNFlag : MonoBehaviour
    {
        public static UNFlag Planted { get; private set; }
        /// How far the flag can be planted (m, from the eyes).
        public const float Reach = 4.5f;

        // ---- dimensions (m)
        public const float PoleHeight = 3.4f;
        const float ClothW = 1.6f, ClothH = 1.05f;
        const int GridX = 20, GridY = 12;

        static Material clothMat;
        static Texture2D clothTex;

        // ------------------------------------------------------------------ the cloth's picture

        /// The flag of the ONU (Organisation des Nations Ultra-pétillantes), painted by code in white on its blue: a
        /// flat, bold emblem in the manner of the real international ones, readable from far off. In the middle, Mars
        /// seen from its north pole as a solid white disc cut by blue meridians and latitude circles, inside a soap
        /// bubble drawn as one ring with a single curved glint. Round it, the two olive branches: each a curved stem
        /// with seven almond leaves, and, the one joke, the stems' lower ends crossing and closing into a bubble wand's
        /// loop. One small bubble rises between the tips. Nothing else: no strings of beads, no confetti.
        static Texture2D ClothTexture()
        {
            if (clothTex) return clothTex;
            const int W = 512, H = 336;
            var px = new Color32[W * H];
            var blue = new Color(0.22f, 0.52f, 0.93f);
            var white = new Color(0.97f, 0.97f, 0.95f);
            Vector2 c = new Vector2(W * 0.5f, H * 0.53f);
            const float R = 84f;                        // the bubble's ring (px)
            const float Rp = R * 0.72f;                 // Mars, inside it
            const float Wreath = R + 26f;               // radius of the branches' stems

            // the leaves: seven a side along the stem, alternately out and in, pointing up the stem, smaller near the tip
            var leaves = new List<(Vector2 p, float a, float b, float rot)>();
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 7; i++)
                {
                    float t = i / 6f;
                    float ang = Mathf.Lerp(-50f, 68f, t) * Mathf.Deg2Rad;
                    Vector2 radial = new Vector2(side * Mathf.Cos(ang), Mathf.Sin(ang));
                    Vector2 tangent = new Vector2(-side * Mathf.Sin(ang), Mathf.Cos(ang));     // up the stem
                    float s = i % 2 == 0 ? 1f : -1f;
                    float len = Mathf.Lerp(22f, 13f, t), wid = Mathf.Lerp(7.5f, 5f, t);
                    Vector2 dir = (tangent + radial * s * 0.6f).normalized;
                    Vector2 at = c + radial * Wreath + dir * (len * 0.85f);
                    leaves.Add((at, len, wid, Mathf.Atan2(dir.y, dir.x)));
                }
            Vector2 loop = c + new Vector2(0f, -Wreath - 14f);                  // the wand's loop where the stems cross
            Vector2 rise = c + new Vector2(0f, R + 36f);                        // the one bubble rising between the tips

            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f), d = p - c;
                    float r = d.magnitude;
                    float ink = 0f;
                    // the bubble: one ring, one curved glint up on the left
                    ink = Mathf.Max(ink, Line(Mathf.Abs(r - R), 2.4f));
                    float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;                 // 0 = right, 90 = up
                    if (deg > 115f && deg < 160f)
                        ink = Mathf.Max(ink, Line(Mathf.Abs(r - (R - 8f)), 0.5f + 2.6f * Mathf.Sin((deg - 115f) / 45f * Mathf.PI)));
                    // Mars: a white disc, cut in blue by two latitude circles, four meridians and the cap's ring
                    if (r <= Rp)
                    {
                        float cut = 0f;
                        cut = Mathf.Max(cut, Line(Mathf.Abs(r - Rp * 0.36f), 1.3f));
                        cut = Mathf.Max(cut, Line(Mathf.Abs(r - Rp * 0.7f), 1.3f));
                        if (r > Rp * 0.36f)
                            for (int m = 0; m < 4; m++)
                            {
                                float a = m * Mathf.PI / 4f;
                                cut = Mathf.Max(cut, Line(Mathf.Abs(Vector2.Dot(d, new Vector2(-Mathf.Sin(a), Mathf.Cos(a)))), 1.2f));
                            }
                        cut = Mathf.Max(cut, Line(Mathf.Abs(r - Rp * 0.14f), 1.1f));
                        float disc = Mathf.Clamp01((Rp - r) * 0.8f);
                        ink = Mathf.Max(ink, disc * (1f - cut));
                    }
                    // the stems: arcs open at the top, running down and in to cross over the wand's loop
                    if (Mathf.Abs(r - Wreath) < 2.6f && d.y > -Wreath * 0.8f && d.y < Wreath * 0.9f) ink = Mathf.Max(ink, 1f);
                    if (d.y <= -Wreath * 0.8f + 1f)
                    {
                        // from the arcs' lower ends straight down to the loop, crossing
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector2 a0 = c + new Vector2(side * Wreath * 0.6f, -Wreath * 0.8f), a1 = loop + new Vector2(-side * 7f, 6f);
                            ink = Mathf.Max(ink, Line(Segment(p, a0, a1), 2.2f));
                        }
                    }
                    ink = Mathf.Max(ink, Line(Mathf.Abs((p - loop).magnitude - 8f), 2f));
                    // the leaves
                    foreach (var l in leaves)
                        if ((p - l.p).sqrMagnitude < (l.a + 3f) * (l.a + 3f)) ink = Mathf.Max(ink, Blob(p - l.p, Vector2.zero, l.a, l.b, l.rot));
                    // the rising bubble: a ring and its glint
                    float rb = (p - rise).magnitude;
                    ink = Mathf.Max(ink, Line(Mathf.Abs(rb - 8f), 1.4f));
                    ink = Mathf.Max(ink, Mathf.Clamp01((2.2f - (p - rise - new Vector2(-3f, 3f)).magnitude) * 1.2f));
                    // a slightly darker hem round the cloth
                    float hem = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y));
                    var col = Color.Lerp(blue, white, Mathf.Clamp01(ink));
                    if (hem < 6f) col *= 0.86f;
                    px[y * W + x] = col;
                }
            clothTex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "UNFlag", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            clothTex.SetPixels32(px);
            clothTex.Apply(true);
            return clothTex;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        static float Line(float dist, float halfWidth) => Mathf.Clamp01(halfWidth + 0.7f - dist);

        static float Blob(Vector2 d, Vector2 at, float a, float b, float rot)
        {
            Vector2 q = d - at;
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            float u = q.x * cs + q.y * sn, v = -q.x * sn + q.y * cs;
            return Mathf.Clamp01((1f - (u * u) / (a * a) - (v * v) / (b * b)) * 4f);
        }

        static Material ClothMaterial()
        {
            if (clothMat) return clothMat;
            // a touch of self-illumination from the same picture: under the orange Martian light the UN blue
            // would otherwise read grey-green and the white emblem tan
            clothMat = new Material(Art.Emissive(Color.white, Color.black)) { name = "UNFlagCloth" };
            clothMat.SetTexture("_BaseMap", ClothTexture());
            clothMat.mainTexture = ClothTexture();
            clothMat.SetColor("_BaseColor", Color.white);
            clothMat.SetFloat("_Smoothness", 0.15f);
            clothMat.SetTexture("_EmissionMap", ClothTexture());
            clothMat.SetColor("_EmissionColor", new Color(0.32f, 0.34f, 0.38f));
            clothMat.EnableKeyword("_EMISSION");
            // (the cloth mesh has two real faces, each with its own normals: no culling trick, both sides lit right)
            return clothMat;
        }

        // ------------------------------------------------------------------ the model

        /// The flag model, base at the origin, pole along +Y (3,4 m), cloth towards +X. Returns the cloth.
        public static Transform Build(Transform parent)
        {
            var pole = Toy.White;
            var metal = Toy.Steel;
            var bronze = Toy.Bronze;
            const float H = PoleHeight;
            // telescopic pole: a thick lower tube with a rubber grip, a thinner upper one, bronze collars
            Art.Prim(PrimitiveType.Cylinder, "PoleLow", parent, pole, new Vector3(0f, H * 0.27f, 0f), new Vector3(0.075f, H * 0.27f, 0.075f));
            Art.Prim(PrimitiveType.Cylinder, "PoleHigh", parent, pole, new Vector3(0f, H * 0.77f, 0f), new Vector3(0.058f, H * 0.23f, 0.058f));
            Art.Prim(PrimitiveType.Cylinder, "Collar", parent, bronze, new Vector3(0f, H * 0.54f, 0f), new Vector3(0.1f, 0.045f, 0.1f));
            Art.Prim(PrimitiveType.Cylinder, "Grip", parent, Toy.Rubber, new Vector3(0f, 1.05f, 0f), new Vector3(0.088f, 0.22f, 0.088f));
            Art.Prim(PrimitiveType.Cylinder, "TopCap", parent, bronze, new Vector3(0f, H - 0.01f, 0f), new Vector3(0.085f, 0.03f, 0.085f));
            Art.Prim(PrimitiveType.Sphere, "Finial", parent, bronze, new Vector3(0f, H + 0.09f, 0f), Vector3.one * 0.15f);
            Art.Prim(PrimitiveType.Capsule, "FinialTip", parent, bronze, new Vector3(0f, H + 0.2f, 0f), new Vector3(0.05f, 0.08f, 0.05f));
            // the spike driven into the regolith, a foot collar with three fins
            Art.Prim(PrimitiveType.Cylinder, "Spike", parent, metal, new Vector3(0f, -0.2f, 0f), new Vector3(0.045f, 0.22f, 0.045f));
            Art.Prim(PrimitiveType.Cylinder, "Foot", parent, metal, new Vector3(0f, 0.06f, 0f), new Vector3(0.13f, 0.06f, 0.13f));
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 120f + 30f, 0f);
                Art.Prim(PrimitiveType.Cube, "Fin", parent, metal, q * new Vector3(0f, 0.08f, 0.09f), new Vector3(0.012f, 0.16f, 0.1f), false, q);
            }
            // mission plaque at chest height
            Art.Prim(PrimitiveType.Cube, "Plaque", parent, bronze, new Vector3(0f, 1.45f, -0.045f), new Vector3(0.1f, 0.14f, 0.012f));
            // the cross-arm holding the cloth out (no wind to do it on Mars, as with the Apollo flags), its hinge, its tip
            float armY = H - 0.1f;
            Art.Prim(PrimitiveType.Cylinder, "Arm", parent, pole, new Vector3(ClothW * 0.5f + 0.06f, armY, 0f), new Vector3(0.035f, ClothW * 0.5f + 0.05f, 0.035f), false, Quaternion.Euler(0f, 0f, 90f));
            Art.Prim(PrimitiveType.Cube, "Hinge", parent, metal, new Vector3(0.05f, armY, 0f), new Vector3(0.1f, 0.08f, 0.08f));
            Art.Prim(PrimitiveType.Sphere, "ArmEnd", parent, bronze, new Vector3(ClothW + 0.12f, armY, 0f), Vector3.one * 0.06f);
            // rings tying the cloth's side to the pole
            for (int i = 0; i < 3; i++)
                Art.Prim(PrimitiveType.Cylinder, "Ring", parent, metal, new Vector3(0f, armY - 0.06f - i * (ClothH - 0.1f) / 2f, 0f), new Vector3(0.085f, 0.012f, 0.085f));

            var c = new GameObject("Cloth").transform;
            c.SetParent(parent, false);
            c.localPosition = new Vector3(0.06f, armY - 0.03f, 0f);
            c.gameObject.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = "UNFlagCloth" };
            c.gameObject.AddComponent<MeshRenderer>().sharedMaterial = ClothMaterial();
            c.gameObject.AddComponent<FlagCloth>().Shape(0f);
            foreach (var col in parent.GetComponentsInChildren<Collider>()) Destroy(col);
            return c;
        }

        /// The cloth: a grid hanging from the arm, with soft vertical folds that drift slowly in the thin wind.
        public class FlagCloth : MonoBehaviour
        {
            Mesh mesh;
            Vector3[] verts;
            float phase;

            public void Shape(float time)
            {
                if (!mesh)
                {
                    phase = Random.Range(0f, 10f);
                    mesh = GetComponent<MeshFilter>().sharedMesh;
                    // two sheets of the same grid: the front, and the back with its triangles turned round
                    int n = (GridX + 1) * (GridY + 1);
                    verts = new Vector3[n * 2];
                    var uv = new Vector2[n * 2];
                    var tris = new int[GridX * GridY * 12];
                    for (int y = 0; y <= GridY; y++)
                        for (int x = 0; x <= GridX; x++)
                            uv[y * (GridX + 1) + x] = uv[n + y * (GridX + 1) + x] = new Vector2(x / (float)GridX, 1f - y / (float)GridY);
                    int t = 0;
                    for (int y = 0; y < GridY; y++)
                        for (int x = 0; x < GridX; x++)
                        {
                            int i = y * (GridX + 1) + x;
                            tris[t++] = i; tris[t++] = i + 1; tris[t++] = i + GridX + 1;
                            tris[t++] = i + 1; tris[t++] = i + GridX + 2; tris[t++] = i + GridX + 1;
                            int j = n + i;
                            tris[t++] = j; tris[t++] = j + GridX + 1; tris[t++] = j + 1;
                            tris[t++] = j + 1; tris[t++] = j + GridX + 1; tris[t++] = j + GridX + 2;
                        }
                    Fill(time);
                    mesh.vertices = verts;
                    mesh.uv = uv;
                    mesh.triangles = tris;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    return;
                }
                Fill(time);
                mesh.vertices = verts;
                mesh.RecalculateNormals();
            }

            void Fill(float time)
            {
                for (int y = 0; y <= GridY; y++)
                    for (int x = 0; x <= GridX; x++)
                    {
                        float u = x / (float)GridX, v = y / (float)GridY;
                        // folds: two waves along the width, free towards the end, held at the pole and along the arm
                        float free = Mathf.Pow(u, 0.8f);
                        float fold = Mathf.Sin(u * 9.5f + time * 0.9f + phase) * 0.05f + Mathf.Sin(u * 4f - time * 0.5f) * 0.035f;
                        float z = fold * free * (0.45f + 0.55f * v);
                        float sag = -0.05f * u * u * v;          // the lower free corner sags a little
                        var pt = new Vector3(u * ClothW, -v * ClothH + sag, z);
                        verts[y * (GridX + 1) + x] = pt;
                        verts[(GridX + 1) * (GridY + 1) + y * (GridX + 1) + x] = pt;
                    }
            }

            void Update()
            {
                if (Time.deltaTime > 0f) Shape(Time.time);
            }
        }

        // ------------------------------------------------------------------ in the world

        /// The flag standing on the ground (planting animation when `animate`).
        public static UNFlag Spawn(Vector3 ground, float yaw, bool animate)
        {
            if (Planted) Destroy(Planted.gameObject);
            var go = new GameObject("UNFlag");
            go.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f));
            var f = go.AddComponent<UNFlag>();
            var model = new GameObject("Model").transform;
            model.SetParent(go.transform, false);
            Build(model);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, PoleHeight * 0.5f, 0f); col.height = PoleHeight; col.radius = 0.12f;
            // the regolith pushed up round the foot when it was driven in
            var mound = Art.Prim(PrimitiveType.Sphere, "Mound", go.transform, Art.Lit(new Color(0.5f, 0.28f, 0.18f), 0.08f), new Vector3(0f, -0.03f, 0f), new Vector3(0.55f, 0.12f, 0.55f));
            Destroy(mound.GetComponent<Collider>());
            Planted = f;
            if (animate) f.StartCoroutine(f.Plant(model));
            return f;
        }

        IEnumerator Plant(Transform model)
        {
            // raised high, then driven in with two strokes
            model.localPosition = Vector3.up * 0.9f;
            for (int stroke = 0; stroke < 2; stroke++)
            {
                Vector3 from = model.localPosition, to = stroke == 0 ? Vector3.up * 0.35f : Vector3.zero;
                for (float t = 0f; t < 0.18f; t += Time.deltaTime)
                {
                    model.localPosition = Vector3.Lerp(from, to, (t / 0.18f) * (t / 0.18f));
                    yield return null;
                }
                model.localPosition = to;
                Sfx.Play(Sfx.Thud, 0.7f, 0.1f);
                Juice.Dust(transform.position + Vector3.up * 0.1f, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.7f), 10, 1.6f);
                Juice.Debris(transform.position + Vector3.up * 0.1f, Vector3.up, new Color(0.42f, 0.23f, 0.15f), 6, 2.5f);
                Juice.Shake(0.05f, 0.15f);
                yield return new WaitForSeconds(0.25f);
            }
        }

        /// Reloading a save: the flag stands where it was planted.
        public static void Restore()
        {
            var d = Game.I.Data;
            if (d.flagPlanted && d.flagPos != Vector3.zero && !Planted) Spawn(d.flagPos, d.flagYaw, false);
        }

        /// Left click with the flag in hand, aiming at the ground: it is planted and the equipment arrives.
        public static void PlantHere(Vector3 ground, float yaw)
        {
            var g = Game.I;
            var d = g.Data;
            if (d.flagPlanted) return;
            d.flagPlanted = true;
            d.flagPos = ground;
            d.flagYaw = yaw;
            Spawn(ground, yaw, true);
            Sfx.Play(Sfx.Fanfare, 0.6f);
            g.ShowBanner((L.En ? "MARS · UN MISSION" : "MARS · MISSION DE L'ONU"), (L.En ? $"Sol {d.sol}: the UN flag flies over Arcadia Planitia. Your equipment is arriving: bubble pistol (1), pick (2), vacuum (3), area scanner (4), bubble bazooka (5)." : $"Sol {d.sol} : le drapeau de l'ONU flotte sur Arcadia Planitia. Ton équipement arrive : pistolet à bulles (1), pioche (2), aspirateur (3), scanner de zone (4), bazooka à bulles (5)."), UI.Blue);
            IntroSequence.Tutorial();
            g.RaiseChanged();
            g.Save();
        }
    }
}
