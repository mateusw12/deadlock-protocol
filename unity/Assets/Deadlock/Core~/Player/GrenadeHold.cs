using System;

namespace Deadlock.Core
{
    /// <summary>Mãos no quadro. Pull: pino puxado, 0–1. Open: mão direita aberta, 0–1. Free: desvio da mão esquerda livre; nulo enquanto segura o pino.</summary>
    public struct HoldFrame { public float Pull, Open; public Vec3? Free; }

    /// <summary>Granada em primeira pessoa: segurar, puxar o pino, armar o braço e soltar. Só a pose; quem desenha move o modelo e as mãos.</summary>
    public sealed class GrenadeHold
    {
        /// <summary>Posição (direita, cima, trás) do conjunto na câmera.</summary>
        private static readonly Vec3 Hip = new Vec3(0.1f, -0.15f, -0.4f);
        /// <summary>Desvio que deixa a mão esquerda fora do quadro.</summary>
        private const float Hidden = -0.34f;
        // Posição e rotação (x, y, z) do conjunto em relação ao quadril; por último, o desvio da mão esquerda livre em relação à guarda da faca.
        private static readonly float[] Rest = { 0, 0, 0, 0.12f, 0.25f, -0.1f, 0, Hidden, 0.1f };
        /// <summary>Junta as mãos, dá o tranco que tira o pino e leva o braço para trás, com a outra mão apontando. Índice: ThrowKind.</summary>
        private static readonly PoseKey[][] Wind =
        {
            new[]
            {
                new PoseKey(0.08f, -0.05f, 0.04f, 0.02f, 0.15f, 0.35f, 0.12f, 0, Hidden, 0.1f),
                new PoseKey(0.18f, -0.02f, 0.03f, 0.05f, 0.25f, 0.3f, -0.1f, 0, Hidden, 0.1f),
                new PoseKey(0.28f, 0.07f, 0.09f, 0.09f, 0.7f, 0.12f, -0.25f, 0.02f, Hidden, 0.02f),
                new PoseKey(0.42f, 0.13f, 0.13f, 0.1f, 1, 0, -0.35f, 0.02f, 0.06f, -0.06f),
            },
            new[]
            {
                new PoseKey(0.08f, -0.05f, 0.03f, 0.02f, 0.15f, 0.35f, 0.12f, 0, Hidden, 0.1f),
                new PoseKey(0.18f, -0.02f, 0.02f, 0.05f, 0.2f, 0.3f, -0.05f, 0, Hidden, 0.1f),
                new PoseKey(0.28f, 0.03f, 0.01f, 0.07f, -0.05f, 0.2f, -0.1f, 0.02f, Hidden, 0.04f),
                new PoseKey(0.42f, 0.06f, 0.01f, 0.08f, -0.25f, 0.1f, -0.14f, 0.02f, 0.03f, -0.03f),
            },
        };
        /// <summary>Por cima do ombro (ou por baixo, no curto): a granada sai em ReleaseTime e o braço completa o arco cruzando o corpo.</summary>
        private static readonly PoseKey[][] Hurl =
        {
            new[]
            {
                new PoseKey(0.06f, 0.08f, 0.2f, -0.04f, 0.85f, 0.05f, -0.2f, 0.02f, -0.08f, 0.02f),
                new PoseKey(0.12f, -0.01f, 0.15f, -0.2f, 0.15f, 0.15f, -0.05f, -0.02f, -0.2f, 0.08f),
                new PoseKey(0.21f, -0.12f, 0, -0.24f, -0.5f, 0.3f, 0.15f, -0.04f, Hidden, 0.12f),
                new PoseKey(0.32f, -0.24f, -0.2f, -0.12f, -0.9f, 0.45f, 0.3f, 0, Hidden, 0.1f),
                new PoseKey(0.44f, -0.24f, -0.42f, 0, -1, 0.4f, 0.3f, 0, Hidden, 0.1f),
            },
            new[]
            {
                new PoseKey(0.06f, 0.04f, -0.07f, 0, -0.35f, 0.12f, -0.08f, 0.02f, -0.12f, 0.04f),
                new PoseKey(0.12f, -0.02f, 0.02f, -0.18f, 0.3f, 0.15f, 0, 0, -0.22f, 0.08f),
                new PoseKey(0.21f, -0.05f, 0.13f, -0.2f, 0.85f, 0.15f, 0.05f, 0, Hidden, 0.1f),
                new PoseKey(0.32f, -0.06f, 0, -0.1f, 0.5f, 0.2f, 0.05f, 0, Hidden, 0.1f),
                new PoseKey(0.44f, -0.06f, -0.4f, 0, -0.2f, 0.2f, 0, 0, Hidden, 0.1f),
            },
        };

        /// <summary>Granada mostrada; None é nenhuma.</summary>
        public GrenadeId Id { get; private set; }
        public bool Active => Id != GrenadeId.None;
        /// <summary>Granada ainda na mão, pino ainda nela e mão esquerda dentro do quadro.</summary>
        public bool InHand { get; private set; }
        public bool PinVisible => Active && _frame.Pull < 1;
        public bool LeftVisible => _frame.Pull < 1 || _track.At[7] > Hidden + 0.01f;
        private readonly PoseTrack _track = new PoseTrack(Rest);
        private HoldFrame _frame;

        public void Show(GrenadeId id) { Id = id; InHand = id != GrenadeId.None; _frame = default; _track.Reset(); }

        /// <summary>Soma a pose a pos e euler (radianos), que chegam com o balanço da arma no quadril hip.</summary>
        public HoldFrame Pose(float dt, GrenadeHand hand, Vec3 hip, ref Vec3 pos, ref Vec3 euler)
        {
            bool gone = hand.Phase == HandPhase.Throw && hand.T >= GrenadesRules.ReleaseTime;
            if (hand.Phase == HandPhase.Throw) _track.Play(Hurl[(int)hand.How]); else if (hand.Phase != HandPhase.Idle) _track.Play(Wind[(int)hand.How]);
            _track.Update(dt);
            var a = _track.At;
            pos += Hip - hip + new Vec3(a[0], a[1], a[2]);
            euler += new Vec3(a[3], a[4], a[5]);
            // Some com o pino um pouco antes do fim da etapa, para voltar apontando.
            _frame.Pull = hand.Phase == HandPhase.Idle ? 0 : hand.Phase == HandPhase.Pin ? Math.Min(1, hand.T / (GrenadesRules.PinTime * 0.85f)) : 1;
            _frame.Free = _frame.Pull < 1 ? (Vec3?)null : new Vec3(a[6], a[7], a[8]);
            _frame.Open = GunMotionRules.Damp(_frame.Open, gone ? 1 : 0, 30, dt);
            InHand = Active && !gone;
            return _frame;
        }
    }
}
