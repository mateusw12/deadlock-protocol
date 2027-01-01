using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>
    /// Única ponte entre os eixos do Core (mão direita, yaw 0 olha para -Z) e os do Unity (mão esquerda): X troca de sinal.
    /// Ângulos do Core em radianos; os do Unity em graus.
    /// </summary>
    public static class Map
    {
        public static Vector3 P(Vec3 v) => new Vector3(-v.X, v.Y, v.Z);
        public static Vector3 P(float x, float y, float z) => new Vector3(-x, y, z);
        public static Vec3 Back(Vector3 v) => new Vec3(-v.x, v.y, v.z);
        public static Quaternion Q(float x, float y, float z, float w) => new Quaternion(x, -y, -z, w);
        /// <summary>Quem olha: câmera e personagens.</summary>
        public static float Yaw(float yaw) => 180f - yaw * Mathf.Rad2Deg;
        public static float Pitch(float pitch) => -pitch * Mathf.Rad2Deg;
        /// <summary>Objeto do cenário girado em torno de Y.</summary>
        public static Quaternion Turn(float ry) => Quaternion.Euler(0, -ry * Mathf.Rad2Deg, 0);
        /// <summary>Rotação 'YXZ' do Core.</summary>
        public static Quaternion Euler(float x, float y, float z) => Quaternion.Euler(x * Mathf.Rad2Deg, -y * Mathf.Rad2Deg, -z * Mathf.Rad2Deg);
        public static Color Rgb(int c) => new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);

        /// <summary>Os eventos são novos a cada passo: dá para trocar as posições no lugar e entregar o mesmo objeto a som, efeito e HUD.</summary>
        public static void Turn(SimEvent e)
        {
            static Vec3 M(Vec3 v) => new Vec3(-v.X, v.Y, v.Z);
            static void All(Vec3[] a) { if (a != null) for (int i = 0; i < a.Length; i++) a[i] = M(a[i]); }
            switch (e)
            {
                case GrenadeThrow x: if (x.From.HasValue) x.From = M(x.From.Value); break;
                case GrenadeBounce x: x.P = M(x.P); break;
                case GrenadeBurst x: x.P = M(x.P); x.N = M(x.N); break;
                case Shocked x: x.From = M(x.From); break;
                case PlayerShot x: All(x.Dirs); All(x.Ends); break;
                case Impact x: x.P = M(x.P); x.N = M(x.N); break;
                case EnemyHit x: x.P = M(x.P); x.Dir = M(x.Dir); break;
                case EnemyDeath x: x.P = M(x.P); x.Dir = M(x.Dir); break;
                case EnemyShot x: x.From = M(x.From); x.To = M(x.To); break;
                case EnemySpotted x: x.P = M(x.P); break;
                case PlayerHit x: x.From = M(x.From); break;
                case ShieldStruck x: x.P = M(x.P); x.To = M(x.To); x.From = M(x.From); break;
                case Footstep x: x.P = M(x.P); break;
                case SnowPrint x: x.P = M(x.P); x.Dir = M(x.Dir); break;
                case Vault x: x.P = M(x.P); break;
                case Called x: x.P = M(x.P); break;
                case DoorMove x: x.P = M(x.P); break;
                case DoorStop x: x.P = M(x.P); break;
                case GlassBreak x: x.P = M(x.P); x.Dir = M(x.Dir); break;
                case TyreBurst x: x.P = M(x.P); x.Out = M(x.Out); break;
                case LampHit x: x.P = M(x.P); x.Dir = M(x.Dir); break;
                case GadgetHit x: x.P = M(x.P); x.Dir = M(x.Dir); break;
                case PropLand x: x.P = M(x.P); break;
                case PropBreak x: x.P = M(x.P); x.Dir = M(x.Dir); break;
                case PropCrack x: x.P = M(x.P); x.Dir = M(x.Dir); break;
                case BeltToggle x: x.P = M(x.P); break;
                case GunDropped x: x.P = M(x.P); break;
                case GunTaken x: x.P = M(x.P); break;
                case CanisterLeak x: x.P = M(x.P); break;
                case CanisterHiss x: x.P = M(x.P); break;
                case CanisterBurst x: x.P = M(x.P); break;
                case PropTaken x: x.P = M(x.P); break;
                case PropThrown x: x.P = M(x.P); break;
                case BombDropped x: x.At = M(x.At); break;
                case BombPlanted x: x.At = M(x.At); break;
                case BombExploded x: x.At = M(x.At); break;
            }
        }
        /// <summary>Posição de evento, já virada por Turn.</summary>
        public static Vector3 E(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
