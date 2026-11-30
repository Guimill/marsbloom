using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// "Anomalies": fragments that foreshadow the ending. Mars is not empty, its people sleep under the ice,
    /// they love the cold red CO2 sky - and terraforming is waking them up.
    public static class Clues
    {
        public class Def { public string id, title, text, source; }

        public static readonly List<Def> All = new List<Def>
        {
            // things seen in the field
            new Def { id = "footprints", source = "Observation", title = "Empreintes à trois doigts",
                text = "Une piste de petites empreintes, trop légères pour un humain. Elles mènent vers le nord… puis s'arrêtent net, comme si leur propriétaire s'était enfoncé dans le sol." },
            new Def { id = "silhouette", source = "Observation", title = "Une silhouette sur la crête",
                text = "Quelque chose m'observait cette nuit, immobile sur une crête. Deux yeux brillants. Quand j'ai cligné des yeux, il n'y avait plus rien." },
            new Def { id = "sabotage", source = "Observation", title = "Machine sabotée",
                text = "Après la tempête, une de mes machines était couverte de griffures et ses filtres arrachés. Le vent ne fait pas ça." },
            new Def { id = "tremor", source = "Observation", title = "Le sol gronde",
                text = "Des secousses régulières, comme des pas lourds ou des machines, très loin sous la glace. Mars est censée être géologiquement morte." },
            new Def { id = "watchers", source = "Observation", title = "Ils sont plusieurs",
                text = "Cette nuit, trois silhouettes. Elles portaient quelque chose sur la tête… des casques ?" },

            // obelisk glyphs, decoded in order
            new Def { id = "glyph1", source = "Glyphes d'obélisque", title = "Glyphes, fragment I",
                text = "« …des êtres bruyants arrivent de l'étoile bleue… »  (Vue de Mars, la Terre est une étoile bleue.)" },
            new Def { id = "glyph2", source = "Glyphes d'obélisque", title = "Glyphes, fragment II",
                text = "« …cachons-nous sous la glace jusqu'à ce qu'ils repartent… »" },
            new Def { id = "glyph3", source = "Glyphes d'obélisque", title = "Glyphes, fragment III",
                text = "« …ne les approchez pas. Ne touchez pas à leurs machines. Attendez… »" },
            new Def { id = "glyph4", source = "Glyphes d'obélisque", title = "Glyphes, fragment IV",
                text = "« …ils finiront bien par repartir. »" },

            // the sanctuary gate
            new Def { id = "gate0", source = "Sanctuaire", title = "Une porte scellée",
                text = "Huit glyphes entourent un sceau. Certains brillent. Le scanner indique qu'ils réagissent… à la composition de l'atmosphère." },
            new Def { id = "gate3", source = "Sanctuaire", title = "La porte s'éveille",
                text = "D'autres glyphes se sont allumés. Derrière la porte, le scanner capte une chaleur. Et des voix, agitées, qui se disputent." },
            new Def { id = "gate6", source = "Sanctuaire", title = "Presque ouverte",
                text = "Six glyphes sur huit. La porte vibre. Derrière, des centaines de pas… et un bruit de fermetures éclair." },

            // museum analyses of civilisation artefacts (first donation)
            new Def { id = "don_pottery", source = "Analyse du musée", title = "Poterie : la fuite",
                text = "Les dessins représentent de petits êtres qui se cachent sous terre pendant qu'une étoile bleue brille dans le ciel." },
            new Def { id = "don_coin", source = "Analyse du musée", title = "Pièce : la datation",
                text = "La pièce n'a que quelques siècles. Pas quelques millions d'années. Le musée a refait la mesure trois fois." },
            new Def { id = "don_tablet", source = "Analyse du musée", title = "Tablette : la Terre entourée",
                text = "La Terre y est entourée d'un cercle barré. Le musée pense à un avertissement. Ou à une menace." },
            new Def { id = "don_mask", source = "Analyse du musée", title = "Masque : le filtre",
                text = "Ce n'est pas un masque cérémoniel : c'est un appareil respiratoire. Mais il filtre l'oxygène au lieu d'en fournir." },
            new Def { id = "don_memory", source = "Analyse du musée", title = "Cristal-mémoire : la berceuse",
                text = "Le musée a traduit la mélodie. C'est une berceuse : « Dors sous la glace, petit, tant que l'étoile bleue nous cherche. »" },
            new Def { id = "don_key", source = "Analyse du musée", title = "Casque : prêt à sortir",
                text = "Il est neuf : fabriqué il y a moins de dix ans, à la taille d'un enfant de six ans. Le conservateur a demandé qu'on vérifie les serrures du musée." },
        };

        public static Def Get(string id) => All.Find(c => c.id == id);
        public static bool Has(string id) => Game.I.Data.clues.Contains(id);
        public static int Count => Game.I.Data.clues.Count;

        /// Records the clue (once) and tells the player. Returns true if it was new.
        public static bool Unlock(string id)
        {
            var def = Get(id);
            if (def == null || Has(id)) return false;
            Game.I.Data.clues.Add(id);
            Game.I.ShowBanner("ANOMALIE : " + def.title.ToUpperInvariant(), Short(def.text) + "  ·  carnet [J]", new Color(0.45f, 1f, 0.75f));
            Sfx.Play(Sfx.Sonar, 0.45f, 0.1f);
            Game.I.RaiseChanged();
            return true;
        }

        static string Short(string s) => s.Length <= 110 ? s : s.Substring(0, 107).TrimEnd() + "…";
    }
}
