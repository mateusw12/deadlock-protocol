using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>
    /// O tempo na partida e o que ele muda nas regras, igual para pessoas e bots. Tem sorteio próprio, pela semente:
    /// todos os aparelhos veem a mesma sequência e o resto da partida não muda por causa dele.
    /// </summary>
    public sealed class Climate
    {
        /// <summary>Primeira mudança do tempo dinâmico, intervalo entre as outras e quanto dura a passagem, em segundos.</summary>
        private const float First = 100, Every = 90, Spread = 60, Turn = 25;
        /// <summary>Trovoadas por minuto na chuva forte e quanto o trovão encobre os outros sons.</summary>
        private const float Bolts = 3, Roar = 2.5f, Cover = 0.55f;
        private const float Roof = 40;

        private struct Effect
        {
            /// <summary>Fração do alcance de visão, do alcance dos sons e da firmeza do pé em metal e terra.</summary>
            public float Sight, Sound, Grip;
            public Effect(float sight, float sound, float grip) { Sight = sight; Sound = sound; Grip = grip; }
        }
        private static readonly Effect[] Effects =
        {
            new Effect(1, 1, 1), new Effect(1, 1, 1), new Effect(0.95f, 0.88f, 0.92f), new Effect(0.78f, 0.62f, 0.72f), new Effect(0.55f, 1, 1), new Effect(0.8f, 0.78f, 1),
        };

        public static readonly IReadOnlyList<Sky> Dry = new[] { Sky.Clear, Sky.Clear, Sky.Cloudy, Sky.LightRain, Sky.HeavyRain, Sky.Fog };
        public static readonly IReadOnlyList<Sky> Cold = new[] { Sky.Clear, Sky.Cloudy, Sky.Snow, Sky.Snow, Sky.Fog };
        /// <summary>Neve só cai em fase de neve; nela não chove.</summary>
        public static IReadOnlyList<Sky> Of(LevelDef l) => l.Env.Particles == "snow" ? Cold : Dry;

        public static bool Offers(LevelDef l, Sky sky) { foreach (var s in Of(l)) if (s == sky) return true; return false; }

        public Sky Now { get; private set; }
        /// <summary>Estava assim antes; Blend vai de 0 a 1 durante a passagem.</summary>
        private Sky _before;
        private float _blend = 1, _next, _bolt, _roar;
        private readonly bool _shifting;
        /// <summary>Segura o tempo como está; solto, a contagem continua de onde parou.</summary>
        public bool Held;
        private readonly IReadOnlyList<Sky> _options;
        private readonly Rng _rng;
        private readonly IPhysicsWorld _phys;
        private readonly Dictionary<long, float> _roofs = new Dictionary<long, float>();

        /// <param name="fixedSky">Nulo: muda durante a partida.</param>
        public Climate(IPhysicsWorld phys, LevelDef level, Sky? fixedSky, int seed)
        {
            _phys = phys; _options = Of(level); _rng = new Rng(unchecked(seed * 31 + 0x51ab)); _shifting = !fixedSky.HasValue;
            Now = _before = !fixedSky.HasValue ? Pick() : Offers(level, fixedSky.Value) ? fixedSky.Value : Sky.Cloudy;
            _next = First; _bolt = NextBolt();
        }

        private Sky Pick() => _options[Math.Min(_options.Count - 1, (int)(_rng.Next() * _options.Count))];
        private float NextBolt() => 60 / Bolts * _rng.Range(0.4f, 1.6f);
        private float Mix(Func<Effect, float> part) { float a = part(Effects[(int)_before]), b = part(Effects[(int)Now]); return a + (b - a) * _blend; }

        public void Update(float dt, Action<SimEvent> emit)
        {
            _blend = MathF.Min(1, _blend + dt / Turn);
            _roar = MathF.Max(0, _roar - dt);
            if (_shifting && !Held && (_next -= dt) <= 0)
            {
                _next = _rng.Range(Every, Every + Spread);
                Sky to; do to = Pick(); while (to == Now); // toda virada muda o tempo de verdade
                _before = Now; Now = to; _blend = 0; emit(new SkyChange { To = to, Seconds = Turn });
            }
            if (Now != Sky.HeavyRain || _blend < 1 || (_bolt -= dt) > 0) return;
            _bolt = NextBolt(); _roar = Roar;
            emit(new Thunder { Angle = _rng.Range(0, Mathx.Pi * 2), Power = _rng.Range(0.5f, 1) });
        }

        /// <summary>Debaixo de teto. A altura do teto fica guardada por casa de 1 m.</summary>
        public bool Sheltered(Vec3 p)
        {
            long key = ((long)(int)MathF.Floor(p.X) << 32) ^ ((uint)(int)MathF.Floor(p.Z) & 0xffffffffL);
            key = key * 31 + (int)MathF.Floor(p.Y / 2.5f);
            if (!_roofs.TryGetValue(key, out float y)) _roofs[key] = y = _phys.Raycast(new Vec3(p.X, p.Y + 1, p.Z), Vec3.Up, Roof, G.Solid, out _) ? 1 : 0;
            return y > 0;
        }

        /// <summary>Fração do alcance de visão entre dois pontos: dentro de casa o tempo não atrapalha.</summary>
        public float Sight(Vec3 a, Vec3 b)
        {
            float k = Mix(e => e.Sight);
            return k >= 1 || (Sheltered(a) && Sheltered(b)) ? 1 : k;
        }

        /// <summary>Fração do alcance de um som: a chuva no telhado ainda encobre metade.</summary>
        public float Sound(Vec3 a, Vec3 b)
        {
            float k = Mix(e => e.Sound) * (_roar > 0 ? Cover : 1);
            return k < 1 && Sheltered(a) && Sheltered(b) ? (1 + k) / 2 : k;
        }

        /// <summary>Firmeza do pé: na chuva, metal e terra escorregam.</summary>
        public float Grip(Vec3 p, SurfaceKind on)
        {
            float k = on == SurfaceKind.Metal || on == SurfaceKind.Dirt ? Mix(e => e.Grip) : 1;
            return k >= 1 || Sheltered(p) ? 1 : k;
        }

        /// <summary>Neve no chão segura o passo, em qualquer tempo.</summary>
        public static float Pace(SurfaceKind on) => on == SurfaceKind.Snow ? 0.93f : 1;
    }
}
