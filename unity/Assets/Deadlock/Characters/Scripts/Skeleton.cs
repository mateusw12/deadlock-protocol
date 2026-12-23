using System;
using UnityEngine;
using static Deadlock.Characters.PoseMath;

namespace Deadlock.Characters
{
    /// <summary>Pose em construção no espaço do personagem: rotação de cada osso em relação ao pai (L), no espaço do personagem (G) e posição da junta (P).</summary>
    public sealed class Skeleton
    {
        public readonly ClipSet Set; public readonly int Count;
        public readonly Quaternion[] L, G; public readonly Vector3[] P;
        /// <summary>Da junta do pai até esta, em repouso, no porte deste personagem.</summary>
        public readonly Vector3[] Rest;
        /// <summary>Perna deste porte em relação à do porte dos clipes.</summary>
        public readonly float Scale;
        public Vector3 PelvisAt;
        public readonly int Pelvis, Spine1, Spine2, Spine3, Neck, Head;
        public readonly int[] Clav = new int[2], Upper = new int[2], Lower = new int[2], Hand = new int[2], Thigh = new int[2], Calf = new int[2], Foot = new int[2], Ball = new int[2];
        public readonly int[][] Fingers = new int[2][];
        private static readonly string[] FingerNames = { "thumb", "index", "middle", "ring", "pinky" };

        /// <param name="heads">Posições das juntas em repouso deste personagem; nulo usa as de referência.</param>
        public Skeleton(ClipSet set, Vector3[] heads = null)
        {
            Set = set; Count = set.Bones.Length; heads ??= set.Heads; L = new Quaternion[Count]; G = new Quaternion[Count]; P = new Vector3[Count]; Rest = new Vector3[Count];
            for (int i = 0; i < Count; i++) { int p = set.Parents[i]; Rest[i] = p < 0 ? heads[i] : heads[i] - heads[p]; L[i] = G[i] = One; }
            Pelvis = set.Index("pelvis"); Spine1 = set.Index("spine_01"); Spine2 = set.Index("spine_02"); Spine3 = set.Index("spine_03"); Neck = set.Index("neck_01"); Head = set.Index("head");
            for (int s = 0; s < 2; s++)
            {
                string e = s == 0 ? "_l" : "_r"; Clav[s] = set.Index("clavicle" + e); Upper[s] = set.Index("upperarm" + e); Lower[s] = set.Index("lowerarm" + e); Hand[s] = set.Index("hand" + e);
                Thigh[s] = set.Index("thigh" + e); Calf[s] = set.Index("calf" + e); Foot[s] = set.Index("foot" + e); Ball[s] = set.Index("ball" + e); Fingers[s] = new int[15];
                for (int f = 0; f < 5; f++) for (int k = 0; k < 3; k++) Fingers[s][f * 3 + k] = set.Index($"{FingerNames[f]}_0{k + 1}{e}");
            }
            Scale = LegOf(heads) / LegOf(set.Heads);
        }
        private float LegOf(Vector3[] h) => MathF.Sqrt((h[Thigh[0]] - h[Calf[0]]).sqrMagnitude) + MathF.Sqrt((h[Calf[0]] - h[Foot[0]]).sqrMagnitude);

        /// <summary>Recalcula G e P de L. Os pais vêm sempre antes dos filhos na lista.</summary>
        public void Solve()
        {
            for (int i = 0; i < Count; i++)
            {
                int p = Set.Parents[i];
                if (p < 0) { G[i] = L[i]; P[i] = PelvisAt; } else { G[i] = G[p] * L[i]; P[i] = P[p] + G[p] * Rest[i]; }
            }
        }
        /// <summary>Fixa a rotação de um osso no espaço do personagem. Vale depois de Solve, na ordem do pai para o filho.</summary>
        public void Set1(int bone, Quaternion g)
        {
            int p = Set.Parents[bone]; G[bone] = g; L[bone] = p < 0 ? g : Inv(G[p]) * g;
        }
        /// <summary>Refaz uma cadeia de filhos depois de mexer no pai.</summary>
        public void Follow(int bone) { int p = Set.Parents[bone]; G[bone] = G[p] * L[bone]; P[bone] = P[p] + G[p] * Rest[bone]; }

        /// <summary>Duas juntas até o alvo, com o cotovelo ou joelho para o lado de pole; k mistura com a pose atual.</summary>
        public void Reach(int upper, int lower, int end, Vector3 target, Vector3 pole, float k)
        {
            if (k <= 0) return;
            Vector3 s = P[upper], e0 = P[lower], h0 = P[end]; target = h0 + (target - h0) * k;
            float a = MathF.Sqrt(Rest[lower].sqrMagnitude), b = MathF.Sqrt(Rest[end].sqrMagnitude); Vector3 d = target - s; float l = Clamp(MathF.Sqrt(d.sqrMagnitude), MathF.Abs(a - b) + 1e-3f, (a + b) * 0.999f); d = Unit(d);
            // O plano da dobra mistura o que a pose tem com o que foi pedido.
            Vector3 bend = Unit(e0 - s) * (1 - k) + pole * k; bend = Unit(bend - d * Vector3.Dot(bend, d));
            float x = (a * a + l * l - b * b) / (2 * l), y = MathF.Sqrt(MathF.Max(0, a * a - x * x)); Vector3 elbow = s + d * x + bend * y, tip = s + d * l;
            Set1(upper, Norm(Arc(G[upper] * Rest[lower], elbow - s) * G[upper])); Follow(lower);
            Set1(lower, Norm(Arc(G[lower] * Rest[end], tip - P[lower]) * G[lower])); Follow(end);
        }
        /// <summary>Põe a mão numa rotação e leva metade da torção para o antebraço, para o punho não murchar.</summary>
        public void Wrist(int side, Quaternion hand, float k)
        {
            int lo = Lower[side], h = Hand[side]; Quaternion want = Mix(G[h], hand, k); Vector3 axis = Unit(Rest[h]); var t = Twist(Inv(G[lo]) * want, axis);
            Set1(lo, Norm(G[lo] * Mix(One, t, 0.5f))); Set1(h, want); for (int i = 0; i < 15; i++) Follow(Fingers[side][i]);
        }
        public void Curl(int side, Grip g, float k) { if (g == null || k <= 0) return; for (int i = 0; i < 15; i++) { int b = Fingers[side][i]; L[b] = Mix(L[b], g.Fingers[i], k); Follow(b); } }
    }

    /// <summary>Soma ponderada de clipes; parte dos ossos pode vir de outra soma.</summary>
    public sealed class Blend
    {
        public readonly Quaternion[] Q; public Vector3 Off; public float W;
        public Blend(int n) { Q = new Quaternion[n]; }
        public void Clear() { Array.Clear(Q, 0, Q.Length); Off = default; W = 0; }

        public void Add(Clip c, float time, float w, int from = 0, int to = int.MaxValue)
        {
            if (w <= 1e-4f) return;
            c.Locate(time, out int a, out int b, out float k); to = Math.Min(to, Q.Length);
            for (int i = from; i < to; i++)
            {
                var x = c.Bone(a, i); var y = c.Bone(b, i); float u = (1 - k) * w, v = (Dot(x, y) < 0 ? -k : k) * w;
                var q = new Quaternion(x.x * u + y.x * v, x.y * u + y.y * v, x.z * u + y.z * v, x.w * u + y.w * v); var o = Q[i];
                if (Dot(o, q) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                Q[i] = new Quaternion(o.x + q.x, o.y + q.y, o.z + q.z, o.w + q.w);
            }
            Off += (c.Offset(a) * (1 - k) + c.Offset(b) * k) * w; W += w;
        }
        public void End() { for (int i = 0; i < Q.Length; i++) Q[i] = Norm(Q[i]); if (W > 1e-6f) Off *= 1 / W; }
    }
}
