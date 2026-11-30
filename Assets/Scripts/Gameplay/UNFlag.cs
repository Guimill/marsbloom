using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The first mission: the commander lands holding nothing but the UN flag and plants it wherever they like on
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

        /// The UN flag painted by code: the white emblem (the globe in azimuthal projection seen from the North
        /// pole: concentric circles, meridians, land masses) wreathed by two olive branches, on UN blue.
        static Texture2D ClothTexture()
        {
            if (clothTex) return clothTex;
            const int W = 512, H = 336;
            var px = new Color32[W * H];
            var blue = new Color(0.22f, 0.52f, 0.93f);
            var white = new Color(0.97f, 0.97f, 0.95f);
            Vector2 c = new Vector2(W * 0.5f, H * 0.53f);
            const float R = 92f;                        // globe radius (px)
            const float Wreath = R + 22f;               // radius of the olive branches' stems

            // olive leaves: two arcs of leaves from under the globe up to its shoulders, alternating each side of the stem
            var leaves = new List<(Vector2 p, Vector2 dir, float a, float b)>();
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f;
                    float ang = Mathf.Lerp(-100f, 72f, t) * Mathf.Deg2Rad;
                    Vector2 on = c + new Vector2(side * Mathf.Cos(ang) * Wreath, Mathf.Sin(ang) * Wreath);
                    Vector2 tan = new Vector2(-side * Mathf.Sin(ang), Mathf.Cos(ang));
                    Vector2 outward = (on - c).normalized;
                    float s = i % 2 == 0 ? 1f : -1f;
                    Vector2 dir = (tan + outward * 0.6f * s).normalized;
                    leaves.Add((on + outward * 9f * s + tan * 3f, dir, 13f - 3.5f * t, 5f - 1.3f * t));
                }

            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f), d = p - c;
                    float r = d.magnitude;
                    float ink = 0f;
                    if (r <= R + 2f)
                    {
                        // five concentric circles and eight meridians
                        for (int k = 1; k <= 5; k++) ink = Mathf.Max(ink, Line(Mathf.Abs(r - R * k / 5f), 1.8f));
                        if (r > R * 0.2f - 1f && r <= R)
                            for (int m = 0; m < 8; m++)
                            {
                                float a = m * Mathf.PI / 4f;
                                var along = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                                var n = new Vector2(-along.y, along.x);
                                if (Vector2.Dot(d, along) > 0f) ink = Mathf.Max(ink, Line(Mathf.Abs(Vector2.Dot(d, n)), 1.5f));
                            }
                        // stylised land masses
                        if (r <= R)
                        {
                            ink = Mathf.Max(ink, Blob(d, new Vector2(-28f, 18f), 26f, 14f, 0.5f) * 0.92f);
                            ink = Mathf.Max(ink, Blob(d, new Vector2(30f, -22f), 22f, 12f, -0.6f) * 0.92f);
                            ink = Mathf.Max(ink, Blob(d, new Vector2(18f, 40f), 16f, 9f, 1.2f) * 0.92f);
                            ink = Mathf.Max(ink, Blob(d, new Vector2(-36f, -38f), 14f, 8f, 0.2f) * 0.92f);
                        }
                    }
                    // the branches' stems, open at the top, crossing under the globe
                    if (Mathf.Abs(r - Wreath) < 2.2f && d.y < Wreath * 0.88f && Mathf.Abs(d.x) > 5f) ink = Mathf.Max(ink, 1f);
                    foreach (var l in leaves)
                    {
                        Vector2 q = p - l.p;
                        if (q.sqrMagnitude > 200f) continue;
                        float u = Vector2.Dot(q, l.dir), v = Vector2.Dot(q, new Vector2(-l.dir.y, l.dir.x));
                        float e = (u * u) / (l.a * l.a) + (v * v) / (l.b * l.b);
                        if (e < 1.15f) ink = Mathf.Max(ink, Mathf.Clamp01((1.15f - e) * 6f));
                    }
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
            g.ShowBanner("MARS · MISSION DE L'ONU", $"Sol {d.sol} : le drapeau de l'ONU flotte sur Arcadia Planitia. Ton équipement arrive : pistolet à bulles (1), pioche (2), aspirateur (3), scanner de zone (4), bazooka à bulles (5).", UI.Blue);
            IntroSequence.Tutorial();
            g.RaiseChanged();
            g.Save();
        }
    }
}
