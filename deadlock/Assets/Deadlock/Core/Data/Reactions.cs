using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>O que um móvel fixo faz quando leva tiro, pancada ou explosão. O estado dele mora em Fixtures.Gadgets.</summary>
    public sealed class Reaction
    {
        /// <summary>Dano que aguenta; um tiro de carabina tira cerca de 30 e uma granada colada, uns 400.</summary>
        public float Health;
        public SurfaceKind Of = SurfaceKind.Metal;
        /// <summary>Modelo que entra no lugar quando quebra, do mesmo tamanho. Nulo: o desenho só perde a parte solta.</summary>
        public string Broken;
        /// <summary>Latas guardadas e quantas caem de uma vez quando quebra.</summary>
        public int Cans, Spill;
        /// <summary>De onde a lata sai, a partir do pé do modelo.</summary>
        public Vec3 Mouth;
        /// <summary>Ligado na tomada: solta faísca e apaga.</summary>
        public bool Power;
        /// <summary>Tiro só fura; quem entorta é explosão.</summary>
        public bool Bends;
        /// <summary>Galão de água, do fundo à boca. Zero nos dois: não tem.</summary>
        public float WaterLow, WaterHigh;
        /// <summary>Porta que abre: dobradiça a partir do pé do modelo, largura, altura e quanto ela fica aberta no modelo quebrado.</summary>
        public Vec3 Hinge; public float DoorW, DoorH, Ajar;
        public bool Water => WaterHigh > WaterLow;

        /// <summary>Abaixo desta fração da resistência a luz começa a falhar.</summary>
        public const float Worn = 0.5f;
        /// <summary>Um golpe de faca ou de objeto; cada um derruba uma lata.</summary>
        public const float Blow = 20;
        /// <summary>Dano de tiro que derruba uma lata.</summary>
        public const float PerCan = 45;
        /// <summary>Latas soltas na fase ao mesmo tempo: a mais antiga cede o lugar.</summary>
        public const int MaxCans = 24;
        /// <summary>Um tiro deste dano solta o trinco da porta.</summary>
        public const float Jolt = 60;
        /// <summary>Segundos para um galão cheio secar.</summary>
        public const float DrainTime = 14;

        /// <summary>O novo quebra na própria cor; "_broken" sozinho é o do usado.</summary>
        private const string New = "_clean";

        private static Reaction Vending(string look = "") => new Reaction { Health = 260, Broken = "vending" + look + "_broken", Cans = 12, Spill = 6, Mouth = new Vec3(-0.115f, 0.37f, 0.46f), Power = true };
        private static Reaction Seats(string look = "") => new Reaction { Health = 120, Broken = "waiting_seats" + look + "_broken", Bends = true };
        private static Reaction Screen(string look = "") => new Reaction { Health = 20, Of = SurfaceKind.Glass, Broken = "pc_monitor" + look + "_broken", Power = true };
        private static Reaction Tower(string look = "") => new Reaction { Health = 60, Broken = "pc_set" + look + "_broken", Power = true };
        private static Reaction Fridge() => new Reaction { Health = 220, Broken = "fridge_broken", Cans = 3, Spill = 3, Mouth = new Vec3(0, 0.72f, 0.42f), Hinge = new Vec3(-0.345f, 0.063f, 0.289f), DoorW = 0.705f, DoorH = 1.239f, Ajar = 62 * Mathx.Deg / Fixtures.Wide };

        private static readonly Dictionary<string, Reaction> All = new Dictionary<string, Reaction>
        {
            ["vending"] = Vending(New), ["vending_used"] = Vending(), ["waiting_seats"] = Seats(New), ["waiting_seats_used"] = Seats(),
            ["pc_monitor"] = Screen(New), ["pc_monitor_used"] = Screen(), ["pc_monitor_b"] = Screen(New), ["pc_monitor_b_used"] = Screen(), ["pc_set"] = Tower(New), ["pc_set_used"] = Tower(),
            ["fridge"] = Fridge(), ["fridge_used"] = Fridge(), ["fridge_steel"] = new Reaction { Health = 260, Broken = "fridge_steel_broken", Cans = 3, Spill = 3, Mouth = new Vec3(0.1f, 0.5f, 0.42f) },
            ["cooler"] = new Reaction { Health = 90, Of = SurfaceKind.Dirt, WaterLow = 1.06f, WaterHigh = 1.38f },
        };
        public static IReadOnlyDictionary<string, Reaction> Every => All;
        /// <summary>Nulo: não reage.</summary>
        public static Reaction Get(string model) => All.TryGetValue(model, out var r) ? r : null;
    }
}
