using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Retângulo no chão, em metros; Y é a altura do piso.</summary>
    public readonly struct Area
    {
        public readonly float X0, Z0, X1, Z1, Y;
        public Area(float x0, float z0, float x1, float z1, float y = 0) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Y = y; }
        public Vec3 Center => new Vec3((X0 + X1) / 2, Y, (Z0 + Z1) / 2);
    }

    /// <summary>Um valor para cada ponto.</summary>
    public readonly struct BySite<T>
    {
        public readonly T A, B;
        public BySite(T a, T b) { A = a; B = b; }
        public T this[Site s] => s == Site.B ? B : A;
    }
    /// <summary>Um valor para cada lado.</summary>
    public readonly struct BySide<T>
    {
        public readonly T Attack, Defense;
        public BySide(T attack, T defense) { Attack = attack; Defense = defense; }
        public T this[Side s] => s == Side.Defense ? Defense : Attack;
    }

    /// <summary>Onde o modo com bomba acontece em um cenário.</summary>
    public sealed class Arena
    {
        public readonly BySite<Area> Sites; public readonly BySide<Area> Bases;
        public Arena(BySite<Area> sites, BySide<Area> bases) { Sites = sites; Bases = bases; }
    }

    public static class ArenaRules
    {
        /// <summary>Por id do cenário. Quem não está aqui ainda não serve para o modo.</summary>
        public static readonly IReadOnlyDictionary<string, Arena> Arenas = new Dictionary<string, Arena>
        {
            ["warehouse"] = ArenaWarehouse.Plan.Arena,
            ["market"] = ArenaMarket.Plan.Arena,
            ["snowbase"] = ArenaSnowBase.Plan.Arena,
            ["ruins"] = ArenaRuins.Bomb,
            ["city"] = new Arena(
                // A: beco oeste, na boca da viela que vem da avenida. B: canteiro de obra a leste do cruzamento, atrás do tapume.
                new BySite<Area>(new Area(-27.5f, 12, -21.5f, 19), new Area(12.5f, 8, 19.5f, 15)),
                // Recuo da praça, atrás do quarteirão, e vão entre dois prédios ao norte: nenhum dos dois é visto da avenida.
                new BySide<Area>(new Area(-22, 50.4f, -13, 54.4f), new Area(-19, -28, -10, -24))),
        };
        /// <summary>Nulo se o cenário não serve para o modo.</summary>
        public static Arena Get(string levelId) => Arenas.TryGetValue(levelId, out Arena a) ? a : null;

        /// <summary>Meio andar de folga: quem está na passarela por cima não conta.</summary>
        private const float Level = 1.2f;
        /// <summary>Distância entre companheiros ao nascer.</summary>
        private const float Apart = 1.4f;

        public static bool Inside(Area a, Vec3 p) => p.X >= a.X0 && p.X <= a.X1 && p.Z >= a.Z0 && p.Z <= a.Z1 && MathF.Abs(p.Y - a.Y) < Level;
        public static Site SiteAt(Arena arena, Vec3 p) => Inside(arena.Sites.A, p) ? Site.A : Inside(arena.Sites.B, p) ? Site.B : Site.None;

        /// <summary>Todo o chão livre da área.</summary>
        public static List<Vec3> FloorOf(NavGrid nav, Area a)
        {
            var list = new List<Vec3>();
            foreach (int n in nav.Open) { Vec3 p = nav.Point(n); if (Inside(a, p)) list.Add(p); }
            return list;
        }
        /// <summary>Ponto livre mais perto do meio da área.</summary>
        public static Vec3 Middle(NavGrid nav, Area a)
        {
            Vec3 c = a.Center;
            List<Vec3> floor = FloorOf(nav, a);
            if (floor.Count == 0) throw new InvalidOperationException($"Área sem chão livre perto de {c}");
            Vec3 best = floor[0];
            foreach (Vec3 q in floor) if (Vec3.Flat(q, c) < Vec3.Flat(best, c)) best = q;
            return best;
        }

        /// <summary>A mesma área com m metros a mais, ou a menos, de cada lado.</summary>
        public static Area Grow(Area a, float m) => new Area(a.X0 - m, a.Z0 - m, a.X1 + m, a.Z1 + m, a.Y);

        /// <summary>Dois caminhos da base ao ponto: o mais curto e outro que não passa por ele, fora das duas pontas.</summary>
        public static (List<Vec3> First, List<Vec3> Second) Routes(NavGrid nav, Area from, Area site)
        {
            int a = nav.Nearest(Middle(nav, from)), b = nav.Nearest(Middle(nav, site));
            Area near = Grow(from, 5), far = Grow(site, 5);
            bool End(Vec3 p) => Inside(near, p) || Inside(far, p);
            List<int> first = nav.Search(a, b);
            var used = new bool[nav.Size];
            foreach (int n in first) { Vec3 p = nav.Point(n); if (!End(p)) nav.Mark(p, 1.5f, 1, used); }
            List<int> second = nav.Search(a, b, n => used[n] && !End(nav.Point(n)));
            return (first.ConvertAll(nav.Point), second.ConvertAll(nav.Point));
        }

        /// <summary>Lugares para nascer dentro da base, sorteados e afastados entre si.</summary>
        public static List<Vec3> BaseSpots(NavGrid nav, Rng rng, Area at, int count)
        {
            List<Vec3> floor = FloorOf(nav, at), spots = new List<Vec3>(count);
            // Um sorteio infeliz deixa vãos grandes e não cabe todo mundo: sorteia de novo. Só a base pequena de verdade esgota as tentativas.
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var free = new List<Vec3>(floor); spots.Clear();
                while (spots.Count < count && free.Count > 0)
                {
                    int i = rng.Int(0, free.Count - 1);
                    Vec3 p = free[i];
                    free.RemoveAt(i);
                    bool ok = true;
                    foreach (Vec3 q in spots) if (Vec3.Flat(p, q) < Apart) { ok = false; break; }
                    if (ok) spots.Add(p);
                }
                if (spots.Count == count) return spots;
            }
            throw new InvalidOperationException($"Base pequena demais: {spots.Count} de {count} lugares");
        }
    }
}
