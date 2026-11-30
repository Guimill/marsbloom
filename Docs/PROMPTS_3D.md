# Mars Bloom — Prompts de génération 3D (Meshy, Tripo, Rodin…)

## 1. Workflow

1. Génère le modèle (Text-to-3D, ou mieux : Image-to-3D à partir d'un concept, voir §3).
2. Exporte en **GLB** (ou FBX) avec textures **PBR**.
3. Renomme le fichier avec la **clé du slot** (colonne « Fichier ») et dépose-le dans `Assets/Art/Models/`.
   - Décor aléatoire : dépose dans `Assets/Art/Models/Rocks/`, `Plants/`, `Trees/`, `Petrified/` ou `Camp/` (nom libre).
4. Dans Unity : **Mars Bloom > Models > Auto-assign**. La console affiche le rapport (slots remplis, nombre de triangles).
5. Si un modèle arrive couché ou à l'envers : sélectionne `Assets/Art/ModelLibrary.asset` et règle `Rotation` / `Size Multiplier` du slot.

Le jeu met automatiquement chaque modèle à l'échelle (hauteur cible ci-dessous) et le pose au sol.
Un slot vide garde le modèle procédural : tu peux remplacer les objets un par un.

### Réglages recommandés (Meshy)
- Art style : **Realistic** · PBR : **on** · Texture : 2K max
- **Remesh** : 8–15k triangles pour les machines, 3–8k pour les trésors, 20–40k pour le vaisseau
- Symétrie : auto · Pose : n/a
- Licence : pour un jeu **commercial**, utilise un plan payant (les plans gratuits imposent en général une attribution CC BY et des modèles publics — vérifie les conditions en vigueur).

## 2. Direction artistique — « cartoon chunky × SF rétro artisanale »

Inspiration : la lisibilité et les formes généreuses des jeux de creusage cartoon, mêlées à la SF
bricolée et chaleureuse des jeux d'exploration spatiale indé (bois, cuivre, toile, rivets, néons doux).
On ne copie aucun jeu : on vise une **ambiance**.

Règles :
- **Formes** : volumes épais et arrondis, proportions légèrement exagérées (poignées grosses, têtes d'outil larges), silhouette lisible de loin.
- **Matières** : métal peint écaillé, cuivre et laiton, caoutchouc, un peu de bois et de toile — usé, réparé, rafistolé (rubans adhésifs, rivets, vis apparentes).
- **Couleurs** : palette chaude et saturée (orange, crème, turquoise, vert sapin), petits éléments lumineux turquoise/vert.
- **Texture** : peinte à la main / stylisée mais avec PBR propre (pas de photoréalisme bruité).

> **Style suffix (objets, outils, machines, vaisseau) :** `stylized cartoon sci-fi game asset, chunky rounded shapes, slightly exaggerated proportions, bold readable silhouette, handmade retro space-program look with painted metal, brass and rubber parts, visible rivets and patched repairs, warm saturated colors with small glowing teal details, hand-painted PBR textures, single object, isolated on plain background`

> **Artifact suffix (trésors) :** `stylized cartoon game collectible, chunky readable shape, slightly exaggerated proportions, hand-painted PBR textures, soft glow accents, single object, no base, no text`

Palette : crème `#F2E6D0` · orange `#FF8A3D` · turquoise `#3FD6C6` · vert sapin `#2F6B4F` · laiton `#C9A048` · rouille martienne `#B8693F`.

### Outils en main (prioritaires)
| Fichier | Taille | Prompt |
|---|---|---|
| `tool_bubblewand.glb` | 0.3 m | `oversized toy bubble blower wand turned into a space gadget, chunky pink rubber grip, big turquoise ring loop, small brass soap tank with a dial, a strip of tape` + style suffix |
| `tool_icepick.glb` | 0.45 m | `chunky cartoon ice pick for astronauts, thick orange insulated handle with rubber grip bands, oversized brass and steel pick head, wrist strap, little turquoise LED` + style suffix |
| `tool_laser.glb` | 0.45 m | `chunky retro-futuristic mining laser pistol, cream painted body, copper cooling coils, big glowing red lens, oversized trigger, riveted panels` + style suffix |
| `tool_vacuum.glb` | 0.5 m | `cartoon atmospheric vacuum gadget, wide brass funnel, transparent green gas canister with swirling smoke, flexible ribbed hose, pressure gauge` + style suffix |
| `tool_seedgun.glb` | 0.45 m | `chunky seed launcher gun, glass seed hopper filled with glowing green seed pods, wooden grip, brass barrel with leaf decoration, cream and green paint` + style suffix |

## 3. Astuce qualité : Image-to-3D

Les outils 3D donnent de bien meilleurs résultats à partir d'une **image de concept** que d'un texte seul.
Génère d'abord une image (Higgsfield, Midjourney, Flux, etc.) avec le même prompt + `3/4 view, white background, full object visible`, puis passe-la en Image-to-3D. Garde les mêmes réglages de lumière/style pour toutes les images afin que le jeu reste cohérent.

---

## 4. Vaisseau & logistique

| Fichier | Hauteur | Prompt |
|---|---|---|
| `ship_lander.glb` | 12 m | `Compact crewed Mars lander, squat cylindrical habitat module with domed top, four angled landing legs with round gold-foil footpads, deployable boarding ramp on one side, two folding solar panel wings, small portholes with warm interior light, antenna mast, orange stripe around the hull` + style |
| `ship_droppod.glb` | 2.6 m | `Small orbital cargo drop pod, conical heat shield underneath with scorched ablative tiles, cylindrical body with blue United Nations band and cargo latches, retro thruster nozzles, parachute housing on top` + style |
| `ship_terminal.glb` | 1.7 m | `Rugged outdoor computer terminal on a pedestal, angled screen with teal glow, chunky keyboard, cable conduits, small antenna, ruggedised for Mars dust storms` + style |
| `tool_bubblewand.glb` | 0.3 m | `Toy-like bubble blowing wand redesigned as a scientific instrument, ergonomic pink grip, translucent blue loop ring, small gas canister on the handle, playful but high-tech` + style |

## 5. Machines de terraformation

| Fichier | Hauteur | Prompt |
|---|---|---|
| `machine_algae.glb` | 1.4 m | `Circular algae bioreactor tank, glass cylinder filled with glowing green cyanobacteria water, metal base ring with pipes and valves, small pump unit, bubbles inside` + style |
| `machine_bacteria.glb` | 1.3 m | `Cluster of three small bacterial culture vats, steel cylinders with domed translucent purple lids, glowing violet culture inside, connecting tubes, control box with indicator lights` + style |
| `machine_electrolyser.glb` | 2 m | `Ice electrolysis oxygen generator, boxy white machine with two vertical glowing blue electrolysis cells on top, ice intake hopper, steam vents, pressure gauges, hoses going into the ground` + style |
| `machine_nitrate_drill.glb` | 3 m | `Tripod mining drill rig for nitrate extraction, three splayed legs, central rotating drill shaft, orange motor housing on top, warning lights, dust collector bags` + style |
| `machine_converter.glb` | 4.5 m | `Industrial CO2 to oxygen conversion plant, large rectangular module with cyan glowing stripe, two tall exhaust stacks, large intake fan grille, radiator fins, catwalk railing, pipes` + style |
| `machine_reactor.glb` | 5.5 m | `Compact fusion nitrogen synthesis reactor, large white containment dome on a hexagonal base, glowing yellow-green energy ring around the dome, side cooling tower with beacon light, heavy cables, hazard markings without text` + style |
| `machine_tree.glb` | 5 m | `Genetically engineered alien-looking tree adapted to Mars, thick smooth silver-green trunk, fan-shaped succulent leaves with dark red undersides, bioluminescent nodes along branches, roots gripping red rocky soil` + style *(sinon le jeu utilise les quiver trees Poly Haven)* |

## 6. Trésors (catalogue)

Taille cible : 0.7 m (plus grande dimension). Utilise le **suffixe Artifact**.

### Fossiles martiens
| Fichier | Prompt |
|---|---|
| `treasure_trilobite.glb` | `Fossil trilobite-like arthropod embedded in rusty red iron-rich stone, segmented shell, alien proportions with six eye bumps` |
| `treasure_spiral.glb` | `Fossilised spiral sea shell from an ancient Martian ocean, red sandstone matrix, delicate ridges, partially exposed` |
| `treasure_tooth.glb` | `Huge fossil predator tooth, 30 cm long, serrated edge, dark mineralised enamel with red oxide stains` |
| `treasure_ammonite.glb` | `Ammonite fossil completely replaced by iridescent opal, rainbow sheen, polished cross-section showing chambers` |
| `treasure_skull.glb` | `Fossil skull of an aquatic alien creature with three eye sockets, elongated snout, mineralised bone with red dust in crevices` |
| `treasure_olympian.glb` | `Gigantic fossil vertebra of a colossal alien creature, massive bone with wide processes, cracked, sandy red patina` |

### Traces de vie
| Fichier | Prompt |
|---|---|
| `treasure_stromatolite.glb` | `Cut stromatolite rock showing layered wavy bands of iron red and ochre, polished face, rough exterior` |
| `treasure_biofilm.glb` | `Flat slab of Martian rock covered by a thin fossilised green biofilm with fractal microbial patterns` |
| `treasure_salt_microbe.glb` | `Clear salt crystal cluster containing a tiny glowing microbe bubble trapped inside, cubic halite crystals` |
| `treasure_ice_seed.glb` | `Alien seed pod frozen inside a block of clear ice, spiral seed shape with ribbed husk, faint inner glow` |
| `treasure_spore.glb` | `Dormant alien spore, organic capsule with hexagonal surface pattern, slightly translucent membrane, faint bioluminescent veins` |
| `treasure_colony.glb` | `Living hibernating colony organism, cluster of soft translucent bulbs and coral-like branches, glowing teal core, sitting on red rock` |

### Anciennes civilisations
| Fichier | Prompt |
|---|---|
| `treasure_pottery.glb` | `Broken pottery shard from an ancient Martian civilisation, engraved spiral motifs, terracotta red clay, glaze remnants` |
| `treasure_coin.glb` | `Ancient alien coin made of unknown greenish alloy, embossed with two small moons and geometric glyphs, worn edges` |
| `treasure_tablet.glb` | `Stone tablet carved with an astronomical star map, concentric orbits, one blue planet circled, cracked corner` |
| `treasure_mask.glb` | `Ceremonial obsidian mask with rose quartz eyes, elegant alien face, gold inlay lines, polished glossy black stone` |
| `treasure_memory.glb` | `Singing memory crystal, elongated faceted crystal with internal glowing circuitry patterns, set in an ornate metal cradle` |
| `treasure_key.glb` | `Ornate ancient key of the Grand Canal, large ceremonial key in tarnished bronze-like alien metal, gemstone in the bow, intricate glyphs` |


## 6 bis. Nouveaux slots (outils SF, chauffage, météorites)

| Fichier | Taille | Prompt |
|---|---|---|
| `tool_seedgun.glb` | 0.45 m | `Handheld seed cannon for planting on Mars, compact sci-fi launcher with glowing green seed canister on top, short barrel, ergonomic grip, white casing with orange stripe` + style |
| `tool_drone.glb` | 0.9 m | `Small autonomous prospecting quadcopter drone, white rounded body, four ducted rotors, cyan scanning eye, sample-collection claw underneath` + style *(défaut : craft_racer de Kenney)* |
| `machine_ghg_factory.glb` | 3.6 m | `Greenhouse gas synthesis factory, compact industrial hall with three chimneys releasing pink vapour, chemical storage tank, magenta glowing band, pipes` + style |
| `machine_mirror.glb` | 3.6 m | `Ground receiver station for an orbital solar mirror, hexagonal mirrored petals around a glowing golden receiver core on a mast, heavy base` + style |
| `fx_meteor.glb` | 2.5 m | `Rough iron meteorite boulder, pitted regmaglypt surface, dark metallic, glowing hot cracks` + artifact suffix *(défaut : Kenney)* |

### Météorites (catégorie de trésors n°4) — suffixe Artifact
| Fichier | Prompt |
|---|---|
| `treasure_chondrite.glb` | `Chondrite meteorite fragment, grey stone with small round chondrules visible on a cut face, thin black fusion crust` |
| `treasure_tektite.glb` | `Black glass tektite, teardrop shape with flow ridges, glossy obsidian-like surface` |
| `treasure_siderite.glb` | `Iron-nickel meteorite slice with etched Widmanstätten crystal pattern, polished metallic face, rusty edges` |
| `treasure_pallasite.glb` | `Pallasite meteorite slab, translucent olive-green olivine crystals set in shiny metal matrix, backlit glow` |
| `treasure_core.glb` | `Fragment of an asteroid core, dense dark metal sphere with crystalline facets and faint magnetic blue glow` |

### Décor aléatoire supplémentaire
- `Assets/Art/Models/Wrecks/` — épaves (sondes, rovers, capsules crashées)
- `Assets/Art/Models/Crystals/` — formations de cristaux


## 6 ter. Eau, glace et aspirateur

| Fichier | Taille | Prompt |
|---|---|---|
| `tool_icepick.glb` | 0.45 m | `Sci-fi ice pick for planetary geology, orange insulated shaft, serrated titanium head, small LED lamp` + style |
| `tool_laser.glb` | 0.45 m | `Handheld mining laser, compact white body with red glowing emitter lens, cooling fins, ergonomic grip` + style |
| `tool_vacuum.glb` | 0.5 m | `Handheld atmospheric vacuum, wide intake funnel, green gas canister with gauge, flexible hose` + style |
| `machine_permafrost.glb` | 2.8 m | `Permafrost water extractor rig, rotating auger drilling into red soil, insulated blue water tank with level window, frost on pipes` + style |
| `machine_humidifier.glb` | 2.6 m | `Atmospheric humidifier tower, cylindrical body with three nozzles releasing white vapour plumes, blue glowing band` + style |

## 7. Plus tard (non branché dans le code)

- `player_hands.glb` — `First person astronaut gloved hands and forearms, white EVA suit sleeves with orange accents, rigged` + style (à animer avec Mixamo)
- `astronaut.glb` — `Full body astronaut in sleek white and orange Mars EVA suit, gold reflective visor, compact life-support backpack` + style
