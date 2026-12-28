using System;
using System.IO;
using System.Text;
using Deadlock.Art;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>Posição e giro sem escala, nos eixos da web (X para a direita, frente em -Z).</summary>
    internal struct Rigid
    {
        public Vector3 P; public Quaternion Q;
        public Rigid(Vector3 p, Quaternion q) { P = p; Q = q; }
        public static Rigid operator *(in Rigid a, in Rigid b) => new Rigid(a.P + a.Q * b.P, a.Q * b.Q);
        public Rigid Inverse { get { var q = Quaternion.Inverse(Q); return new Rigid(q * -P, q); } }
        /// <summary>Ângulos em radianos, ordem YXZ.</summary>
        public static Quaternion Turn(Vector3 e) => Quaternion.Euler(e * Mathf.Rad2Deg);
        public static void Put(Transform t, Vector3 p, Quaternion q) { t.localPosition = new Vector3(-p.x, p.y, p.z); t.localRotation = Map.Q(q.x, q.y, q.z, q.w); }
        public static float Smooth(float t, float a, float b) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3 - 2 * t); }
    }

    /// <summary>O que a arma está fazendo neste quadro.</summary>
    internal struct HandFrame
    {
        public float Dt; /// <summary>0 na empunhadura, 1 no carregador.</summary>
        public float Reach; public Vector3 Mag; public float Lever, Pump, Spin;
        /// <summary>Só nas facas e granadas: a arma sem o golpe e com ele, para a mão livre não acompanhar a lâmina.</summary>
        public Rigid? Body; public Rigid Rig;
        public bool Grenade; public float Pull, Open; public Vector3? Free;
        /// <summary>Do espaço do escudo para o das mãos.</summary>
        public Rigid? Shield;
    }

    /// <summary>Duas mãos com pele que assumem a pose de cada arma e acompanham gatilho, recarga, alavanca e faca. Espelha HandRig de handPoses.ts.</summary>
    internal sealed class HandRig
    {
        private const float PinPull = 0.07f, TriggerTime = 0.11f, ThumbTwist = 16; private const int Size = 24, Thumb = 19;
        private static readonly string[] Fingers = { "index", "middle", "ring", "pinky" };
        private static readonly Vector3[] Hinge = { new Vector3(0.98033f, 0.15527f, 0.12187f), new Vector3(0.99924f, 0.03489f, 0.01745f), new Vector3(0.99240f, -0.08682f, -0.08716f), new Vector3(0.95647f, -0.22082f, -0.19081f) };
        private static readonly Vector3 ThumbHinge = new Vector3(0.36881f, 0.70146f, 0.60986f); private static readonly float[] Spread = { -9, -2, 5, 13 }, Bend = { 32, 42, 26 }, ThumbBend = { 14, 16 };

        private sealed class Fit
        {
            public Vector3 At; public Quaternion Turn = Quaternion.identity; public readonly float[] B = new float[Size];
            public Fit Set(float[] p) { At = new Vector3(p[0], p[1], p[2]); Turn = Quaternion.Normalize(new Quaternion(p[3], p[4], p[5], p[6])); Array.Copy(p, 7, B, 0, Size); return this; }
            public Fit Copy(Fit o) { At = o.At; Turn = o.Turn; Array.Copy(o.B, B, Size); return this; }
            public void Mix(Fit o, float k) { At = Vector3.Lerp(At, o.At, k); Turn = Quaternion.Slerp(Turn, o.Turn, k); for (int i = 0; i < Size; i++) B[i] += (o.B[i] - B[i]) * k; }
            public void EaseThumb() { float k = ThumbTwist / Mathf.Max(ThumbTwist, B[Thumb]); for (int i = 0; i < 3; i++) B[Thumb + i] *= k; }
            public void Curl(int finger, float a, float b, float c) { int i = 3 + finger * 4; B[i + 1] += a; B[i + 2] += b; B[i + 3] += c; }
        }

        private sealed class Hand
        {
            private readonly Transform _root; private readonly bool _left; private readonly (Transform Full, Transform Half) _wrist; private readonly (Transform Full, Transform Half)[] _bones = new (Transform, Transform)[15];
            public readonly Fit Fit = new Fit(); public Renderer Skin;
            public Hand(Transform tree, char side)
            {
                _left = side == 'l'; _root = Find(tree, side + "_hand"); _wrist = (Find(tree, side + "_forearm"), Find(tree, side + "_wrist"));
                for (int f = 0; f < 5; f++) for (int i = 0; i < 3; i++) { string n = $"{side}_{(f < 4 ? Fingers[f] : "thumb")}{i + 1}"; _bones[f * 3 + i] = (Find(tree, n), Find(tree, n + "h")); }
            }
            private void Put((Transform Full, Transform Half) b, Quaternion q)
            {
                if (b.Full == null) return; if (_left) { q.y = -q.y; q.z = -q.z; }
                b.Full.localRotation = Map.Q(q.x, q.y, q.z, q.w); if (b.Half == null) return;
                if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); q.w += 1; q = Quaternion.Normalize(q); b.Half.localRotation = Map.Q(q.x, q.y, q.z, q.w);
            }
            private static Quaternion Vector(float x, float y, float z) { var v = new Vector3(x, y, z); float n = v.magnitude; return n < 1e-4f ? Quaternion.identity : Quaternion.AngleAxis(n, v / n); }
            public void Apply()
            {
                if (_root == null) return; var b = Fit.B; Rigid.Put(_root, Fit.At, Fit.Turn); Put(_wrist, Vector(b[0], b[1], b[2]));
                for (int f = 0; f < 4; f++)
                {
                    int o = 3 + f * 4; Put(_bones[f * 3], Quaternion.AngleAxis(Spread[f] - b[o], Vector3.forward) * Quaternion.AngleAxis(Bend[0] - b[o + 1], Hinge[f]));
                    for (int i = 1; i < 3; i++) Put(_bones[f * 3 + i], Quaternion.AngleAxis(Bend[i] - b[o + 1 + i], Hinge[f]));
                }
                Put(_bones[12], Vector(b[Thumb], b[Thumb + 1], b[Thumb + 2])); for (int i = 0; i < 2; i++) Put(_bones[13 + i], Quaternion.AngleAxis(ThumbBend[i] - b[Thumb + 3 + i], ThumbHinge));
            }
        }

        public readonly Transform Root; private readonly Hand _right, _left; private readonly Mesh[] _skins = new Mesh[2];
        /// <summary>Quanto o pino da granada já andou com a mão esquerda, nos eixos da web.</summary>
        public Vector3 Pin; private readonly Fit _gripR = new Fit(), _gripL = new Fit(), _reload = new Fit(), _spin = new Fit(), _guard, _shield; private bool _melee, _hasReload, _hasSpin; private float _trigger;

        private HandRig(Transform root)
        {
            Root = root; _right = new Hand(root, 'r'); _left = new Hand(root, 'l'); _guard = new Fit().Set(HandPoses.Weapons[WeaponId.Knife].Left); _shield = new Fit().Set(HandPoses.Shield);
            using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Game/hands").bytes)); _right.Skin = Skin(r, 0, "hand_r"); _left.Skin = Skin(r, 1, "hand_l");
        }

        public static HandRig Create(Transform parent)
        {
            var prefab = ArtLibrary.Item("arms"); if (prefab == null || Resources.Load<TextAsset>("Game/hands") == null) return null;
            var go = UnityEngine.Object.Instantiate(prefab, parent, false); go.name = "Mãos"; go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; return new HandRig(go.transform);
        }

        public void Dispose() { foreach (var m in _skins) if (m != null) UnityEngine.Object.Destroy(m); }

        private static Transform Find(Transform t, string name) { if (t.name == name) return t; foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; } return null; }

        /// <summary>A malha com ossos vem de hands.bytes: a cópia do acervo saiu sem pele. O material é o do acervo.</summary>
        private Renderer Skin(BinaryReader r, int side, string name)
        {
            int n = r.ReadInt32(), t = r.ReadInt32(), j = r.ReadInt32(); var bones = new Transform[j]; var bind = new Matrix4x4[j];
            for (int i = 0; i < j; i++) { bones[i] = Find(Root, Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()))); var m = new Matrix4x4(); for (int k = 0; k < 16; k++) m[k / 4, k % 4] = r.ReadSingle(); bind[i] = m; }
            var pos = new Vector3[n]; var nor = new Vector3[n]; var uv = new Vector2[n]; var w = new BoneWeight[n]; var idx = new int[t];
            for (int i = 0; i < n; i++)
            {
                pos[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); nor[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                var b = new BoneWeight { boneIndex0 = r.ReadByte(), boneIndex1 = r.ReadByte(), boneIndex2 = r.ReadByte(), boneIndex3 = r.ReadByte() }; b.weight0 = r.ReadByte() / 255f; b.weight1 = r.ReadByte() / 255f; b.weight2 = r.ReadByte() / 255f; b.weight3 = r.ReadByte() / 255f; w[i] = b;
            }
            for (int i = 0; i < t; i++) idx[i] = r.ReadUInt16();
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, vertices = pos, normals = nor, uv = uv, triangles = idx, boneWeights = w, bindposes = bind }; mesh.RecalculateTangents(); mesh.RecalculateBounds(); _skins[side] = mesh;
            var old = Find(Root, name).GetComponent<Renderer>(); var mat = old.sharedMaterial; foreach (var o in Root.GetComponentsInChildren<MeshRenderer>(true)) o.enabled = false;
            var go = new GameObject("pele " + name); go.transform.SetParent(Root, false); var s = go.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = mesh; s.bones = bones; s.rootBone = Root; s.sharedMaterial = mat; s.localBounds = new Bounds(Vector3.zero, Vector3.one * 4); s.quality = SkinQuality.Bone4; s.shadowCastingMode = ShadowCastingMode.Off;
            return s;
        }

        public bool LeftVisible { set { if (_left.Skin != null && _left.Skin.enabled != value) _left.Skin.enabled = value; } }
        public void SetWeapon(WeaponId id) => Take(HandPoses.Weapons[id], id.Blade());
        public void HoldGrenade(GrenadeId id) => Take(HandPoses.Grenades[id], true);
        private void Take(Hands p, bool melee)
        {
            _gripR.Set(p.Right); _gripL.Set(p.Left); _hasReload = p.Reload != null; _hasSpin = p.Spin != null; if (_hasReload) _reload.Set(p.Reload).EaseThumb(); if (_hasSpin) _spin.Set(p.Spin); _melee = melee; _trigger = 0;
        }
        /// <summary>Duas mãos fechadas em espelho, uma de cada lado, a `half` do meio (visor noturno), ou no meio de qualquer cabo (extintor).</summary>
        public void Straddle(float half, WeaponId like = WeaponId.Pistol)
        {
            SetWeapon(like); _gripR.At.x -= half;
            _gripL.Copy(_gripR); _gripL.At.x = -_gripR.At.x; var q = _gripR.Turn; _gripL.Turn = new Quaternion(q.x, -q.y, -q.z, q.w);
        }
        public void PullTrigger() => _trigger = TriggerTime;

        public void Update(in HandFrame f)
        {
            _trigger = Mathf.Max(0, _trigger - f.Dt); var r = _right.Fit.Copy(_gripR); var l = _left.Fit.Copy(f.Shield.HasValue ? _shield : _gripL);
            if (f.Shield.HasValue) { var h = f.Shield.Value * new Rigid(l.At, l.Turn); l.At = h.P; l.Turn = h.Q; }
            float press = Mathf.Sin(_trigger / TriggerTime * Mathf.PI); if (!_melee) r.Curl(0, 0, press * 7, press * 6);
            if (f.Lever > 0) { for (int i = 1; i < 4; i++) r.Curl(i, f.Lever * -30, f.Lever * -34, f.Lever * -12); r.At.y -= f.Lever * 0.012f; r.At.z -= f.Lever * 0.012f; }
            if (_hasSpin && f.Spin > 0 && f.Spin < 1) r.Mix(_spin, Rigid.Smooth(f.Spin, 0, 0.14f) * (1 - Rigid.Smooth(f.Spin, 0.84f, 1)));
            l.At.z += f.Pump;
            if (_hasReload && f.Reach > 0)
            {
                l.Mix(_reload, f.Reach); l.At += f.Mag * f.Reach; float mid = 4 * f.Reach * (1 - f.Reach); l.At.y -= mid * 0.035f; l.At.x -= mid * 0.02f; for (int i = 0; i < 4; i++) l.Curl(i, mid * -14, mid * -20, mid * -8);
            }
            Pin = Vector3.zero;
            if (f.Grenade)
            {
                float away = Rigid.Smooth(f.Pull, 0.45f, 1); Pin = new Vector3(-PinPull * Rigid.Smooth(f.Pull, 0, 0.45f), 0, 0); l.At += Pin; var gone = new Vector3(-away * 0.22f, -away * 0.3f, away * 0.06f); l.At += gone; Pin += gone;
                if (f.Free.HasValue) { l.Copy(_guard); l.At += f.Free.Value; }
                for (int i = 0; i < 4; i++) r.Curl(i, f.Open * -40, f.Open * -44, f.Open * -18); r.B[Thumb + 1] -= f.Open * 18; r.B[Thumb + 3] -= f.Open * 10;
            }
            if (f.Body.HasValue && !f.Shield.HasValue && (!f.Grenade || f.Free.HasValue)) { var h = f.Rig.Inverse * f.Body.Value * new Rigid(l.At, l.Turn); l.At = h.P; l.Turn = h.Q; }
            _right.Apply(); _left.Apply();
        }
    }
}
