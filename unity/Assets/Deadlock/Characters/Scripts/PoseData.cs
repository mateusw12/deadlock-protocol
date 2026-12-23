using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Deadlock.Characters
{
    /// <summary>
    /// Um clipe. Cada osso guarda a rotação em relação ao pai com os eixos do personagem (repouso = identidade),
    /// então o mesmo clipe serve a qualquer porte e não depende dos eixos que o FBX deu aos ossos.
    /// </summary>
    public sealed class Clip
    {
        public const float Fps = 30;
        public string Name; public int Frames; public bool Loop;
        /// <summary>Velocidade do corpo em m/s com o clipe em ritmo normal, medida no pé que está no chão; e a direção, em graus à direita da frente.</summary>
        public float Speed, Dir;
        /// <summary>Quando cada pé bate no chão, de 0 a 1. Todo ciclo começa na batida do esquerdo.</summary>
        public float StepL, StepR;
        internal short[] Off, Rot; internal int Bones;
        public float Length => (Frames - 1) / Fps;
        /// <summary>Metros por ciclo.</summary>
        public float Stride => Speed * Length;
        private const float P = 1f / 8192, Q = 1f / 32767;

        internal Quaternion Bone(int frame, int bone) { int i = (frame * Bones + bone) * 4; return new Quaternion(Rot[i] * Q, Rot[i + 1] * Q, Rot[i + 2] * Q, Rot[i + 3] * Q); }
        internal Vector3 Offset(int frame) => new Vector3(Off[frame * 3] * P, Off[frame * 3 + 1] * P, Off[frame * 3 + 2] * P);
        internal void Locate(float t, out int a, out int b, out float k)
        {
            float f = PoseMath.Clamp(t * Fps, 0, Frames - 1); a = Math.Min((int)f, Frames - 1); b = Math.Min(a + 1, Frames - 1); k = f - a;
        }
    }

    /// <summary>Esqueleto de referência e clipes, lidos de Resources/Characters/clips.bytes (gerado por tools/unity/characters/anims.py).</summary>
    public sealed class ClipSet
    {
        public string[] Bones; public int[] Parents;
        /// <summary>Posição de cada junta em repouso no porte de referência (scout), em metros.</summary>
        public Vector3[] Heads;
        public readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();
        public Clip this[string name] => Clips[name];
        public int Index(string bone) => Array.IndexOf(Bones, bone);

        private static ClipSet _shared;
        public static ClipSet Shared => _shared ??= Parse(Resources.Load<TextAsset>("Characters/clips").bytes);

        public static ClipSet Parse(byte[] data)
        {
            using var r = new BinaryReader(new MemoryStream(data));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "DLC1") throw new InvalidDataException("clips.bytes");
            int nb = r.ReadInt32(), nc = r.ReadInt32(); var s = new ClipSet { Bones = new string[nb], Parents = new int[nb], Heads = new Vector3[nb] };
            for (int i = 0; i < nb; i++) { s.Bones[i] = Text(r); s.Parents[i] = r.ReadInt16(); s.Heads[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
            var all = new Clip[nc];
            for (int i = 0; i < nc; i++) all[i] = new Clip { Name = Text(r), Frames = r.ReadInt32(), Loop = r.ReadBoolean(), Speed = r.ReadSingle(), Dir = r.ReadSingle(), StepL = r.ReadSingle(), StepR = r.ReadSingle(), Bones = nb };
            foreach (var c in all) { c.Off = Shorts(r, c.Frames * 3); c.Rot = Shorts(r, c.Frames * nb * 4); s.Clips[c.Name] = c; }
            return s;
        }
        internal static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
        private static short[] Shorts(BinaryReader r, int n) { var a = new short[n]; Buffer.BlockCopy(r.ReadBytes(n * 2), 0, a, 0, n * 2); return a; }
    }

    /// <summary>Mão numa arma: pulso no espaço da arma (x direita, y cima, z cano) e dedos em relação à palma. Dedos: polegar, indicador, médio, anelar, mínimo, três juntas cada.</summary>
    public sealed class Grip { public Vector3 At; public Quaternion Turn; public readonly Quaternion[] Fingers = new Quaternion[15]; }

    /// <summary>Pegadas por arma: "carbine.r", "carbine.l", "carbine.m" (carregador), "frag.r", "shield.l".</summary>
    public sealed class GripSet
    {
        public readonly Dictionary<string, Grip> Grips = new Dictionary<string, Grip>();
        private static GripSet _shared;
        public static GripSet Shared => _shared ??= Parse(Resources.Load<TextAsset>("Characters/grips").bytes);
        public Grip Get(string id) => id != null && Grips.TryGetValue(id, out var g) ? g : null;

        public static GripSet Parse(byte[] data)
        {
            using var r = new BinaryReader(new MemoryStream(data));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "DLG1") throw new InvalidDataException("grips.bytes");
            var s = new GripSet(); int n = r.ReadInt32(); Quaternion Q() => new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < n; i++)
            {
                string id = ClipSet.Text(r); var g = new Grip { At = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), Turn = Q() };
                for (int k = 0; k < 15; k++) g.Fingers[k] = Q();
                s.Grips[id] = g;
            }
            return s;
        }
    }
}
