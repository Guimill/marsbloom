using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The suits the astronaut can wear: each has its own ergols tank and its own resistances. The life support
    /// burns more ergols when the suit is pushed past what it was made for: colder than its cold rating (the
    /// heating), hotter than its heat rating (the cooling), in dust (filters, seals) or in a gas cloud (the
    /// scrubbers). Bought at the lander's terminal (COMBINAISONS), worn one at a time.
    public class SuitSpec
    {
        public string id, name, desc;
        public float tank;          // kg of ergols
        public float cold, heat;    // comfortable down to / up to (°C)
        public float dust, gas;     // resistance, 0..1
        public Color main, accent, trim, visor;
        public int price;
        public Currency currency;
        public string requirementText = "";
        public System.Func<Game, bool> requirement = _ => true;
    }

    public static class Suits
    {
        public const string Standard = "suit_std";

        public static readonly List<SuitSpec> All = MakeAll();

        /// The language changed: the suits' words in the new one.
        public static void Relocalize()
        {
            var fresh = MakeAll();
            foreach (var s in All)
            {
                var f = fresh.Find(x => x.id == s.id);
                if (f != null) { s.name = f.name; s.desc = f.desc; s.requirementText = f.requirementText; }
            }
        }
        static List<SuitSpec> MakeAll() => new List<SuitSpec>
        {
            new SuitSpec { id = Standard, name = (L.En ? "Standard UN suit" : "Combinaison standard ONU"), tank = 2f, cold = -65f, heat = 35f, dust = 0f, gas = 0f,
                main = new Color(0.93f, 0.93f, 0.91f), accent = new Color(1f, 0.5f, 0.16f), trim = new Color(0.78f, 0.52f, 0.28f), visor = new Color(0.85f, 0.6f, 0.25f),
                desc = (L.En ? "The stock equipment: reliable, nothing more. It handles the cold of a Martian day, not of the nights, and has no protection against dust or gases." : "L'équipement de série : fiable, sans plus. Elle tient le froid d'un jour martien, pas celui des nuits, et n'a aucune protection contre la poussière ni les gaz.") },
            new SuitSpec { id = "suit_explorer", name = (L.En ? "Mk II exploration suit" : "Combinaison d'exploration Mk II"), tank = 3f, cold = -75f, heat = 40f, dust = 0.25f, gas = 0.15f,
                main = new Color(0.9f, 0.92f, 0.94f), accent = new Color(0.35f, 0.85f, 0.95f), trim = new Color(0.78f, 0.52f, 0.28f), visor = new Color(0.3f, 0.75f, 0.9f),
                price = 140, currency = Currency.Credits,
                desc = (L.En ? "Funded by the museum to go further: a bigger tank, better seals and reinforced insulation." : "Financée par le musée pour aller plus loin : un réservoir plus grand, de meilleurs joints et une isolation renforcée.") },
            new SuitSpec { id = "suit_polar", name = (L.En ? "Yeti polar suit" : "Combinaison polaire Yéti"), tank = 2.6f, cold = -115f, heat = 25f, dust = 0.2f, gas = 0.1f,
                main = new Color(0.95f, 0.97f, 1f), accent = new Color(0.4f, 0.7f, 1f), trim = new Color(0.62f, 0.63f, 0.66f), visor = new Color(0.55f, 0.85f, 1f),
                price = 200, currency = Currency.Subsidies,
                desc = (L.En ? "Quilted lining, heated gloves: Martian nights cost it almost nothing. It copes badly with heat." : "Doublure matelassée, gants chauffants : les nuits martiennes ne lui coûtent presque rien. Elle supporte mal la chaleur.") },
            new SuitSpec { id = "suit_storm", name = (L.En ? "Simoom storm suit" : "Combinaison tempête Simoun"), tank = 2.8f, cold = -75f, heat = 45f, dust = 0.75f, gas = 0.3f,
                main = new Color(0.78f, 0.62f, 0.45f), accent = new Color(0.55f, 0.32f, 0.18f), trim = new Color(0.78f, 0.52f, 0.28f), visor = new Color(0.9f, 0.55f, 0.2f),
                price = 240, currency = Currency.Credits,
                desc = (L.En ? "Sealed seams, cyclone filters, armoured visor: made for walking through dust storms." : "Coutures étanches, filtres à cyclone, visière blindée : faite pour marcher dans les tempêtes de poussière."),
                requirementText = (L.En ? "Headlamps" : "Lampes frontales"), requirement = g => g.Level("headlamp") > 0 },
            new SuitSpec { id = "suit_hazmat", name = (L.En ? "Hazmat chemical suit" : "Combinaison chimique Hazmat"), tank = 2.6f, cold = -70f, heat = 40f, dust = 0.35f, gas = 0.85f,
                main = new Color(1f, 0.82f, 0.2f), accent = new Color(0.2f, 0.2f, 0.22f), trim = new Color(1f, 0.5f, 0.16f), visor = new Color(0.4f, 0.9f, 0.5f),
                price = 220, currency = Currency.Subsidies,
                desc = (L.En ? "Gas scrubbers and a pressurised airlock: you can work inside a carbon monoxide cloud or a CO₂ pocket." : "Laveurs de gaz et sas pressurisé : on peut travailler dans un nuage de monoxyde de carbone ou une poche de CO₂."),
                requirementText = (L.En ? "Upgraded vacuum" : "Aspirateur amélioré"), requirement = g => g.Level("vacuum_up") > 0 },
            new SuitSpec { id = "suit_ares", name = (L.En ? "Ares exosuit" : "Exo-combinaison Arès"), tank = 4.5f, cold = -125f, heat = 85f, dust = 0.8f, gas = 0.8f,
                main = new Color(0.25f, 0.26f, 0.29f), accent = new Color(1f, 0.5f, 0.16f), trim = new Color(0.9f, 0.7f, 0.35f), visor = new Color(1f, 0.75f, 0.3f),
                price = 1100, currency = Currency.Subsidies,
                desc = (L.En ? "The UN's colonisation prototype: exoskeleton, double tank, protection against everything Mars can throw at you." : "Le prototype de l'ONU pour la colonisation : exosquelette, double réservoir, protection contre tout ce que Mars peut faire."),
                requirementText = "O₂ ≥ 5 %", requirement = g => g.Pct(g.Data.o2) >= 5f },
        };

        public static SuitSpec Get(string id) => All.Find(s => s.id == id) ?? All[0];
        public static SuitSpec Worn => Get(Game.I ? Game.I.Data.suitModel : Standard);
        public static bool Owned(string id) => id == Standard || (Game.I && Game.I.Data.suitsOwned.Contains(id));

        public static bool CanBuy(SuitSpec s, out string reason)
        {
            reason = null;
            var g = Game.I;
            if (Owned(s.id)) { reason = (L.En ? "Already bought" : "Déjà achetée"); return false; }
            if (!s.requirement(g)) { reason = L.T("Requis : ", "Required: ") + s.requirementText; return false; }
            if (g.Balance(s.currency) < s.price) { reason = (L.En ? "Insufficient funds" : "Fonds insuffisants"); return false; }
            return true;
        }

        public static bool Buy(SuitSpec s)
        {
            if (!CanBuy(s, out _)) return false;
            var d = Game.I.Data;
            if (s.currency == Currency.Credits) d.credits -= s.price; else d.subsidies -= s.price;
            d.suitsOwned.Add(s.id);
            Sfx.Play(Sfx.Buy);
            Game.I.Notify((L.En ? $"{s.name} bought — equip it at the lander terminal." : $"{s.name} achetée — équipe-la au terminal du vaisseau."), s.currency == Currency.Credits ? UI.Orange : UI.Blue);
            Game.I.RaiseChanged();
            return true;
        }

        public static void Wear(SuitSpec s)
        {
            if (!Owned(s.id)) return;
            Game.I.Data.suitModel = s.id;
            Sfx.Play(Sfx.Clink, 0.6f, 0.05f);
            Game.I.Notify((L.En ? $"You are now wearing: {s.name}" : $"Tu portes maintenant : {s.name}"), UI.Green);
            Game.I.RaiseChanged();
        }
    }
}
