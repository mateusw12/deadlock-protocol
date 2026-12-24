using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>O que a partida usa da simulação. A Simulation preenche e entrega a TeamMatch ou a BombPlay.</summary>
    public class MatchWorld
    {
        /// <param name="crew">Assunto só dessa pessoa; -1 é de todos.</param>
        public delegate void EmitFn(SimEvent e, int crew = -1);
        /// <param name="slot">Lugar em Enemies de quem caiu e volta; -1 é um novo. Sem reaproveitar, a lista cresceria a cada queda.</param>
        public delegate Enemy SpawnFn(EnemySpawn s, int team, EnemyDef def, int slot = -1);
        public delegate void ReviveFn(Vec3 at, float yaw, int crew = 0);

        public LevelDef Level;
        public NavGrid Nav;
        public IPhysicsWorld Phys;
        public Rng Rng;
        /// <summary>A primeira de People.</summary>
        public ISafeTarget Me;
        /// <summary>Todas as pessoas, na ordem de Crew.</summary>
        public IReadOnlyList<ISafeTarget> People;
        /// <summary>Lista viva de alvos, a mesma do AIContext: quem cai sai dela.</summary>
        public List<ITargetView> Targets;
        public EmitFn Emit;
        public SpawnFn Spawn;
        public ReviveFn Revive;
        public Action Finish;

        // Só o modo com bomba usa (BombWorld na web).
        /// <summary>Tira o jogador de campo, para partidas só de bots.</summary>
        public Action Bench;
        public Action<Outfit> Equip;
        /// <summary>Explosão da bomba plantada neste ponto.</summary>
        public Action<Vec3> Explode;
    }
}
