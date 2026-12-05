# Mars Bloom — contexte à garder (décembre 2026)

Résumé de travail pour reprendre une session : modèles 3D style PIP, sound design, boucle de gameplay.
Règles générales : voir `CLAUDE.md` (sculpture SDF, 2-3 détails de récit, vérifier, pas de spoiler).

## 1. Modèles 3D « style PIP »
- Tout est sculpté en code avec `Sdf` (`Assets/Scripts/World/ToySdf.cs`) : unions douces `k`, puis creux
  (`CutBox`, `CutCyl`… avec matière intérieure), puis peinture (`PaintBox`, `PaintCyl`…). Surface nets, cache par
  clé (`BuildAsync(nom, parent, "cle_vN")`). Changer la forme = changer la clé (`_v2`…).
- Cellule 0,008-0,012 m pour les petites pièces, 0,018-0,02 m pour les grosses ; pièces ≥ 1,5 cellule d'épaisseur.
- Matières : `Toy.White`, `Toy.Orange`, `Toy.Steel`, `Toy.Dark`, `Toy.Shade`, `Toy.Bronze`, `Art.Lit(...)`.
- Colliders seulement pour les pièces ≥ 0,25-0,3 m (ex. réservoir de la cheminée : capsule + dessus plat).
- Pose au sol : `Machine.OnGround(pos, yaw, rayon)` incline selon la pente (machines, fantôme de livraison,
  capsules, caisses d'outils). Les plantes restent droites.
- Exemples récents : cheminée d'ergols (`WaterStation.BuildChimney`, clé `water_chimney_v1`), caisses d'outils de
  l'ONU (`ToolCache.Build` dans `Gameplay/Discoveries.cs`, clé `tool_cache_v1` : caisse éventrée, couvercle jeté,
  parachute déchiré, balise qui clignote), épaves (`WreckModels.cs`).
- Rendus d'icônes : `UI/Thumbs.cs` (`Tool`, `Machine`, `Treasure`, `Suit`, `ForSlot`).

## 2. Sound design (tout est synthétisé : `Core/Sfx.cs`, `Core/SfxJuice.cs`, `Core/Music.cs`)
- Sons ponctuels : `Sfx.Play` / `PlayPitched` sur un pool de 40 sources ; une source libre est prise d'abord
  (re-pitcher une source en lecture tordait la respiration = la « coupure toutes les 6 s »).
- Boucles : sans raccord (bruit prolongé puis fondu à puissance égale dans le début). Musique : 72 s, 4 couches
  (BASE, DANGER, WARMTH, LIFE) dosées par la terraformation ; chaque note finit sur un fondu de 60 ms.
- Respiration : inspiration 2,6 s, expiration 3,2 s, bords doux, l'expiration déborde sur l'inspiration suivante.
- Volumes réglés à la demande : pas et crissement de sable très bas (`Footprints.Walking` 0,015-0,045 ;
  atterrissage 0,06) ; PIP roule avec le bourdonnement de recharge (`ChargeLoop`, 3D, 2-30 m, pas de gravier) ;
  coup de pioche sur la glace = `Sfx.IceHit` (craquement + éclat bref, pas de « canette ») ; rétrofusées de
  l'atterrissage = grondement + souffle (`Intro.cs`).
- Export pour écouter : menu Unity « Mars Bloom > Debug > Exporter les sons » → `Captures/sons/index.html`
  (boucles et musique enchaînées 3 fois comme en jeu).

## 3. Boucle de gameplay
- Survie : la combinaison brûle des ergols (pas de sprint sous 20 %). Le vaisseau produit 2 kg/sol ; une nuit de
  sommeil rend au moins 1 kg (moitié de la première combinaison). Nuit 2,5x plus rapide (~30 % du sol).
- Ressources : glace → cuve de minage (jauge sous le viseur, chaîne GLACE › CUVE › TRÉMIE › ERGOLS) → trémie →
  bouton ERGOLS de la station. Machines de glace (pergélisol, électrolyseur) x5 dans le cratère de glace (secret).
- Réseau d'ergols : câbles depuis la prise du vaisseau / relais / réservoirs, 4 câbles max par point, E branche,
  R débranche / lâche (touches affichées en touches de clavier). Toutes les machines sauf l'éolienne consomment des
  ergols (affiché en kg/sol). Améliorations de rendement par type de machine (+25 % par cran, ONU).
- Machines posables partout (vue de livraison), destructibles à la pioche (~10 coups) ou au laser (~3 s).
- Découvertes (`Gameplay/Discoveries.cs`) : seule la pioche au départ ; outils dans des caisses (bulles 45 m,
  scanner 82 m, aspirateur 150 m dans le mur, laser au bord du cratère, graines au glacier) ; plans de machines
  dans les épaves (rover écrasé → rover, Mole-3 → foreuse…) et les signaux anciens ; machines de départ sans plan.
- PIP : menu de dialogue (la suite, commander, reste ici / suis-moi, dépannage d'ergols, blague), réserve de 5 kg,
  rentre seul au vaisseau après un sol s'il attend loin ; plein initial en lui branchant un câble.
- Évènements : tempêtes rares (une tous les 3-4 sols, 35-55 s), pluies de météorites rares ; mur de poussière net
  avec rafales. Mort : -20 % crédits et subventions, outils laissés sur le corps (boussole), coup de pied au corps.
- Cartes d'évènement sur la visière (`UI/HudCard.cs`) : succès, outils, plans, trouvailles, nuit dormie.
  Illustrations de mascotte en cours (astronaute au casque-bulle, style autocollant rétro, générées avec SDXL guidé
  par une esquisse : `C:\Users\guill\AI3D\mascot_img2img.py`, sorties dans `ComfyUI/output/marsbloom/mascot/`).
