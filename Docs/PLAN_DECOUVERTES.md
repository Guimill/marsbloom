# Plan — outils dispersés et plans de machines (à coder)

Demande du 3 décembre 2026 : les outils (sauf la pioche) sont trouvés sur la carte, plus ou moins loin selon leur
utilité, avec un lore. Les machines se débloquent en découvrant épaves et grands sites de fouille, qui donnent les
plans pour les commander sur Terre. Exemples : il faut scanner le rover écrasé pour débloquer le rover, la foreuse
écrasée pour les foreuses, etc.

## 1. Données (SaveData, Core/GameData.cs)
- `List<string> blueprints` : les plans trouvés (ids de machines). Une machine sans plan reste au catalogue, verrouillée,
  avec « Plan inconnu » (sans dire où il se trouve : règle « pas de spoiler »).
- `List<string> toolsFound` : les outils récupérés. `ToolBelt.RefreshSlots` n'ajoute un outil que s'il est trouvé
  (la pioche toujours ; le drapeau au début comme maintenant).
- Migration : les sauvegardes existantes reçoivent tous les plans et outils déjà possédés (machines posées, niveaux > 0).

## 2. Les outils sur la carte (nouvelle classe `ToolCache`, Gameplay/)
- Un objet sculpté (SDF, règle de CLAUDE.md : 2 ou 3 détails de récit) : caisse ONU éventrée, outil à moitié
  enterré, balise éteinte. `IInteractable` : [E] récupère l'outil, PIP commente, une note de lore s'ajoute au journal.
- Distances depuis le vaisseau (de l'utile vers le rare) :
  - lanceur de bulles v1 : ~60 m (à vue, première mission) ;
  - aspirateur : ~150 m ;
  - scanner de zone : ~250 m ;
  - laser Mk I : ~400 m (au bord du cratère de glace) ;
  - lanceur de graines : au glacier.
- Lore : chaque cache est le reste d'une mission précédente (« les trois précédents » dont parle PIP) ; une fiche
  par cache dans `Lexicon.Lore`. Humour original (inspiration Portal / Borderlands).
- Positions : posées avec `SnapToGround` et la pente (`Machine.OnGround`), hors du mur de poussière pour les deux
  premiers, dedans pour les suivants (il faut les lampes ou l'aspirateur).

## 3. Les plans de machines
- `Wreck.Def` gagne `string[] blueprints` : fouiller l'épave (déjà E maintenu) donne ses plans.
  - rover écrasé Persévérance-B → `lunar_rover` ;
  - foreuse écrasée (nouvelle épave à sculpter) → `nitrate_drill`, `permafrost` ;
  - relais Deimos-Link → `cable_relay`, `mirror` ;
  - autres épaves → le reste (électrolyseur, humidificateur, réacteur, convertisseur…).
- Grands sites de fouille (`DigSite.special`, signaux anciens) : un plan aléatoire parmi ceux qui manquent.
- Machines de départ sans plan requis : bassin d'algues, cuves de bactéries, machine à vapeur, réservoir, borne d'ergols.
- `ItemDef.requirement` : `g => g.Data.blueprints.Contains(id)` en plus de l'existant ; `requirementText` = « Plan
  inconnu : explore les épaves et les grands sites de fouille » (sans nommer le lieu).
- À la découverte : bannière « PLAN RÉCUPÉRÉ : … », PIP le commente, la machine s'allume dans la commande Terre.

## 4. À vérifier en codant
- Les étapes de mission qui demandent une machine (« Installe une machine », « Prends le volant ») doivent rester
  faisables : leur machine fait partie des plans de départ, ou l'épave correspondante est sur le chemin.
- La démo (Demo.cs) : mêmes règles, plans des machines verrouillées jamais donnés.
- Traductions (L.T) et `Relocalize` pour les nouveaux textes.
