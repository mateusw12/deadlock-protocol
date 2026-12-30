using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>patrol, alert, chase, attack, search, return, dead.</summary>
    public enum AIState { Patrol, Alert, Chase, Attack, Search, Return, Dead }

    /// <summary>Alvo que uma partida protege ao nascer: a pessoa (Me da Simulation) e o Enemy.</summary>
    public interface ISafeTarget : ITargetView { new bool Safe { get; set; } }

    /// <summary>Parado no posto, fica agachado: Peek levanta de vez em quando para espiar, Low só quando a briga começa por perto.</summary>
    public enum HideMode { None, Peek, Low }

    /// <summary>Ordens do modo com bomba. Sem elas, o personagem circula por conta própria.</summary>
    public class Orders
    {
        /// <summary>Corre até o destino em vez de andar.</summary>
        public bool Run;
        /// <summary>Não sai do posto por barulho e desiste logo de quem perdeu de vista.</summary>
        public bool Focus;
        /// <summary>Parado, plantando ou desarmando.</summary>
        public bool Hold;
        /// <summary>Adversário além desta distância não desvia do objetivo, a não ser que tenha acabado de acertar.</summary>
        public float Far = float.PositiveInfinity;
        /// <summary>Briga sem avançar nem perseguir.</summary>
        public bool Stay;
        /// <summary>Para onde olhar enquanto espera.</summary>
        public Vec3? Look;
        public HideMode Hide;
        /// <summary>Avança de arma apontada: reage como quem já esperava, mesmo andando.</summary>
        public bool Assault;
        /// <summary>Granadas que ajudam o plano, da mais útil à menos; nulo é nenhuma.</summary>
        public IReadOnlyList<Lob> Lobs;
    }

    /// <summary>O que a IA usa da simulação. A Simulation cria um só e atualiza Time e Friendly a cada passo.</summary>
    public sealed class AIContext
    {
        public delegate void HurtFn(int id, float amount, bool head, Vec3 from, Vec3 at, Vec3 dir, Enemy by);
        public delegate bool ShootFn(Vec3 from, Vec3 dir, float max, int filter, out RayHit hit, Enemy by);
        public delegate bool WaitsFn(Vec3 at, float dx, float dz);
        public delegate Vec3? DeflectFn(Vec3 from, Vec3 dir, float max, Enemy by);
        public delegate void TossFn(Enemy by, GrenadeId id, Vec3 from, Vec3 v);

        public IPhysicsWorld Phys;
        public NavGrid Nav;
        public Rng Rng;
        /// <summary>Todos os personagens que podem ser alvo de alguém; lista viva da Simulation.</summary>
        public List<ITargetView> Targets;
        public List<Enemy> Others;
        public GrenadeSystem Grenades;
        public LevelDef Level;
        public Climate Climate;
        /// <summary>Luzes quebradas escurecem a sala e encurtam a visão.</summary>
        public Fixtures Lamps;
        public float Time;
        /// <summary>Fogo amigo ligado: aliado no caminho também se fere.</summary>
        public bool Friendly;

        public Action<SimEvent> Emit;
        public HurtFn Hurt;
        /// <summary>Barulho de tiro, ouvido só pelo outro time.</summary>
        public Action<Enemy> Heard;
        /// <summary>Próximo ponto da ronda de quem circula.</summary>
        public Func<Enemy, Vec3?> Goal;
        /// <summary>Raio do tiro; vidro quebra e objetos reagem no caminho.</summary>
        public ShootFn Shoot;
        /// <summary>O tiro dele chega de um ponto ao outro, mesmo que por cobertura fina.</summary>
        public Func<Vec3, Vec3, Enemy, bool> Thin;
        /// <summary>Abre a porta à frente e diz se ainda é preciso esperar.</summary>
        public WaitsFn Waits;
        /// <summary>Escudo do jogador no caminho do tiro: onde ele parou, ou nulo.</summary>
        public DeflectFn Deflect;
        /// <summary>A coronhada chegou ao adversário colado.</summary>
        public Action<Enemy, ITargetView, float> Smash;
        /// <summary>Explosiva à vista que pode ferir este personagem.</summary>
        public Func<Enemy, LiveGrenade> Threat;
        /// <summary>Solta a granada da mão.</summary>
        public TossFn Toss;
        /// <summary>Armas no chão; nulo é nenhuma.</summary>
        public Drops Drops;
        /// <summary>Troca a arma da mão pela do chão.</summary>
        public Action<Enemy, DroppedGun> Take;
        /// <summary>Pega um objeto ao lado para jogar no adversário; nulo ou falso, não há.</summary>
        public Func<Enemy, ITargetView, bool> Grab;
        /// <summary>Lado para onde sair de um objeto que vem voando; nulo é nenhum.</summary>
        public Func<Enemy, Vec3?> Incoming;

        /// <summary>Quando alguém procurou caminho livre de aliados: é caro, então só um por passo.</summary>
        public float LanedAt = -1;
        private bool[] _lanes;
        private Func<int, bool> _inLane;
        /// <summary>Zera e devolve o piso marcado como caminho de aliado; InLane o consulta.</summary>
        public bool[] ClearLanes()
        {
            if (_lanes == null || _lanes.Length != Nav.Size) _lanes = new bool[Nav.Size]; else Array.Clear(_lanes, 0, _lanes.Length);
            return _lanes;
        }
        public Func<int, bool> InLane => _inLane ??= n => _lanes[n];
    }
}
