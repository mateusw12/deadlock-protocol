using System;

namespace Deadlock.Core
{
    /// <summary>
    /// Árvore de caixas com um item por folha. Serve às peças fixas (montada de uma vez) e às móveis (inserir e tirar).
    /// Cada nó guarda a união dos grupos abaixo dele, para podar pela máscara.
    /// </summary>
    internal sealed class AabbTree
    {
        internal struct Node { public Vec3 Min, Max; public int Left, Right, Parent, Item, Groups, Height; }

        internal Node[] N = new Node[64];
        internal int Root = -1;
        private int _used, _free = -1;

        private int Alloc()
        {
            int i;
            if (_free >= 0) { i = _free; _free = N[i].Parent; }
            else { if (_used == N.Length) Array.Resize(ref N, N.Length * 2); i = _used++; }
            N[i] = new Node { Left = -1, Right = -1, Parent = -1, Item = -1 };
            return i;
        }
        private void Free(int i) { N[i].Parent = _free; N[i].Item = -1; _free = i; }

        private static float Area(in Vec3 a, in Vec3 b) { float x = b.X - a.X, y = b.Y - a.Y, z = b.Z - a.Z; return x * y + y * z + z * x; }
        internal static Vec3 Min(in Vec3 a, in Vec3 b) => new Vec3(a.X < b.X ? a.X : b.X, a.Y < b.Y ? a.Y : b.Y, a.Z < b.Z ? a.Z : b.Z);
        internal static Vec3 Max(in Vec3 a, in Vec3 b) => new Vec3(a.X > b.X ? a.X : b.X, a.Y > b.Y ? a.Y : b.Y, a.Z > b.Z ? a.Z : b.Z);

        // ------------------------------------------------ montagem de uma vez

        /// <summary>Monta a árvore inteira. As listas são paralelas; <paramref name="items"/> é reordenada.</summary>
        internal void Build(int[] items, Vec3[] min, Vec3[] max, int[] groups, int count)
        {
            if (count > 0) Root = Split(items, min, max, groups, 0, count);
        }
        private int Split(int[] items, Vec3[] min, Vec3[] max, int[] groups, int from, int to)
        {
            int me = Alloc();
            if (to - from == 1) { int k = items[from]; N[me].Min = min[k]; N[me].Max = max[k]; N[me].Item = k; N[me].Groups = groups[k]; return me; }
            Vec3 cmin = new Vec3(1e30f, 1e30f, 1e30f), cmax = -cmin;
            for (int i = from; i < to; i++) { var c = min[items[i]] + max[items[i]]; cmin = Min(cmin, c); cmax = Max(cmax, c); }
            var ext = cmax - cmin;
            int axis = ext.X >= ext.Y && ext.X >= ext.Z ? 0 : ext.Z >= ext.Y ? 2 : 1;
            float lo = Get(cmin, axis), span = Get(ext, axis);
            int mid = (from + to) / 2;
            if (span > 1e-6f)
            {
                // Corte de menor custo entre 16 faixas.
                const int B = 16;
                var bn = new int[B]; var bmin = new Vec3[B]; var bmax = new Vec3[B];
                for (int b = 0; b < B; b++) { bmin[b] = new Vec3(1e30f, 1e30f, 1e30f); bmax[b] = -bmin[b]; }
                for (int i = from; i < to; i++) { int k = items[i], b = Bin(Get(min[k] + max[k], axis), lo, span, B); bn[b]++; bmin[b] = Min(bmin[b], min[k]); bmax[b] = Max(bmax[b], max[k]); }
                float best = float.MaxValue; int cut = -1;
                for (int s = 1; s < B; s++)
                {
                    int nl = 0, nr = 0; Vec3 l0 = new Vec3(1e30f, 1e30f, 1e30f), l1 = -l0, r0 = l0, r1 = l1;
                    for (int b = 0; b < s; b++) if (bn[b] > 0) { nl += bn[b]; l0 = Min(l0, bmin[b]); l1 = Max(l1, bmax[b]); }
                    for (int b = s; b < B; b++) if (bn[b] > 0) { nr += bn[b]; r0 = Min(r0, bmin[b]); r1 = Max(r1, bmax[b]); }
                    if (nl == 0 || nr == 0) continue;
                    float cost = nl * Area(l0, l1) + nr * Area(r0, r1);
                    if (cost < best) { best = cost; cut = s; }
                }
                if (cut > 0)
                {
                    int i = from, j = to - 1;
                    while (i <= j)
                    {
                        int k = items[i];
                        if (Bin(Get(min[k] + max[k], axis), lo, span, B) < cut) i++; else { items[i] = items[j]; items[j] = k; j--; }
                    }
                    mid = i;
                }
            }
            int l = Split(items, min, max, groups, from, mid), r = Split(items, min, max, groups, mid, to);
            N[me].Left = l; N[me].Right = r; N[l].Parent = me; N[r].Parent = me;
            Refit(me);
            return me;
        }
        private static int Bin(float c, float lo, float span, int n) { int b = (int)((c - lo) / span * n); return b < 0 ? 0 : b >= n ? n - 1 : b; }
        private static float Get(in Vec3 v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;

        private void Refit(int i)
        {
            ref var n = ref N[i]; ref var l = ref N[n.Left]; ref var r = ref N[n.Right];
            n.Min = Min(l.Min, r.Min); n.Max = Max(l.Max, r.Max); n.Groups = l.Groups | r.Groups; n.Height = 1 + Math.Max(l.Height, r.Height);
        }

        // ------------------------------------------------ peças móveis

        internal int Insert(int item, in Vec3 min, in Vec3 max, int groups)
        {
            int leaf = Alloc();
            N[leaf].Min = min; N[leaf].Max = max; N[leaf].Item = item; N[leaf].Groups = groups;
            if (Root < 0) { Root = leaf; return leaf; }
            int at = Root;
            while (N[at].Item < 0)
            {
                ref var n = ref N[at];
                float area = Area(n.Min, n.Max), both = Area(Min(n.Min, min), Max(n.Max, max)), cost = 2 * both, down = 2 * (both - area);
                float cl = Down(n.Left, min, max) + down, cr = Down(n.Right, min, max) + down;
                if (cost < cl && cost < cr) break;
                at = cl < cr ? n.Left : n.Right;
            }
            int old = N[at].Parent, p = Alloc();
            N[p].Parent = old; N[p].Left = at; N[p].Right = leaf;
            N[at].Parent = p; N[leaf].Parent = p;
            if (old < 0) Root = p; else if (N[old].Left == at) N[old].Left = p; else N[old].Right = p;
            Climb(p);
            return leaf;
        }
        private float Down(int c, in Vec3 min, in Vec3 max)
        {
            ref var n = ref N[c];
            float a = Area(Min(n.Min, min), Max(n.Max, max));
            return n.Item >= 0 ? a : a - Area(n.Min, n.Max);
        }

        internal void Remove(int leaf)
        {
            int p = N[leaf].Parent;
            Free(leaf);
            if (p < 0) { Root = -1; return; }
            int s = N[p].Left == leaf ? N[p].Right : N[p].Left, g = N[p].Parent;
            Free(p);
            N[s].Parent = g;
            if (g < 0) { Root = s; return; }
            if (N[g].Left == p) N[g].Left = s; else N[g].Right = s;
            Climb(g);
        }

        private void Climb(int i) { while (i >= 0) { i = Balance(i); Refit(i); i = N[i].Parent; } }

        /// <summary>Rotação simples quando um lado fica dois níveis mais fundo.</summary>
        private int Balance(int a)
        {
            if (N[a].Item >= 0) return a;
            int l = N[a].Left, r = N[a].Right, d = N[r].Height - N[l].Height;
            if (d > 1) return Rotate(a, r, l, true);
            if (d < -1) return Rotate(a, l, r, false);
            return a;
        }
        private int Rotate(int a, int up, int other, bool right)
        {
            int f = N[up].Left, g = N[up].Right, p = N[a].Parent;
            N[up].Left = a; N[up].Parent = p; N[a].Parent = up;
            if (p < 0) Root = up; else if (N[p].Left == a) N[p].Left = up; else N[p].Right = up;
            int tall = N[f].Height > N[g].Height ? f : g, small = tall == f ? g : f;
            N[up].Right = tall; N[tall].Parent = up;
            if (right) N[a].Right = small; else N[a].Left = small;
            N[small].Parent = a;
            Refit(a);
            return up;
        }
    }
}
