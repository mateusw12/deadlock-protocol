using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Consulta e ações que os objetivos precisam da simulação.</summary>
    public interface IObjectiveWorld
    {
        int AliveIn(IReadOnlyList<string> groups);
        int TotalIn(IReadOnlyList<string> groups);
        void SpawnGroup(string group);
        bool PlayerIn(Zone zone);
        void OpenGate(int index);
        void Emit(SimEvent e);
    }

    public sealed class ObjectiveTracker
    {
        public int Index { get; private set; }
        public readonly HashSet<string> UsedTerminals = new HashSet<string>();
        /// <summary>Segundos acumulados em objetivos de defesa.</summary>
        public float Timer { get; private set; }
        /// <summary>Soma das recompensas já conquistadas.</summary>
        public int Earned { get; private set; }
        public bool Won { get; private set; }
        private readonly HashSet<string> _launched = new HashSet<string>();
        private readonly List<string> _active = new List<string>();
        private readonly LevelDef _level;
        private readonly IObjectiveWorld _world;

        public ObjectiveTracker(LevelDef level, IObjectiveWorld world) { _level = level; _world = world; }

        /// <summary>Nulo depois do último.</summary>
        public ObjectiveDef Current => Index < _level.Objectives.Count ? _level.Objectives[Index] : null;

        public void Start() { Spawn("start"); Enter(); }

        private void Spawn(string group)
        {
            if (!_launched.Add(group)) return;
            _world.SpawnGroup(group);
            foreach (var s in _level.Spawns) if (s.Group == group && s.Alerted) { _world.Emit(new Wave { Group = group }); break; }
        }

        private void Enter()
        {
            var o = Current;
            if (o == null) return;
            Timer = 0;
            foreach (string g in o.Spawn) Spawn(g);
            _world.Emit(new ObjectiveStart { Index = Index, Label = o.Label });
        }

        /// <summary>Terminais que podem ser usados agora. A lista é reaproveitada.</summary>
        public IReadOnlyList<string> ActiveTerminals()
        {
            _active.Clear();
            var o = Current;
            if (o != null && o.Type == ObjectiveType.Activate) foreach (string t in o.Terminals) if (!UsedTerminals.Contains(t)) _active.Add(t);
            return _active;
        }

        public bool UseTerminal(string id)
        {
            ActiveTerminals();
            if (!_active.Contains(id)) return false;
            UsedTerminals.Add(id);
            _world.Emit(new TerminalUsed { Id = id });
            return true;
        }

        public void Update(float dt)
        {
            var o = Current;
            if (o == null || Won) return;
            bool done = false;
            switch (o.Type)
            {
                case ObjectiveType.Eliminate: done = _world.AliveIn(o.Groups) == 0; break;
                case ObjectiveType.Activate: done = ActiveTerminals().Count == 0; break;
                case ObjectiveType.Reach: done = _world.PlayerIn(o.Zone); break;
                case ObjectiveType.Defend:
                    // O tempo só corre com o jogador na área.
                    if (_world.PlayerIn(o.Zone)) Timer += dt;
                    foreach (var w in o.Waves) if (Timer >= w.At) Spawn(w.Group);
                    done = Timer >= o.Seconds;
                    break;
            }
            if (done) Finish(o);
        }

        private void Finish(ObjectiveDef o)
        {
            Earned += o.Reward;
            _world.Emit(new ObjectiveDone { Index = Index, Reward = o.Reward });
            for (int i = 0; i < _level.Gates.Count; i++) if (_level.Gates[i].OpensOn == Index) _world.OpenGate(i);
            Index++;
            if (Index >= _level.Objectives.Count) { Won = true; _world.Emit(new LevelWon()); } else Enter();
        }

        /// <summary>Texto de progresso curto para o HUD.</summary>
        public string Progress()
        {
            var o = Current;
            if (o == null) return "";
            switch (o.Type)
            {
                case ObjectiveType.Eliminate: { int t = _world.TotalIn(o.Groups); return $"{t - _world.AliveIn(o.Groups)} / {t}"; }
                case ObjectiveType.Activate: return $"{o.Terminals.Count - ActiveTerminals().Count} / {o.Terminals.Count}";
                case ObjectiveType.Defend: return _world.PlayerIn(o.Zone) ? $"{(int)MathF.Ceiling(o.Seconds - Timer)} s" : "Volte para a área";
                default: return "";
            }
        }
    }
}
