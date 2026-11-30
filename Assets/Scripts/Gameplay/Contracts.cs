using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Rotating short-term objectives from the Museum (credits) and the UN (subsidies).
    /// Generated from what the player can currently do, scaled with progression.
    public static class Contracts
    {
        public static Contract Generate(Game g)
        {
            var d = g.Data;
            // the contracts done add at most +100 % (it used to grow without limit: x4 after 25 contracts)
            float scale = 1f + g.TerraformIndex * 5f + Mathf.Min(1f, d.contractsDone * 0.05f);
            var options = new List<Func<Contract>>();
            bool Has(ContractType t) => d.contracts.Exists(c => c.type == t);
            int R(int a, int b) => UnityEngine.Random.Range(a, b + 1);

            float o2Rate = 0.05f + g.Rate(MachineEffect.AddO2) + g.Rate(MachineEffect.ConvertCO2toO2);
            float n2Rate = g.Rate(MachineEffect.AddN2);
            float heatRate = g.Rate(MachineEffect.AddHeat);
            int machines = d.machines.FindAll(m => m.id != "sprout").Count;

            if (!Has(ContractType.ProduceO2))
                options.Add(() =>
                {
                    float goal = Mathf.Max(2f, Mathf.Round(o2Rate * 150f));
                    return Make(ContractType.ProduceO2, null, goal, $"Produire {goal:0.#} Pa d'O₂", Currency.Subsidies, 20f * scale);
                });
            if (!Has(ContractType.ProduceN2) && n2Rate > 0f)
                options.Add(() =>
                {
                    float goal = Mathf.Max(2f, Mathf.Round(n2Rate * 150f));
                    return Make(ContractType.ProduceN2, null, goal, $"Libérer {goal:0.#} Pa de N₂", Currency.Subsidies, 20f * scale);
                });
            // (no museum contracts: only the UN gives orders)
            if (false) options.Add(() =>
            {
                int cat = UnityEngine.Random.Range(0, 3);
                if (d.contracts.Exists(c => c.type == ContractType.FindCategory && c.target == cat.ToString())) return null;
                int n = R(1, 3);
                return Make(ContractType.FindCategory, cat.ToString(), n, $"Trouver {n} trésor{(n > 1 ? "s" : "")} : {GameDB.CategoryName[cat]}",
                    Currency.Credits, 45f * n * Mathf.Sqrt(scale));
            });
            if (!Has(ContractType.InstallMachines) && (d.credits >= 50 || d.subsidies >= 150 || d.stock.Exists(s => s.n > 0)))
                options.Add(() =>
                {
                    int n = R(1, 2);
                    return Make(ContractType.InstallMachines, null, n, $"Installer {n} machine{(n > 1 ? "s" : "")}", Currency.Subsidies, 15f * n * scale);
                });
            if (!Has(ContractType.CleanMachines) && machines >= 2)
                options.Add(() =>
                {
                    int n = Mathf.Min(machines, R(2, 4));
                    return Make(ContractType.CleanMachines, null, n, $"Dépoussiérer {n} machines", Currency.Subsidies, 12f * n * scale);
                });
            if (!Has(ContractType.PlantSeeds) && g.Level("seedgun") > 0)
                options.Add(() =>
                {
                    int n = R(8, 20);
                    return Make(ContractType.PlantSeeds, null, n, $"Planter {n} pousses au canon à graines", Currency.Subsidies, 4f * n * scale);
                });
            // (no "search the wreck X" contract: naming the wrecks and pinning them on the map spoiled the exploration)
            if (false)
                options.Add(() =>
                {
                    var free = Wreck.Defs.FindAll(w => !d.searchedWrecks.Contains(w.id));
                    if (free.Count == 0) return null;
                    var w = free[UnityEngine.Random.Range(0, free.Count)];
                    return Make(ContractType.SearchWreck, w.id, 1, $"Fouiller l'épave : {w.name}", Currency.Credits, 120f * Mathf.Sqrt(scale));
                });
            if (false)
                options.Add(() =>
                {
                    int n = R(2, 5);
                    return Make(ContractType.SellTreasures, null, n, $"Confier {n} trésors au musée", Currency.Credits, 20f * n * Mathf.Sqrt(scale));
                });
            if (!Has(ContractType.ClearCloud) && GasCloud.All.Count > 0)
                options.Add(() => Make(ContractType.ClearCloud, null, 1, "Aspirer le nuage de gaz toxique", Currency.Subsidies, 50f * scale));
            if (!Has(ContractType.MineIce))
                options.Add(() =>
                {
                    int n = R(4, 12) * 10;
                    return Make(ContractType.MineIce, null, n, $"Extraire {n} L d'eau de la glace", Currency.Subsidies, 0.6f * n * Mathf.Sqrt(scale));
                });
            if (!Has(ContractType.RaiseTemp) && heatRate > 0f)
                options.Add(() =>
                {
                    float goal = Mathf.Max(0.5f, Mathf.Round(heatRate * 200f * 10f) / 10f);
                    return Make(ContractType.RaiseTemp, null, goal, $"Réchauffer Mars de {goal:0.0} °C", Currency.Subsidies, 60f * scale);
                });

            for (int tries = 0; tries < 10 && options.Count > 0; tries++)
            {
                var c = options[UnityEngine.Random.Range(0, options.Count)]();
                if (c != null) return c;
            }
            return null;
        }

        static Contract Make(ContractType t, string target, float goal, string title, Currency cur, float reward) =>
            new Contract { type = t, target = target ?? "", goal = goal, title = title, currency = cur, reward = Mathf.Max(10, Mathf.RoundToInt(reward / 5f) * 5) };

        public static string Describe(Contract c)
        {
            string prog = c.type == ContractType.ProduceO2 || c.type == ContractType.ProduceN2 || c.type == ContractType.RaiseTemp || c.type == ContractType.MineIce
                ? $"{c.progress:0.0}/{c.goal:0.#}"
                : $"{(int)c.progress}/{(int)c.goal}";
            string reward = UI.Col($"+{c.reward} {(c.currency == Currency.Credits ? "CR" : "SUB")}", c.currency == Currency.Credits ? UI.Orange : UI.Blue);
            return $"{c.title}  <color=#ffffffaa>{prog}</color>  {reward}";
        }
    }
}
