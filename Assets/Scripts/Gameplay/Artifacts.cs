using UnityEngine;

namespace MarsBloom
{
    /// One hand-made procedural sculpture per treasure (≈0.6 m, centred on the origin).
    /// A model assigned in the ModelLibrary ("treasure_<id>") always takes priority.
    public static class ArtifactModel
    {
        public static Transform Build(TreasureDef t, Transform parent)
        {
            var root = new GameObject("Artifact_" + t.id).transform;
            root.SetParent(parent, false);
            var custom = ModelLibrary.Spawn("treasure_" + t.id, root);
            if (custom)
            {
                custom.localPosition = Vector3.down * 0.35f;
                Art.NoShadows(root.gameObject);
                return root;
            }

            Color rc = GameDB.RarityColor[(int)t.rarity];
            if (Toy.Treasure(t.id, root, rc))
            {
                Art.NoShadows(root.gameObject);
                return root;
            }
            var rarityGlow = Art.Emissive(rc * 0.4f, rc * 2.5f);
            var bone = Art.Lit(new Color(0.9f, 0.83f, 0.68f), 0.35f);
            var darkBone = Art.Lit(new Color(0.55f, 0.45f, 0.35f), 0.3f);
            var rust = Art.Lit(new Color(0.58f, 0.3f, 0.18f), 0.15f);
            var redStone = Art.Lit(new Color(0.68f, 0.36f, 0.22f), 0.2f);
            var glass = Art.A.bubbleMaterial;
            var obsidian = Art.Lit(new Color(0.04f, 0.04f, 0.06f), 0.95f, 0.2f);
            var gold = Art.Lit(new Color(1f, 0.75f, 0.3f), 0.85f, 1f);
            var bronze = Art.Lit(new Color(0.55f, 0.42f, 0.25f), 0.6f, 0.9f);
            var iron = Art.Lit(new Color(0.32f, 0.31f, 0.3f), 0.75f, 0.95f);
            var green = Art.Emissive(new Color(0.2f, 0.7f, 0.35f), new Color(0.4f, 2.2f, 0.8f));
            var teal = Art.Emissive(new Color(0.2f, 0.7f, 0.7f), new Color(0.4f, 2.6f, 2.4f));
            var pink = Art.Emissive(new Color(1f, 0.5f, 0.65f), new Color(2.5f, 0.8f, 1.2f));
            var blue = Art.Emissive(new Color(0.3f, 0.5f, 1f), new Color(0.6f, 1.2f, 4f));

            GameObject P(PrimitiveType p, Material m, Vector3 pos, Vector3 s, Vector3 rot = default) =>
                Art.Prim(p, p.ToString(), root, m, pos, s, false, Quaternion.Euler(rot));
            GameObject M(Mesh mesh, Material m, Vector3 pos, Vector3 s, Vector3 rot = default) =>
                Art.MeshObject(mesh.name, root, mesh, m, pos, s, Quaternion.Euler(rot));
            GameObject Rock(int v, Material m, Vector3 pos, Vector3 s) { var r = Art.RockObject("Matrix", root, v, m, false); r.transform.localPosition = pos; r.transform.localScale = s; return r; }

            switch (t.id)
            {
                // ----------------------------------------------------- fossils
                case "trilobite":
                    Rock(2, rust, new Vector3(0, -0.08f, 0), new Vector3(0.75f, 0.25f, 0.6f));
                    for (int i = 0; i < 7; i++)
                        P(PrimitiveType.Sphere, darkBone, new Vector3(0, 0.03f, -0.17f + i * 0.05f), new Vector3(0.28f - Mathf.Abs(i - 3) * 0.035f, 0.06f, 0.07f));
                    P(PrimitiveType.Sphere, darkBone, new Vector3(0, 0.04f, 0.2f), new Vector3(0.24f, 0.07f, 0.12f));
                    for (int e = 0; e < 6; e++) P(PrimitiveType.Sphere, rarityGlow, new Vector3(-0.075f + e * 0.03f, 0.08f, 0.23f), Vector3.one * 0.022f);
                    break;
                case "spiral":
                    Rock(4, redStone, new Vector3(0, -0.1f, 0), new Vector3(0.6f, 0.3f, 0.55f));
                    for (int i = 0; i < 22; i++)
                    {
                        float a = i * 0.55f, r = 0.02f + i * 0.0085f;
                        P(PrimitiveType.Sphere, i % 3 == 0 ? darkBone : bone, new Vector3(Mathf.Cos(a) * r, 0.05f + i * 0.004f, Mathf.Sin(a) * r), Vector3.one * (0.03f + i * 0.0045f));
                    }
                    break;
                case "tooth":
                    M(Art.Cone, darkBone, new Vector3(0, -0.3f, 0), new Vector3(0.16f, 0.6f, 0.1f), new Vector3(0, 0, -8f));
                    M(Art.Cone, bone, new Vector3(0, -0.28f, 0.01f), new Vector3(0.145f, 0.57f, 0.095f), new Vector3(0, 0, -8f));
                    for (int i = 0; i < 8; i++) P(PrimitiveType.Cube, darkBone, new Vector3(0.06f - i * 0.006f, -0.2f + i * 0.055f, 0), new Vector3(0.015f, 0.02f, 0.02f), new Vector3(0, 0, 45));
                    break;
                case "ammonite":
                {
                    var opal = Art.Emissive(new Color(0.6f, 0.8f, 0.9f), new Color(0.6f, 1.2f, 1.6f));
                    for (int i = 0; i < 26; i++)
                    {
                        float a = i * 0.5f, r = 0.015f + i * 0.009f;
                        P(PrimitiveType.Sphere, i % 2 == 0 ? opal : glass, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), new Vector3(0.04f + i * 0.005f, 0.04f + i * 0.005f, 0.09f));
                    }
                    break;
                }
                case "skull":
                    P(PrimitiveType.Sphere, bone, new Vector3(0, 0.05f, -0.05f), new Vector3(0.34f, 0.28f, 0.38f));
                    P(PrimitiveType.Sphere, bone, new Vector3(0, -0.02f, 0.2f), new Vector3(0.18f, 0.13f, 0.32f));
                    P(PrimitiveType.Sphere, obsidian, new Vector3(-0.09f, 0.08f, 0.1f), Vector3.one * 0.08f);
                    P(PrimitiveType.Sphere, obsidian, new Vector3(0.09f, 0.08f, 0.1f), Vector3.one * 0.08f);
                    P(PrimitiveType.Sphere, rarityGlow, new Vector3(0, 0.16f, 0.07f), Vector3.one * 0.06f);
                    for (int i = 0; i < 6; i++) M(Art.Cone, bone, new Vector3(-0.05f + i * 0.02f, -0.07f, 0.28f), new Vector3(0.015f, 0.04f, 0.015f), new Vector3(180, 0, 0));
                    break;
                case "olympian":
                    P(PrimitiveType.Cylinder, bone, Vector3.zero, new Vector3(0.36f, 0.09f, 0.36f));
                    P(PrimitiveType.Cylinder, darkBone, new Vector3(0, 0.1f, 0), new Vector3(0.32f, 0.02f, 0.32f));
                    M(Art.Cone, bone, new Vector3(0, 0.05f, -0.12f), new Vector3(0.1f, 0.3f, 0.1f), new Vector3(-30, 0, 0));
                    M(Art.Cone, bone, new Vector3(-0.15f, 0, 0), new Vector3(0.08f, 0.28f, 0.08f), new Vector3(0, 0, 80));
                    M(Art.Cone, bone, new Vector3(0.15f, 0, 0), new Vector3(0.08f, 0.28f, 0.08f), new Vector3(0, 0, -80));
                    M(Art.Torus, darkBone, new Vector3(0, 0, -0.05f), new Vector3(0.2f, 0.6f, 0.2f));
                    break;

                // ------------------------------------------------------- life
                case "stromatolite":
                {
                    Color[] bands = { new Color(0.62f, 0.3f, 0.18f), new Color(0.85f, 0.6f, 0.35f), new Color(0.45f, 0.22f, 0.15f), new Color(0.9f, 0.75f, 0.5f) };
                    for (int i = 0; i < 9; i++)
                        P(PrimitiveType.Cylinder, Art.Lit(bands[i % 4], 0.4f), new Vector3(0, -0.2f + i * 0.045f, 0), new Vector3(0.4f - i * 0.025f, 0.025f, 0.34f - i * 0.02f));
                    P(PrimitiveType.Sphere, Art.Lit(bands[3], 0.5f), new Vector3(0, 0.2f, 0), new Vector3(0.18f, 0.08f, 0.14f));
                    break;
                }
                case "biofilm":
                    P(PrimitiveType.Cube, redStone, Vector3.zero, new Vector3(0.55f, 0.08f, 0.4f), new Vector3(0, 15, 0));
                    for (int i = 0; i < 18; i++)
                    {
                        float a = i * 2.4f, r = 0.03f + i * 0.011f;
                        P(PrimitiveType.Sphere, green, new Vector3(Mathf.Cos(a) * r, 0.045f, Mathf.Sin(a) * r * 0.7f), new Vector3(0.05f, 0.01f, 0.05f));
                    }
                    break;
                case "salt_microbe":
                {
                    var salt = Art.Lit(new Color(0.95f, 0.92f, 0.9f), 0.9f);
                    P(PrimitiveType.Cube, salt, new Vector3(0, -0.05f, 0), Vector3.one * 0.24f, new Vector3(10, 25, 5));
                    P(PrimitiveType.Cube, salt, new Vector3(0.15f, -0.1f, 0.05f), Vector3.one * 0.14f, new Vector3(-5, 60, 12));
                    P(PrimitiveType.Cube, salt, new Vector3(-0.13f, -0.12f, -0.06f), Vector3.one * 0.12f, new Vector3(20, 10, -10));
                    P(PrimitiveType.Sphere, glass, new Vector3(0, 0.13f, 0), Vector3.one * 0.16f);
                    P(PrimitiveType.Sphere, green, new Vector3(0, 0.13f, 0), Vector3.one * 0.05f);
                    break;
                }
                case "ice_seed":
                {
                    var ice = Art.Lit(new Color(0.75f, 0.9f, 1f), 0.95f, 0.1f);
                    P(PrimitiveType.Cube, glass, Vector3.zero, Vector3.one * 0.34f, new Vector3(5, 20, 0));
                    P(PrimitiveType.Cube, ice, new Vector3(0, -0.12f, 0), new Vector3(0.36f, 0.1f, 0.36f), new Vector3(5, 20, 0));
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 0.7f;
                        P(PrimitiveType.Sphere, i < 2 ? rarityGlow : darkBone, new Vector3(Mathf.Cos(a) * 0.04f, -0.08f + i * 0.018f, Mathf.Sin(a) * 0.04f), Vector3.one * (0.07f - i * 0.004f));
                    }
                    break;
                }
                case "spore":
                    P(PrimitiveType.Sphere, Art.Lit(new Color(0.45f, 0.55f, 0.3f), 0.6f), Vector3.zero, new Vector3(0.3f, 0.38f, 0.3f));
                    for (int i = 0; i < 5; i++)
                        M(Art.Torus, teal, new Vector3(0, -0.12f + i * 0.06f, 0), new Vector3(0.3f - Mathf.Abs(i - 2) * 0.05f, 0.15f, 0.3f - Mathf.Abs(i - 2) * 0.05f));
                    P(PrimitiveType.Sphere, glass, Vector3.zero, new Vector3(0.36f, 0.44f, 0.36f));
                    break;
                case "colony":
                    Rock(6, redStone, new Vector3(0, -0.15f, 0), new Vector3(0.55f, 0.2f, 0.5f));
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 0.7f, r = 0.05f + (i % 3) * 0.06f;
                        var pos = new Vector3(Mathf.Cos(a) * r, -0.05f + (i % 4) * 0.05f, Mathf.Sin(a) * r);
                        P(PrimitiveType.Sphere, glass, pos, Vector3.one * (0.09f + (i % 3) * 0.03f));
                        P(PrimitiveType.Sphere, teal, pos, Vector3.one * 0.035f);
                    }
                    break;

                // ---------------------------------------------- civilisations
                case "pottery":
                {
                    var clay = Art.Lit(new Color(0.75f, 0.38f, 0.22f), 0.35f);
                    var glaze = Art.Lit(new Color(0.25f, 0.55f, 0.6f), 0.8f);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = -40f + i * 13f;
                        var q = Quaternion.Euler(0, a, 0);
                        Art.Prim(PrimitiveType.Cube, "Shard", root, i % 3 == 1 ? glaze : clay, q * new Vector3(0, 0, 0.25f) - Vector3.forward * 0.25f,
                            new Vector3(0.06f, 0.32f - Mathf.Abs(i - 3) * 0.04f, 0.025f), false, q);
                    }
                    P(PrimitiveType.Cube, rarityGlow, new Vector3(0, 0.04f, 0.012f), new Vector3(0.18f, 0.012f, 0.01f));
                    break;
                }
                case "coin":
                {
                    var alloy = Art.Lit(new Color(0.45f, 0.6f, 0.45f), 0.8f, 0.9f);
                    P(PrimitiveType.Cylinder, alloy, Vector3.zero, new Vector3(0.4f, 0.02f, 0.4f), new Vector3(90, 0, 0));
                    M(Art.Torus, alloy, Vector3.zero, new Vector3(0.4f, 0.15f, 0.4f), new Vector3(90, 0, 0));
                    P(PrimitiveType.Sphere, rarityGlow, new Vector3(-0.06f, 0.03f, -0.03f), new Vector3(0.09f, 0.09f, 0.03f));
                    P(PrimitiveType.Sphere, rarityGlow, new Vector3(0.08f, -0.05f, -0.03f), new Vector3(0.05f, 0.05f, 0.03f));
                    break;
                }
                case "tablet":
                    P(PrimitiveType.Cube, Art.Lit(new Color(0.4f, 0.37f, 0.35f), 0.3f), Vector3.zero, new Vector3(0.42f, 0.55f, 0.07f), new Vector3(0, 0, 4));
                    for (int i = 1; i <= 3; i++)
                        M(Art.Torus, rarityGlow, new Vector3(0, 0.03f, -0.04f), new Vector3(0.1f * i, 0.04f, 0.1f * i), new Vector3(90, 0, 0));
                    P(PrimitiveType.Sphere, blue, new Vector3(0.15f, 0.03f, -0.045f), Vector3.one * 0.045f);
                    P(PrimitiveType.Sphere, Art.Emissive(Color.yellow, new Color(4f, 3f, 1f)), new Vector3(0, 0.03f, -0.045f), Vector3.one * 0.05f);
                    break;
                case "mask":
                    P(PrimitiveType.Sphere, obsidian, Vector3.zero, new Vector3(0.36f, 0.48f, 0.16f));
                    P(PrimitiveType.Sphere, pink, new Vector3(-0.08f, 0.06f, -0.06f), new Vector3(0.08f, 0.05f, 0.04f));
                    P(PrimitiveType.Sphere, pink, new Vector3(0.08f, 0.06f, -0.06f), new Vector3(0.08f, 0.05f, 0.04f));
                    P(PrimitiveType.Cube, gold, new Vector3(0, -0.02f, -0.075f), new Vector3(0.015f, 0.3f, 0.01f));
                    P(PrimitiveType.Cube, gold, new Vector3(0, 0.15f, -0.065f), new Vector3(0.22f, 0.012f, 0.01f));
                    M(Art.Cone, gold, new Vector3(0, 0.22f, 0), new Vector3(0.12f, 0.12f, 0.05f));
                    break;
                case "memory":
                    M(Art.Crystal, Art.Emissive(new Color(0.7f, 0.5f, 1f), new Color(2.2f, 1.2f, 4f)), new Vector3(0, -0.25f, 0), new Vector3(0.35f, 0.55f, 0.35f));
                    M(Art.Crystal, glass, new Vector3(0, -0.26f, 0), new Vector3(0.42f, 0.6f, 0.42f));
                    M(Art.Torus, bronze, new Vector3(0, -0.2f, 0), new Vector3(0.3f, 0.3f, 0.3f));
                    for (int i = 0; i < 3; i++)
                        P(PrimitiveType.Cube, bronze, Quaternion.Euler(0, i * 120, 0) * new Vector3(0.12f, -0.27f, 0), new Vector3(0.03f, 0.12f, 0.03f), new Vector3(0, i * 120, 20));
                    break;
                case "key":
                    M(Art.Torus, bronze, new Vector3(0, 0.2f, 0), new Vector3(0.28f, 0.4f, 0.28f), new Vector3(90, 0, 0));
                    P(PrimitiveType.Sphere, rarityGlow, new Vector3(0, 0.2f, 0), Vector3.one * 0.08f);
                    P(PrimitiveType.Cylinder, bronze, new Vector3(0, -0.07f, 0), new Vector3(0.05f, 0.2f, 0.05f));
                    P(PrimitiveType.Cube, bronze, new Vector3(0.05f, -0.2f, 0), new Vector3(0.08f, 0.04f, 0.03f));
                    P(PrimitiveType.Cube, bronze, new Vector3(0.04f, -0.26f, 0), new Vector3(0.06f, 0.04f, 0.03f));
                    for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, gold, new Vector3(0, -0.1f + i * 0.04f, -0.026f), new Vector3(0.03f, 0.006f, 0.004f));
                    break;

                // --------------------------------------------------- meteorites
                case "chondrite":
                    Rock(1, Art.Lit(new Color(0.42f, 0.4f, 0.38f), 0.3f), Vector3.zero, new Vector3(0.5f, 0.38f, 0.42f));
                    for (int i = 0; i < 12; i++)
                        P(PrimitiveType.Sphere, i % 3 == 0 ? rarityGlow : Art.Lit(new Color(0.75f, 0.7f, 0.6f), 0.5f),
                            Random.insideUnitSphere * 0.17f + Vector3.forward * 0.1f, Vector3.one * Random.Range(0.025f, 0.05f));
                    break;
                case "tektite":
                    P(PrimitiveType.Sphere, obsidian, new Vector3(0, -0.06f, 0), new Vector3(0.26f, 0.26f, 0.26f));
                    M(Art.Cone, obsidian, new Vector3(0, 0.02f, 0), new Vector3(0.25f, 0.34f, 0.25f));
                    for (int i = 0; i < 4; i++) M(Art.Torus, Art.Lit(new Color(0.1f, 0.1f, 0.12f), 0.9f), new Vector3(0, -0.12f + i * 0.06f, 0), new Vector3(0.26f - i * 0.04f, 0.1f, 0.26f - i * 0.04f));
                    break;
                case "siderite":
                    P(PrimitiveType.Cube, iron, Vector3.zero, new Vector3(0.48f, 0.36f, 0.06f), new Vector3(0, 0, 8));
                    for (int i = 0; i < 9; i++)
                        P(PrimitiveType.Cube, Art.Lit(new Color(0.75f, 0.75f, 0.78f), 0.95f, 1f), new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.12f, 0.12f), -0.032f),
                            new Vector3(0.22f, 0.008f, 0.005f), new Vector3(0, 0, (i % 3) * 60f + 8f));
                    Rock(3, rust, new Vector3(0, 0, 0.04f), new Vector3(0.5f, 0.38f, 0.1f));
                    break;
                case "pallasite":
                {
                    var olivine = Art.Emissive(new Color(0.5f, 0.75f, 0.2f), new Color(1.2f, 2.2f, 0.3f));
                    P(PrimitiveType.Cube, iron, Vector3.zero, new Vector3(0.46f, 0.4f, 0.05f), new Vector3(0, 0, -6));
                    for (int i = 0; i < 14; i++)
                        P(PrimitiveType.Sphere, olivine, new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.15f, 0.15f), -0.02f), Vector3.one * Random.Range(0.04f, 0.08f));
                    break;
                }
                case "core":
                {
                    var r = Rock(9, iron, Vector3.zero, Vector3.one * 0.42f);
                    M(Art.Torus, blue, Vector3.zero, new Vector3(0.6f, 0.2f, 0.6f), new Vector3(20, 0, 10));
                    M(Art.Torus, blue, Vector3.zero, new Vector3(0.55f, 0.2f, 0.55f), new Vector3(-30, 60, 0));
                    break;
                }
                default:
                    P(PrimitiveType.Sphere, rarityGlow, Vector3.zero, Vector3.one * 0.3f);
                    break;
            }
            Art.NoShadows(root.gameObject);
            return root;
        }
    }
}
