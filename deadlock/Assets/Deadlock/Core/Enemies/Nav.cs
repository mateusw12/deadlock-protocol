using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    public static class NavRules
    {
        /// <summary>Lado da célula, em metros.</summary>
        public const float Cell = 0.5f;
    }

    /// <summary>
    /// Grade de navegação em camadas gerada a partir da física: cada célula pode ter vários pisos
    /// (passarela sobre corredor). Só entram pontos onde uma pessoa em pé cabe.
    /// As contas intermediárias são em double, como na web, para a rota sair a mesma.
    /// </summary>
    public sealed class NavGrid
    {
        private const double Cell = NavRules.Cell;
        private const float AgentRadius = 0.36f;
        private const float MaxStep = 0.42f;
        // +x, -x, +z, -z e as diagonais.
        private static readonly int[] DirX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] DirZ = { 0, 0, 1, -1, 1, -1, 1, -1 };
        /// <summary>Direção por (dx + 1) * 3 + dz + 1.</summary>
        private static readonly int[] DirOf = { 7, 1, 6, 3, -1, 2, 5, 0, 4 };

        public readonly int Nx, Nz;
        private readonly double _x0, _z0;
        /// <summary>Primeiro nó e quantidade por célula.</summary>
        private readonly int[] _first;
        private readonly byte[] _count;
        public readonly float[] Px, Py, Pz;
        /// <summary>8 vizinhos por nó; -1 é sem ligação.</summary>
        public readonly int[] Links;
        /// <summary>4 pulos por nó, sobre obstáculo baixo, e a altura de cada um; -1 é sem pulo.</summary>
        private readonly int[] _hops;
        private readonly float[] _tops;
        /// <summary>Metros que um pulo custa na rota, além da distância, e células que ele alcança.</summary>
        private const float HopCost = 4;
        private const int HopReach = 5;
        /// <summary>Região conectada de cada nó; -1 é isolado da área jogável.</summary>
        private readonly int[] _region;
        public readonly int Size;
        /// <summary>Penalidade de custo perto de obstáculos, para rotas mais naturais.</summary>
        private readonly float[] _penalty;
        private readonly bool[] _isolated;
        /// <summary>Nós ligados à entrada e afastados de paredes, bons para alguém nascer.</summary>
        public readonly int[] Open;

        // Memória reaproveitada das buscas.
        private readonly float[] _g, _f;
        private readonly int[] _from;
        private readonly uint[] _stamp, _closed;
        private uint _round;
        private int[] _heap = new int[256];
        private int _heapSize;
        private readonly List<int> _nodes = new List<int>(256);
        private int[] _stack = new int[256];

        public NavGrid(IPhysicsWorld phys, LevelDef level)
        {
            Vec3 min = level.BoundsMin, max = level.BoundsMax;
            _x0 = min.X; _z0 = min.Z;
            Nx = (int)Math.Ceiling((max.X - min.X) / Cell);
            Nz = (int)Math.Ceiling((max.Z - min.Z) / Cell);
            _first = new int[Nx * Nz];
            _count = new byte[Nx * Nz];
            Array.Fill(_first, -1);
            int guess = Nx * Nz + 256;
            var xs = new List<float>(guess); var ys = new List<float>(guess); var zs = new List<float>(guess);
            float top = max.Y + 1, bottom = min.Y - 0.5f;
            var down = new Vec3(0, -1, 0);
            for (int iz = 0; iz < Nz; iz++)
            {
                for (int ix = 0; ix < Nx; ix++)
                {
                    float x = (float)(_x0 + (ix + 0.5) * Cell), z = (float)(_z0 + (iz + 0.5) * Cell), y = top;
                    int cell = iz * Nx + ix;
                    for (int guard = 0; guard < 24 && y > bottom; guard++)
                    {
                        if (!phys.Raycast(new Vec3(x, y, z), down, y - bottom, G.Nav, out RayHit hit, false)) break;
                        y -= hit.Dist;
                        // Ao sair de um sólido por baixo a normal também vem para cima: só é piso se o ponto logo acima estiver fora dele.
                        if (hit.Normal.Y > 0.72f
                            && !phys.Raycast(new Vec3(x, y + 0.012f, z), down, 0.006f, G.Nav, out _)
                            && phys.Clear(new Vec3(x, y + 0.02f, z), new Vec3(x, y + 0.5f, z), G.Nav)
                            && phys.CapsuleFree(new Vec3(x, y + 1.07f, z), 0.34f, AgentRadius, G.Nav))
                        {
                            if (_count[cell] == 0) _first[cell] = xs.Count;
                            _count[cell]++;
                            xs.Add(x); ys.Add(y); zs.Add(z);
                        }
                        y -= 0.02f;
                    }
                }
            }
            int n = Size = xs.Count;
            Px = xs.ToArray(); Py = ys.ToArray(); Pz = zs.ToArray();
            Links = new int[n * 8];
            Array.Fill(Links, -1);
            _hops = new int[n * 4]; _tops = new float[n * 4];
            Array.Fill(_hops, -1);
            _penalty = new float[n];
            _g = new float[n]; _f = new float[n];
            _from = new int[n]; _stamp = new uint[n]; _closed = new uint[n];
            _region = new int[n];
            for (int i = 0; i < n; i++)
            {
                for (int d = 0; d < 4; d++) Links[i * 8 + d] = Step(i, DirX[d], DirZ[d]);
            }
            // Diagonais só quando os dois lados ortogonais também passam.
            for (int i = 0; i < n; i++)
            {
                for (int d = 4; d < 8; d++)
                {
                    int sx = DirX[d] > 0 ? 0 : 1, sz = DirZ[d] > 0 ? 2 : 3, a = Links[i * 8 + sx], c = Links[i * 8 + sz];
                    if (a < 0 || c < 0) continue;
                    int t = Links[a * 8 + sz];
                    if (t >= 0 && t == Links[c * 8 + sx]) Links[i * 8 + d] = t;
                }
                int sides = 0;
                for (int d = 0; d < 4; d++) if (Links[i * 8 + d] >= 0) sides++;
                _penalty[i] = sides < 4 ? 0.7f : 0f;
            }
            // Topos de caixas e telhados ficam fora: só vale o que se liga à entrada.
            Label();
            int s = Nearest(level.StartP, 2.5f), main = s >= 0 ? _region[s] : -1, count = 0;
            var isolated = new bool[n];
            for (int i = 0; i < n; i++)
            {
                isolated[i] = _region[i] != main;
                if (isolated[i]) Array.Fill(Links, -1, i * 8, 8); else if (_penalty[i] == 0) count++;
            }
            _isolated = isolated;
            Open = new int[count];
            for (int i = 0, k = 0; i < n; i++) if (!isolated[i] && _penalty[i] == 0) Open[k++] = i;
            for (int i = 0; i < n; i++) if (!isolated[i] && _penalty[i] > 0) for (int d = 0; d < 4; d++) if (Links[i * 8 + d] < 0) Hop(phys, i, d);
        }

        private int CellX(double x) => (int)Math.Floor((x - _x0) / Cell);
        private int CellZ(double z) => (int)Math.Floor((z - _z0) / Cell);

        private int Step(int i, int dx, int dz)
        {
            int ix = CellX(Px[i]) + dx, iz = CellZ(Pz[i]) + dz;
            if (ix < 0 || iz < 0 || ix >= Nx || iz >= Nz) return -1;
            int cell = iz * Nx + ix, f = _first[cell], end = f + _count[cell];
            for (int k = f; k < end; k++) if (MathF.Abs(Py[k] - Py[i]) <= MaxStep) return k;
            return -1;
        }


        /// <summary>Liga o nó ao primeiro piso igual do outro lado, se der para pular o que há no meio.</summary>
        private void Hop(IPhysicsWorld phys, int i, int d)
        {
            int cx = CellX(Px[i]), cz = CellZ(Pz[i]);
            for (int k = 2; k <= HopReach; k++)
            {
                int ix = cx + DirX[d] * k, iz = cz + DirZ[d] * k;
                if (ix < 0 || iz < 0 || ix >= Nx || iz >= Nz) return;
                int cell = iz * Nx + ix, f = _first[cell], end = f + _count[cell];
                for (int j = f; j < end; j++)
                {
                    if (_isolated[j] || MathF.Abs(Py[j] - Py[i]) > MaxStep) continue;
                    if (VaultRules.Across(phys, Point(i), Point(j), out float top)) { _hops[i * 4 + d] = j; _tops[i * 4 + d] = top; }
                    return;
                }
            }
        }

        /// <summary>O trecho da rota entre dois pontos é um pulo? Diz a altura a vencer.</summary>
        public bool Hops(Vec3 from, Vec3 to, out float top)
        {
            top = 0; int a = Nearest(from, 0.5f, 0.6f), b = Nearest(to, 0.5f, 0.6f);
            if (a >= 0 && b >= 0) for (int d = 0; d < 4; d++) if (_hops[a * 4 + d] == b) { top = _tops[a * 4 + d]; return true; }
            return false;
        }

        /// <summary>Numera as regiões conectadas para recusar rotas impossíveis sem varrer o mapa.</summary>
        private void Label()
        {
            int[] region = _region, links = Links, stack = _stack;
            Array.Fill(region, -1);
            int id = 0, sp = 0;
            for (int s = 0; s < Size; s++)
            {
                if (region[s] != -1 || (_isolated != null && _isolated[s])) continue;
                region[s] = id;
                stack[sp++] = s;
                while (sp > 0)
                {
                    int c = stack[--sp];
                    if (sp + 4 > stack.Length) Array.Resize(ref stack, stack.Length * 2);
                    for (int d = 0; d < 4; d++)
                    {
                        int m = links[c * 8 + d];
                        if (m >= 0 && region[m] == -1) { region[m] = id; stack[sp++] = m; }
                    }
                }
                id++;
            }
            _stack = stack;
        }

        /// <summary>Nó mais próximo, ou -1.</summary>
        public int Nearest(float x, float y, float z, float radius = 1.5f, float maxDy = 1.2f)
        {
            int cx = CellX(x), cz = CellZ(z), r = (int)Math.Ceiling(radius / Cell), best = -1;
            int x0 = Math.Max(0, cx - r), x1 = Math.Min(Nx - 1, cx + r), z1 = Math.Min(Nz - 1, cz + r);
            double bestD = double.PositiveInfinity;
            for (int iz = Math.Max(0, cz - r); iz <= z1; iz++)
            {
                for (int ix = x0; ix <= x1; ix++)
                {
                    int cell = iz * Nx + ix, f = _first[cell], end = f + _count[cell];
                    for (int i = f; i < end; i++)
                    {
                        double dy = Math.Abs((double)Py[i] - y);
                        if (dy > maxDy || (_isolated != null && _isolated[i])) continue;
                        double dx = (double)Px[i] - x, dz = (double)Pz[i] - z, d = dx * dx + dz * dz + dy * dy * 4;
                        if (d < bestD) { bestD = d; best = i; }
                    }
                }
            }
            return best;
        }
        public int Nearest(Vec3 p, float radius = 1.5f, float maxDy = 1.2f) => Nearest(p.X, p.Y, p.Z, radius, maxDy);

        private const float Toll = 6;
        private const double Pull = 1.6;
        /// <summary>Caminho simplificado. Vazio quando não há rota. <paramref name="avoid"/> soma custo perto de um caminho anterior.</summary>
        public List<Vec3> FindPath(Vec3 from, Vec3 to, Func<int, bool> avoid = null)
        {
            var path = new List<Vec3>();
            FindPath(from, to, path, avoid);
            return path;
        }
        /// <summary>O mesmo, sem alocar: escreve em <paramref name="path"/>, que começa limpo. Falso quando não há rota.</summary>
        public bool FindPath(Vec3 from, Vec3 to, List<Vec3> path, Func<int, bool> avoid = null, float toll = Toll)
        {
            path.Clear();
            int a = Nearest(from, 2f), b = Nearest(to, 2.5f);
            if (a < 0 || b < 0 || !Search(a, b, _nodes, avoid, toll)) return false;
            Smooth(_nodes, from, path);
            return true;
        }

        /// <summary>A* bruto: lista de nós, ou vazia.</summary>
        public List<int> Search(int a, int b, Func<int, bool> avoid = null)
        {
            var nodes = new List<int>();
            Search(a, b, nodes, avoid);
            return nodes;
        }
        /// <param name="toll">Metros a mais por nó evitado: o padrão quase o proíbe; pouco só desempata entre caminhos parecidos.</param>
        public bool Search(int a, int b, List<int> nodes, Func<int, bool> avoid = null, float toll = Toll)
        {
            nodes.Clear();
            float[] g = _g, f = _f;
            int[] from = _from, links = Links;
            uint[] stamp = _stamp, closed = _closed;
            if (_region[a] != _region[b]) return false;
            uint round = ++_round;
            _heapSize = 0;
            double tx = Px[b], ty = Py[b], tz = Pz[b];
            // Com pedágio leve qualquer caminho razoável serve: puxar mais para o destino evita abrir o mapa inteiro.
            double pull = avoid != null && toll < Toll ? Pull : 1;
            g[a] = 0; f[a] = (float)(Guess(a, tx, ty, tz) * pull); from[a] = -1; stamp[a] = round;
            Push(a);
            while (_heapSize > 0)
            {
                int cur = Pop();
                if (cur == b)
                {
                    for (int n = b; n >= 0; n = from[n]) nodes.Add(n);
                    nodes.Reverse();
                    return true;
                }
                if (closed[cur] == round) continue;
                closed[cur] = round;
                for (int d = 0; d < 12; d++)
                {
                    int n = d < 8 ? links[cur * 8 + d] : _hops[cur * 4 + d - 8];
                    if (n < 0 || closed[n] == round) continue;
                    double cost = g[cur] + (d < 4 ? Cell : d < 8 ? Cell * 1.414 : HopCost + Math.Abs((double)Px[n] - Px[cur]) + Math.Abs((double)Pz[n] - Pz[cur])) * (1 + (double)_penalty[n]) + (avoid != null && avoid(n) ? toll : 0);
                    if (stamp[n] != round || cost < g[n])
                    {
                        stamp[n] = round; g[n] = (float)cost; f[n] = (float)(cost + Guess(n, tx, ty, tz) * pull); from[n] = cur;
                        Push(n);
                    }
                }
            }
            return false;
        }
        private double Guess(int i, double tx, double ty, double tz)
        {
            double dx = Math.Abs(Px[i] - tx), dz = Math.Abs(Pz[i] - tz);
            return Math.Max(dx, dz) + 0.414 * Math.Min(dx, dz) + Math.Abs(Py[i] - ty) * 0.3;
        }

        private void Push(int n)
        {
            if (_heapSize == _heap.Length) Array.Resize(ref _heap, _heap.Length * 2);
            int[] heap = _heap;
            float[] f = _f;
            int i = _heapSize++;
            float key = f[n];
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (f[heap[p]] <= key) break;
                heap[i] = heap[p];
                i = p;
            }
            heap[i] = n;
        }

        private int Pop()
        {
            int[] heap = _heap;
            float[] f = _f;
            int top = heap[0], size = --_heapSize;
            if (size == 0) return top;
            int last = heap[size], i = 0;
            float key = f[last];
            for (;;)
            {
                int c = i * 2 + 1;
                if (c >= size) break;
                if (c + 1 < size && f[heap[c + 1]] < f[heap[c]]) c++;
                if (f[heap[c]] >= key) break;
                heap[i] = heap[c];
                i = c;
            }
            heap[i] = last;
            return top;
        }

        /// <summary>Anda em linha reta de nó em nó e devolve o último; -1 se algum trecho não é caminhável.</summary>
        public int LineWalk(int a, double bx, double bz, double ox = 0, double oz = 0)
        {
            int cur = a;
            double ax = Px[a] + ox, az = Pz[a] + oz;
            bx += ox; bz += oz;
            double lx = bx - ax, lz = bz - az;
            int steps = (int)Math.Ceiling(Math.Sqrt(lx * lx + lz * lz) / 0.2), cx = CellX(ax), cz = CellZ(az);
            for (int s = 1; s <= steps; s++)
            {
                int ix = CellX(ax + lx * s / steps), iz = CellZ(az + lz * s / steps);
                if (ix == cx && iz == cz) continue;
                int dx = ix - cx, dz = iz - cz;
                int n = dx < -1 || dx > 1 || dz < -1 || dz > 1 ? -1 : Links[cur * 8 + DirOf[(dx + 1) * 3 + dz + 1]];
                if (n < 0) return -1;
                cur = n; cx = ix; cz = iz;
            }
            return cur;
        }

        /// <summary>Se dá para ir em linha reta de um ponto a outro, com folga para o corpo.</summary>
        public bool Free(Vec3 from, Vec3 to)
        {
            int a = Nearest(from, 0.5f, 0.6f), b = Nearest(to, 0.5f, 0.6f);
            return a >= 0 && b >= 0 && Straight(a, b);
        }

        /// <summary>Se o ponto cai em piso caminhável.</summary>
        public bool Walkable(float x, float y, float z)
        {
            int n = Nearest(x, y, z, 0.5f, 0.6f);
            return n >= 0 && MathF.Max(MathF.Abs(Px[n] - x), MathF.Abs(Pz[n] - z)) <= 0.26f;
        }
        public bool Walkable(Vec3 p) => Walkable(p.X, p.Y, p.Z);

        /// <summary>Reta livre com folga lateral, para o corpo não raspar em quinas.</summary>
        private bool Straight(int a, int b)
        {
            double bx = Px[b], bz = Pz[b];
            if (LineWalk(a, bx, bz) != b) return false;
            double dx = bx - Px[a], dz = bz - Pz[a], len = Math.Sqrt(dx * dx + dz * dz), k = 0.21 / (len == 0 ? 1 : len);
            return LineWalk(a, bx, bz, -dz * k, dx * k) >= 0 && LineWalk(a, bx, bz, dz * k, -dx * k) >= 0;
        }

        private void Smooth(List<int> nodes, Vec3 from, List<Vec3> path)
        {
            path.Add(from);
            // Quem está fora da célula de partida volta a ela antes, para não cortar quina.
            int s = nodes[0];
            if (Math.Max(Math.Abs((double)Px[s] - from.X), Math.Abs((double)Pz[s] - from.Z)) > Cell / 2 + 0.01) path.Add(Point(s));
            int i = 0;
            while (i < nodes.Count - 1)
            {
                int j = Math.Min(nodes.Count - 1, i + 40);
                while (j > i + 1 && !Straight(nodes[i], nodes[j])) j--;
                path.Add(Point(nodes[j]));
                i = j;
            }
        }

        /// <summary>Marca todo nó a menos de <paramref name="radius"/> no plano e <paramref name="maxDy"/> de altura de um ponto.</summary>
        public void Mark(Vec3 p, float radius, float maxDy, bool[] marks)
        {
            int cx = CellX(p.X), cz = CellZ(p.Z), r = (int)Math.Ceiling(radius / Cell);
            for (int iz = Math.Max(0, cz - r); iz <= Math.Min(Nz - 1, cz + r); iz++)
                for (int ix = Math.Max(0, cx - r); ix <= Math.Min(Nx - 1, cx + r); ix++)
                {
                    int cell = iz * Nx + ix, f = _first[cell], end = f + _count[cell];
                    for (int i = f; i < end; i++) if (MathF.Abs(Py[i] - p.Y) < maxDy && Mathx.Hypot(Px[i] - p.X, Pz[i] - p.Z) < radius) marks[i] = true;
                }
        }

        public Vec3 Point(int n) => new Vec3(Px[n], Py[n], Pz[n]);
    }
}
