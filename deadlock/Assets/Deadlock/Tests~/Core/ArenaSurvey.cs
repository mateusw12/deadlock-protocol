using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Deadlock.Core.Tests
{
    /// <summary>Medidas de uma fase de verdade: rotas, tempos, visão, apoio das peças e a planta em SVG.</summary>
    public sealed class ArenaSurvey
    {
        /// <summary>Ritmo de referência dos tempos de chegada, em m/s (o mesmo de ArenasTests).</summary>
        public const float Pace = 3.4f;
        public readonly LevelDef Level; public readonly IPhysicsWorld Phys; public readonly NavGrid Nav; public readonly ArenaPlan Plan; public readonly Arena Arena;

        public ArenaSurvey(LevelDef level, ArenaPlan plan, Arena arena)
        {
            Level = level; Plan = plan; Arena = arena;
            LevelDef free = MatchConfigRules.FreeLevel(level, BotSkill.Normal);
            Phys = new ManagedPhysics(free); Nav = new NavGrid(Phys, free);
        }

        public static float Length(List<Vec3> path) { float n = 0; for (int i = 1; i < path.Count; i++) n += Vec3.Flat(path[i], path[i - 1]); return n; }
        private bool Linked(int n) { for (int d = 0; d < 4; d++) if (Nav.Links[n * 8 + d] >= 0) return true; return false; }
        /// <summary>Piso que se alcança andando, em m² (cada andar conta).</summary>
        public float PlayableArea { get { int k = 0; for (int i = 0; i < Nav.Size; i++) if (Linked(i)) k++; return k * NavRules.Cell * NavRules.Cell; } }

        // ------------------------------------------------------------ rotas

        /// <summary>Caminho da rota, ponto a ponto a cada meio metro. Vazio se algum trecho não fecha.</summary>
        public List<Vec3> LanePath(Lane lane)
        {
            var stops = new List<Vec3> { ArenaRules.Middle(Nav, Arena.Bases.Attack) };
            stops.AddRange(lane.Via); stops.Add(ArenaRules.Middle(Nav, Arena.Bases.Defense));
            var path = new List<Vec3>();
            for (int i = 1; i < stops.Count; i++)
            {
                int a = Nav.Nearest(stops[i - 1], 2), b = Nav.Nearest(stops[i], 2);
                if (a < 0 || b < 0) return new List<Vec3>();
                var leg = Nav.Search(a, b);
                if (leg.Count == 0) return new List<Vec3>();
                path.AddRange(leg.ConvertAll(Nav.Point));
            }
            return path;
        }
        public float Route(Vec3 a, Vec3 b) { var p = Nav.FindPath(a, b); return p.Count > 1 ? Length(p) : float.PositiveInfinity; }
        /// <summary>Segundos da base ao ponto, na média do time.</summary>
        public float Arrival(Side side, Site site)
        {
            Vec3 to = ArenaRules.Middle(Nav, Arena.Sites[site]);
            return ArenaRules.BaseSpots(Nav, new Rng(7), Arena.Bases[side], BombRules.PerTeam).Sum(p => Route(p, to)) / BombRules.PerTeam / Pace;
        }
        private bool NearBase(Vec3 p, float m) => Flat(Arena.Bases.Attack, p, m) || Flat(Arena.Bases.Defense, p, m);
        private static bool Flat(Area a, Vec3 p, float m) => p.X > a.X0 - m && p.X < a.X1 + m && p.Z > a.Z0 - m && p.Z < a.Z1 + m;

        /// <summary>Parte da rota, longe das bases, que corre a menos de 3 m da outra.</summary>
        public float Shared(List<Vec3> a, List<Vec3> b)
        {
            var mine = a.Where(p => !NearBase(p, 10)).ToList();
            return mine.Count == 0 ? 1 : mine.Count(p => b.Any(q => Vec3.Flat(p, q) < 3 && MathF.Abs(p.Y - q.Y) < 1.5f)) / (float)mine.Count;
        }
        /// <summary>Metros para passar de uma rota à outra a partir de um quarto, metade e três quartos do caminho, sem pisar nas bases.</summary>
        public float[] Crossings(List<Vec3> a, List<Vec3> b)
        {
            bool Home(int n) => NearBase(Nav.Point(n), 4);
            Vec3 On(List<Vec3> p, double t) => p[(int)(t * (p.Count - 1))];
            return new[] { 0.3, 0.5, 0.7 }.Select(t =>
            {
                float best = float.PositiveInfinity; int from = Nav.Nearest(On(a, t));
                foreach (double u in new[] { 0.25, 0.4, 0.5, 0.6, 0.75 })
                {
                    var path = Nav.Search(from, Nav.Nearest(On(b, u)), Home).ConvertAll(Nav.Point);
                    if (path.Count > 1 && !path.Any(p => NearBase(p, 3))) best = MathF.Min(best, Length(path));
                }
                return best;
            }).ToArray();
        }

        /// <summary>Quantos caminhos separados chegam ao ponto, contados nos 12 m em volta dele.</summary>
        public int Entrances(Site site, List<Vec3> marks = null)
        {
            Area s = Arena.Sites[site]; int to = Nav.Nearest(ArenaRules.Middle(Nav, s)), found = 0;
            var used = new bool[Nav.Size];
            for (int round = 0; round < 8; round++)
            {
                bool any = false;
                foreach (Side side in new[] { Side.Attack, Side.Defense })
                {
                    var path = Nav.Search(Nav.Nearest(ArenaRules.Middle(Nav, Arena.Bases[side])), to, n => used[n]);
                    int free = path.Count(n => used[n]);
                    if (path.Count == 0 || free > 0) continue;
                    foreach (int n in path) { Vec3 p = Nav.Point(n); if (!Flat(s, p, 1.5f) && Flat(s, p, 12)) Nav.Mark(p, 1.8f, 1, used); }
                    marks?.Add(path.Select(Nav.Point).First(p => Flat(s, p, 6)));
                    found++; any = true;
                }
                if (!any) break;
            }
            return found;
        }

        // ------------------------------------------------------------ visão

        public bool Sees(Vec3 a, Vec3 b, float eye = 1.6f) => Phys.Clear(new Vec3(a.X, a.Y + eye, a.Z), new Vec3(b.X, b.Y + eye, b.Z), G.Sight);
        private List<Vec3> Floor(Area a, int every) => ArenaRules.FloorOf(Nav, a).Where((_, i) => i % every == 0).ToList();
        /// <summary>Um par de pontos que se enxergam entre duas áreas, ou nulo.</summary>
        public (Vec3, Vec3)? Peek(Area a, Area b)
        {
            var to = Floor(b, 3);
            foreach (Vec3 p in Floor(a, 3)) foreach (Vec3 q in to) if (Sees(p, q)) return (p, q);
            return null;
        }
        /// <summary>Até onde se enxerga a própria rota à frente, nos dois sentidos, a cada 2 m: é a distância dos encontros.</summary>
        public List<(Vec3 P, float D)> Views()
        {
            var list = new List<(Vec3, float)>();
            foreach (var lane in Plan.Lanes)
            {
                var path = LanePath(lane);
                for (int i = 0; i < path.Count; i += 4) foreach (int way in new[] { 1, -1 })
                {
                    float far = 0;
                    for (int k = i + way * 4; k >= 0 && k < path.Count; k += way * 2) { float d = Vec3.Flat(path[i], path[k]); if (d > far && Sees(path[i], path[k])) far = d; }
                    if (far > 0) list.Add((path[i], far));
                }
            }
            return list;
        }
        /// <summary>A maior linha entre dois pontos caminháveis, numa amostra do mapa.</summary>
        public (Vec3 A, Vec3 B, float D) LongestSight(int samples = 500)
        {
            var pts = new List<Vec3>(); int every = Math.Max(1, Nav.Open.Length / samples);
            for (int i = 0; i < Nav.Open.Length; i += every) pts.Add(Nav.Point(Nav.Open[i]));
            (Vec3, Vec3, float) best = (Vec3.Zero, Vec3.Zero, 0);
            for (int i = 0; i < pts.Count; i++) for (int k = i + 1; k < pts.Count; k++) { float d = Vec3.Flat(pts[i], pts[k]); if (d > best.Item3 && Sees(pts[i], pts[k])) best = (pts[i], pts[k], d); }
            return best;
        }
        /// <summary>Parte do ponto com abrigo de agachado a menos de 3 m.</summary>
        public float Cover(Site site)
        {
            var floor = Floor(Arena.Sites[site], 2); int ok = 0;
            foreach (Vec3 p in floor)
                for (int k = 0; k < 16; k++) { float a = k * MathF.PI / 8; if (Phys.Raycast(new Vec3(p.X, p.Y + 0.7f, p.Z), new Vec3(MathF.Sin(a), 0, MathF.Cos(a)), 3, G.Sight, out _)) { ok++; break; } }
            return floor.Count == 0 ? 0 : ok / (float)floor.Count;
        }

        /// <summary>Espalha nascimentos: longe uns dos outros, encostados em abrigo e sem visão direta até `far` metros.</summary>
        public List<Vec3> Scatter(int count, float far = 32)
        {
            var spots = new List<Vec3>(); var pool = new List<(Vec3 P, float Open)>();
            for (int i = 0; i < Nav.Open.Length; i += 7)
            {
                Vec3 p = Nav.Point(Nav.Open[i]); int seen = 0;
                for (int k = 0; k < 16; k++) { float a = k * MathF.PI / 8; if (!Phys.Raycast(new Vec3(p.X, p.Y + 1.2f, p.Z), new Vec3(MathF.Sin(a), 0, MathF.Cos(a)), 9, G.Sight, out _)) seen++; }
                pool.Add((p, seen));
            }
            while (spots.Count < count)
            {
                Vec3 best = default; float top = float.NegativeInfinity;
                foreach (var (p, open) in pool)
                {
                    float d = 40; foreach (Vec3 q in spots) d = MathF.Min(d, Vec3.Flat(p, q) + MathF.Abs(p.Y - q.Y) * 2);
                    float s = d - open * 1.2f;
                    if (s > top && d > 9 && !spots.Any(q => Vec3.Flat(p, q) < far && Sees(p, q))) { top = s; best = p; }
                }
                if (float.IsNegativeInfinity(top)) break;
                spots.Add(best);
            }
            return spots;
        }

        // ------------------------------------------------------------ peças

        private sealed class Piece
        {
            public string Name; public bool Prop, Plain; public Vec3 C, H; public float Ry, Rx, Rz; public string Mat; public SolidCollider Collider; public bool Visible;
            public float Bottom => C.Y - H.Y; public float Top => C.Y + H.Y;
            public float Ex => MathF.Abs(MathF.Cos(Ry)) * H.X + MathF.Abs(MathF.Sin(Ry)) * H.Z; public float Ez => MathF.Abs(MathF.Sin(Ry)) * H.X + MathF.Abs(MathF.Cos(Ry)) * H.Z;
            public override string ToString() => FormattableString.Invariant($"{Name} em ({C.X:0.00}, {Bottom:0.00}, {C.Z:0.00}) tam {H.X * 2:0.0}x{H.Y * 2:0.0}x{H.Z * 2:0.0}");
        }
        /// <summary>Folga aceita sob uma peça: roda de empilhadeira, estrado e pé de contêiner são só desenho.</summary>
        private const float Wheel = 0.26f;
        private List<Piece> _pieces;
        private List<Piece> Pieces()
        {
            if (_pieces != null) return _pieces;
            _pieces = new List<Piece>();
            foreach (var s in Level.Solids)
            {
                if (s.Collider == SolidCollider.None) continue;
                Vec3 h = s.S * 0.5f; float ry = s.Ry;
                if (s.Rx != 0 || s.Rz != 0)
                {
                    // Inclinado: a caixa que o contém, na altura, basta para as contas de apoio.
                    float c = MathF.Abs(MathF.Cos(s.Rx + s.Rz)), n = MathF.Abs(MathF.Sin(s.Rx + s.Rz));
                    h = s.Rx != 0 ? new Vec3(h.X, h.Y * c + h.Z * n, h.Z * c + h.Y * n) : new Vec3(h.X * c + h.Y * n, h.Y * c + h.X * n, h.Z);
                }
                _pieces.Add(new Piece { Name = s.Mat, Mat = s.Mat, C = s.P, H = h, Ry = ry, Rx = s.Rx, Rz = s.Rz, Collider = s.Collider, Visible = s.Visible, Plain = s.Rx == 0 && s.Rz == 0 });
            }
            foreach (var p in Level.Props)
            {
                var i = Props.Get(p.Id);
                if (i.Collider == SolidCollider.None && i.Mass <= 0) continue;
                float k = i.Shrink * p.Scale; var h = new Vec3(i.Size.X * k / 2, i.Size.Y * p.Scale / 2, i.Size.Z * k / 2);
                _pieces.Add(new Piece { Name = p.Id, Prop = true, Plain = true, C = new Vec3(p.P.X, p.P.Y + h.Y, p.P.Z), H = h, Ry = p.Ry, Collider = i.Collider, Visible = true });
            }
            return _pieces;
        }
        /// <summary>Quanto duas caixas se cruzam no plano, pelo eixo de menor invasão; negativo é folga.</summary>
        private static float Bite(Piece a, Piece b)
        {
            float least = float.PositiveInfinity;
            for (int k = 0; k < 4; k++)
            {
                float r = (k < 2 ? a.Ry : b.Ry) + (k % 2) * MathF.PI / 2, ax = MathF.Cos(r), az = -MathF.Sin(r);
                float Half(Piece p) => p.H.X * MathF.Abs(MathF.Cos(p.Ry) * ax - MathF.Sin(p.Ry) * az) + p.H.Z * MathF.Abs(MathF.Sin(p.Ry) * ax + MathF.Cos(p.Ry) * az);
                least = MathF.Min(least, Half(a) + Half(b) - MathF.Abs((b.C.X - a.C.X) * ax + (b.C.Z - a.C.Z) * az));
            }
            return least;
        }
        private static bool Close(Piece a, Piece b, float m) => MathF.Abs(a.C.X - b.C.X) < a.Ex + b.Ex + m && MathF.Abs(a.C.Z - b.C.Z) < a.Ez + b.Ez + m && MathF.Abs(a.C.Y - b.C.Y) < a.H.Y + b.H.Y + m;

        /// <summary>Pedra encosta em pedra nos canteiros, e papelão em papelão nas estantes.</summary>
        private static bool Rock(Piece p) => p.Name.StartsWith("rock") || p.Name.StartsWith("boulder");
        /// <summary>Objetos enfiados em outros objetos, em paredes ou em piso.</summary>
        public List<string> Overlaps()
        {
            var all = Pieces(); var bad = new List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                if (!all[i].Prop) continue;
                for (int k = 0; k < all.Count; k++)
                {
                    Piece a = all[i], b = all[k];
                    if (k == i || (b.Prop && k < i) || !b.Plain || !b.Visible || !Close(a, b, 0) || Rock(a) && Rock(b) || a.Name == b.Name && a.Name == "cardboard_box_01") continue;
                    float tall = MathF.Min(a.Top, b.Top) - MathF.Max(a.Bottom, b.Bottom);
                    if (tall > 0.08f && Bite(a, b) > 0.07f) bad.Add($"{a} dentro de {b}");
                }
            }
            return bad;
        }
        /// <summary>Objetos sem apoio embaixo e peças sólidas que não se ligam ao chão por nada.</summary>
        public List<string> Floating()
        {
            var all = Pieces(); var bad = new List<string>();
            foreach (var a in all)
            {
                if (!a.Prop) continue;
                bool held = false;
                foreach (var b in all)
                {
                    if (b == a || b.Collider == SolidCollider.Clip && !b.Prop && (b.Visible || MathF.Min(b.H.X, b.H.Z) < 0.15f) || !Close(a, b, b.Visible ? 0.2f : 1.7f)) continue;
                    // Extintor: pendurado no gancho, com a parede logo atrás.
                    if (CanisterDef.Get(a.Name) != null && !b.Prop && b.Visible && b.Plain && b.Bottom < a.C.Y && b.Top > a.C.Y && Bite(a, b) > -0.12f) { held = true; break; }
                    // Prateleira de móvel: a colisão é uma caixa invisível só, com o objeto dentro.
                    if (!b.Visible && b.Plain && a.Bottom >= b.Bottom && a.Bottom <= b.Top + 1.6f && Bite(a, b) > 0.02f) { held = true; break; }
                    if (b.Plain ? MathF.Abs(a.Bottom - b.Top) < 0.16f && Bite(a, b) > 0.02f : Bite(a, b) > 0.02f) { held = true; break; }
                }
                if (!held) bad.Add($"{a} sem apoio");
            }
            float ground = all.Where(p => !p.Prop).Min(p => p.Bottom);
            var seen = new bool[all.Count]; var queue = new Queue<int>();
            for (int i = 0; i < all.Count; i++) if (!all[i].Prop && all[i].Bottom < 0.02f && all[i].H.X * all[i].H.Z > 1) { seen[i] = true; queue.Enqueue(i); }
            while (queue.Count > 0)
            {
                var a = all[queue.Dequeue()];
                for (int k = 0; k < all.Count; k++) if (!seen[k] && Close(a, all[k], Wheel) && Bite(a, all[k]) > -0.13f) { seen[k] = true; queue.Enqueue(k); }
            }
            for (int i = 0; i < all.Count; i++) if (!seen[i] && !all[i].Prop && all[i].Visible) bad.Add($"{all[i]} solto no ar");
            return bad;
        }
        /// <summary>Faces de cima visíveis na mesma altura e no mesmo lugar, com materiais diferentes: a imagem pisca.</summary>
        public List<string> Flicker()
        {
            var tops = Level.Solids.Where(s => s.Visible && s.Rx == 0 && s.Rz == 0 && s.Shape == SolidShape.Box && s.S.X * s.S.Z > 0.5f && MathF.Abs(MathF.Sin(s.Ry * 2)) < 0.01f).ToList();
            var bad = new List<string>();
            (float X, float Z) Half(Solid s) => MathF.Abs(MathF.Sin(s.Ry)) > 0.5f ? (s.S.Z / 2, s.S.X / 2) : (s.S.X / 2, s.S.Z / 2);
            for (int i = 0; i < tops.Count; i++) for (int k = i + 1; k < tops.Count; k++)
            {
                Solid a = tops[i], b = tops[k];
                if (MathF.Abs(a.P.Y + a.S.Y / 2 - b.P.Y - b.S.Y / 2) > 0.002f || (a.Mat == b.Mat && a.Tint == b.Tint)) continue;
                var (ax, az) = Half(a); var (bx, bz) = Half(b);
                float w = ax + bx - MathF.Abs(a.P.X - b.P.X), d = az + bz - MathF.Abs(a.P.Z - b.P.Z);
                w = MathF.Min(w, 2 * MathF.Min(ax, bx)); d = MathF.Min(d, 2 * MathF.Min(az, bz));
                if (w > 0.4f && d > 0.4f) bad.Add(FormattableString.Invariant($"{a.Mat} e {b.Mat} em ({(a.P.X + b.P.X) / 2:0.0}, {a.P.Y + a.S.Y / 2:0.00}, {(a.P.Z + b.P.Z) / 2:0.0}) {w:0.0}x{d:0.0}"));
            }
            return bad;
        }

        // ------------------------------------------------------------ planta

        private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        private static readonly string[] LaneInk = { "#1f6fd0", "#d07a1f", "#7a35b8" };
        /// <summary>Planta de cima: pisos por altura, paredes, coberturas, rotas, pontos e bases. Os andares altos saem num quadro ao lado.</summary>
        public string Svg()
        {
            const double k = 9; Vec3 lo = Level.BoundsMin, hi = Level.BoundsMax; double w = (hi.X - lo.X) * k, h = (hi.Z - lo.Z) * k;
            bool upper = Enumerable.Range(0, Nav.Size).Any(i => Linked(i) && Nav.Py[i] > 2.4f);
            var o = new StringBuilder();
            o.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {F(upper ? w * 2 + 40 : w)} {F(h + 60)}\" font-family=\"Segoe UI,Arial,sans-serif\"><rect width=\"100%\" height=\"100%\" fill=\"#20242a\"/>");
            o.Append($"<text x=\"14\" y=\"26\" font-size=\"20\" fill=\"#fff\" font-weight=\"600\">{Level.Name}</text><text x=\"14\" y=\"46\" font-size=\"13\" fill=\"#b9c0c8\">{F(PlayableArea)} m² de piso · norte para cima · malha de 10 m · azul, laranja e roxo: rotas · vermelho: ataque · verde: defesa · azul-claro: itens · rosa: nascimentos de Cada um por si</text>");
            Sheet(o, 0, k, false);
            if (upper) Sheet(o, w + 40, k, true);
            return o.Append("</svg>").ToString();
        }
        private void Sheet(StringBuilder o, double left, double k, bool upper)
        {
            Vec3 lo = Level.BoundsMin, hi = Level.BoundsMax; const float Cut = 2.4f;
            double X(double x) => left + (x - lo.X) * k; double Z(double z) => 60 + (z - lo.Z) * k;
            o.Append($"<g><rect x=\"{F(left)}\" y=\"60\" width=\"{F((hi.X - lo.X) * k)}\" height=\"{F((hi.Z - lo.Z) * k)}\" fill=\"#2b3037\"/>");
            // Pisos por altura, em faixas ao longo de X.
            var rows = Enumerable.Range(0, Nav.Size).Where(i => Linked(i) && (Nav.Py[i] > Cut) == upper).GroupBy(i => (z: Nav.Pz[i], y: MathF.Round(Nav.Py[i] * 2) / 2));
            foreach (var row in rows)
            {
                var xs = row.Select(i => Nav.Px[i]).OrderBy(v => v).ToList(); float y = row.Key.y; string ink = Shade(y);
                for (int i = 0; i < xs.Count;) { int e = i; while (e + 1 < xs.Count && xs[e + 1] - xs[e] < 0.6f) e++; o.Append($"<rect x=\"{F(X(xs[i] - 0.25))}\" y=\"{F(Z(row.Key.z - 0.25))}\" width=\"{F((xs[e] - xs[i] + 0.5) * k)}\" height=\"{F(0.5 * k + 0.4)}\" fill=\"{ink}\"/>"); i = e + 1; }
            }
            for (double g = Math.Ceiling(lo.X / 10) * 10; g < hi.X; g += 10) o.Append($"<path d=\"M{F(X(g))} 60V{F(Z(hi.Z))}\" stroke=\"#fff\" stroke-opacity=\".08\"/><text x=\"{F(X(g))}\" y=\"70\" font-size=\"9\" fill=\"#8b939c\">{F(g)}</text>");
            for (double g = Math.Ceiling(lo.Z / 10) * 10; g < hi.Z; g += 10) o.Append($"<path d=\"M{F(left)} {F(Z(g))}H{F(X(hi.X))}\" stroke=\"#fff\" stroke-opacity=\".08\"/><text x=\"{F(left + 2)}\" y=\"{F(Z(g))}\" font-size=\"9\" fill=\"#8b939c\">{F(g)}</text>");
            void Area(Area a, string ink, string name)
            {
                if ((a.Y > Cut) != upper) return;
                o.Append($"<rect x=\"{F(X(a.X0))}\" y=\"{F(Z(a.Z0))}\" width=\"{F((a.X1 - a.X0) * k)}\" height=\"{F((a.Z1 - a.Z0) * k)}\" fill=\"{ink}\" fill-opacity=\".35\" stroke=\"{ink}\" stroke-width=\"2\"/><text x=\"{F(X((a.X0 + a.X1) / 2))}\" y=\"{F(Z((a.Z0 + a.Z1) / 2) + 11)}\" font-size=\"30\" font-weight=\"700\" text-anchor=\"middle\" fill=\"#fff\" fill-opacity=\".9\">{name}</text>");
            }
            if (Arena != null) { Area(Arena.Sites.A, "#e0b020", "A"); Area(Arena.Sites.B, "#e0b020", "B"); Area(Arena.Bases.Attack, "#e04a3a", ""); Area(Arena.Bases.Defense, "#35b060", ""); }
            foreach (var p in Pieces().Where(p => p.Collider != SolidCollider.Clip || p.Prop || p.Top - p.Bottom < 1.4f).OrderBy(p => p.Top))
            {
                float from = upper ? 3.2f : -9, to = upper ? 99 : Cut;
                if (p.Bottom > to || p.Top < from + 0.4f || !p.Plain) continue;
                float tall = p.Top - p.Bottom, foot = MathF.Max(0, p.Bottom);
                // Piso, laje e forro não são obstáculo.
                if (p.H.X * p.H.Z * 4 > 60 && tall < 1.6f) continue;
                if (tall < 0.35f && !p.Prop) continue;
                if (!upper && p.Bottom > 1.9f || upper && p.Bottom < Cut && p.Top < 5.1f) continue;
                string ink = p.Collider == SolidCollider.Clip ? "#6d7a86" : tall > 1.45f ? (p.Mat == "container" || p.Prop ? "#3b2a1c" : "#0f1216") : "#8a5a2b";
                o.Append($"<rect x=\"{F(-p.H.X * k)}\" y=\"{F(-p.H.Z * k)}\" width=\"{F(p.H.X * 2 * k)}\" height=\"{F(p.H.Z * 2 * k)}\" transform=\"translate({F(X(p.C.X))} {F(Z(p.C.Z))}) rotate({F(-p.Ry * 180 / Math.PI)})\" fill=\"{ink}\"/>");
            }
            foreach (var d in Level.Fixtures.Doors) if ((d.P.Y > Cut) == upper) { double dx = Math.Cos(d.Ry) * d.W, dz = -Math.Sin(d.Ry) * d.W, x0 = d.Kind == DoorKind.Lift ? d.P.X - dx / 2 : d.P.X, z0 = d.Kind == DoorKind.Lift ? d.P.Z - dz / 2 : d.P.Z; o.Append($"<path d=\"M{F(X(x0))} {F(Z(z0))}l{F(dx * k)} {F(dz * k)}\" stroke=\"{(d.Open ? "#5fd08a" : "#ff8f5a")}\" stroke-width=\"3\"/>"); }
            if (Plan != null)
            {
                for (int i = 0; i < Plan.Lanes.Length; i++)
                {
                    var path = LanePath(Plan.Lanes[i]); bool pen = false; var d = new StringBuilder();
                    for (int n = 0; n < path.Count; n += 2) { bool on = (path[n].Y > Cut) == upper; if (on) d.Append($"{(pen ? "L" : "M")}{F(X(path[n].X))} {F(Z(path[n].Z))}"); pen = on; }
                    o.Append($"<path d=\"{d}\" fill=\"none\" stroke=\"{LaneInk[i % 3]}\" stroke-width=\"4\" stroke-opacity=\".75\" stroke-dasharray=\"10 6\"/>");
                }
                if (Plan.Solo != null) foreach (var p in Plan.Solo) if ((p.Y > Cut) == upper) o.Append($"<circle cx=\"{F(X(p.X))}\" cy=\"{F(Z(p.Z))}\" r=\"5\" fill=\"#e84fd0\" stroke=\"#fff\"/>");
                foreach (var c in Plan.Callouts) if ((c.P.Y > Cut) == upper) o.Append($"<text x=\"{F(X(c.P.X))}\" y=\"{F(Z(c.P.Z) + 4)}\" font-size=\"12\" text-anchor=\"middle\" fill=\"#fff\" stroke=\"#000\" stroke-width=\"3\" paint-order=\"stroke\">{c.Name}</text>");
            }
            foreach (var s in Level.Pickups) if ((s.P.Y > Cut) == upper) o.Append($"<rect x=\"{F(X(s.P.X) - 3)}\" y=\"{F(Z(s.P.Z) - 3)}\" width=\"6\" height=\"6\" fill=\"#50d8ff\" stroke=\"#000\"/>");
            o.Append($"<text x=\"{F(left + 14)}\" y=\"{F(Z(hi.Z) - 10)}\" font-size=\"14\" fill=\"#dfe4ea\">{(upper ? "Andares de cima" : "Térreo")}</text></g>");
        }
        private static string Shade(float y)
        {
            // Mais claro é mais alto; abaixo do zero puxa para o verde.
            if (y < -0.2f) return y < -2 ? "#2f5a52" : "#43705f";
            int v = (int)Math.Min(200, 104 + y * 16); return $"#{v:x2}{v:x2}{Math.Max(0, v - 8 + (int)(y * 5)):x2}";
        }
    }
}
