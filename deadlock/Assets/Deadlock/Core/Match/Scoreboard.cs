using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Uma pessoa na partida.</summary>
    public sealed class Crew { public readonly string Name; public readonly int Team; public Crew(string name, int team) { Name = name; Team = team; } }

    public sealed class Member
    {
        /// <summary>Posição na lista de participantes.</summary>
        public int Id;
        public int Team;
        /// <summary>Lugar dentro do time.</summary>
        public int Seat;
        public string Name;
        /// <summary>Pessoa; em rede, no aparelho de cada um, só ela mesma.</summary>
        public bool Human;
        /// <summary>Qual das pessoas, ou -1 para bot.</summary>
        public int Crew;
        public int Kills, Deaths;
    }

    public static class ScoreboardRules { public static readonly IReadOnlyList<Crew> Solo = new[] { new Crew("Você", 0) }; }

    /// <summary>Placar e relógio do mata-mata em times. Lógica pura.</summary>
    public sealed class Scoreboard
    {
        public readonly List<Member> Members = new List<Member>();
        /// <summary>Abates de cada time, menos os de fogo amigo.</summary>
        /// <summary>Em Cada um por si há uma posição por participante.</summary>
        public readonly int[] Score;
        /// <summary>Cada um por si: cada participante tem o seu número de time, igual ao lugar na lista.</summary>
        public readonly bool Solo;
        /// <summary>Roupa e cor de alguém; use isto em vez de Sides[m.Team].</summary>
        public SquadDef SideOf(Member m) => Sides[Solo ? m.Id % Sides.Length : m.Team];
        public bool Over;
        public float Left;
        /// <summary>Falso é sem limite de tempo; Left fica em 0.</summary>
        public readonly bool Timed;
        /// <summary>Abates que encerram; 0 é sem limite.</summary>
        public readonly int Limit;
        /// <summary>O time do jogador e o rival.</summary>
        public readonly SquadDef[] Sides;

        public Scoreboard(int perTeam, float left, SquadDef[] sides = null, IReadOnlyList<Crew> crew = null, Crew mine = null, int rivals = 0, int limit = 0)
        {
            Left = left; Timed = left > 0; Limit = limit; Score = new int[2]; Sides = sides ?? SquadsRules.SidesOf(SquadId.Police);
            crew ??= ScoreboardRules.Solo;
            for (int team = 0; team < 2; team++)
            {
                // As pessoas ocupam os primeiros lugares do time delas.
                int from = 0;
                for (int seat = 0; seat < (team == 0 || rivals == 0 ? perTeam : rivals); seat++)
                {
                    while (from < crew.Count && crew[from].Team != team) from++;
                    int at = from < crew.Count ? from++ : -1;
                    var who = at < 0 ? null : crew[at];
                    var names = Sides[team].Names;
                    Members.Add(new Member { Id = Members.Count, Team = team, Seat = seat, Name = who != null ? who.Name : names[seat % names.Count], Human = who != null && (mine == null || who == mine), Crew = at });
                }
            }
        }

        private Scoreboard(float left, int limit, int players)
        {
            Left = left; Timed = left > 0; Limit = limit; Score = new int[players]; Solo = true;
            Sides = SquadsRules.SidesOf(SquadId.Police);
        }

        /// <summary>Todos contra todos: a primeira pessoa é a de número 0; os bots alternam a roupa dos dois esquadrões.</summary>
        public static Scoreboard FreeForAll(int players, float left, int limit, IReadOnlyList<Crew> crew = null)
        {
            var b = new Scoreboard(left, limit, players);
            crew ??= ScoreboardRules.Solo;
            for (int i = 0; i < players; i++)
            {
                var who = i < crew.Count ? crew[i] : null;
                var names = b.Sides[i % 2].Names;
                b.Members.Add(new Member { Id = i, Team = i, Seat = i, Name = who != null ? who.Name : names[i / 2 % names.Count], Human = who != null, Crew = who != null ? i : -1 });
            }
            return b;
        }

        /// <summary>Adversário vale um ponto, aliado tira um; cair sozinho ou pela própria granada não muda o placar.</summary>
        public void Kill(int? by, int victim)
        {
            if (Over || victim < 0 || victim >= Members.Count) return;
            var v = Members[victim];
            var k = by.HasValue && by >= 0 && by < Members.Count ? Members[by.Value] : null;
            v.Deaths++;
            if (k == null || k == v) return;
            int n = k.Team == v.Team ? -1 : 1;
            k.Kills += n;
            Score[k.Team] += n;
            if (Limit > 0 && Score[k.Team] >= Limit) Over = true;
        }

        /// <summary>Pontos que não vêm de abate.</summary>
        public void Gain(int team, int points)
        {
            if (Over) return;
            Score[team] += points;
            if (Limit > 0 && Score[team] >= Limit) Over = true;
        }

        /// <summary>Verdadeiro no instante em que o tempo acaba.</summary>
        public bool Tick(float dt)
        {
            if (Over || !Timed) return false;
            Left = Math.Max(0, Left - dt);
            Over = Left == 0;
            return Over;
        }

        /// <summary>Time (em Cada um por si, participante) na frente, ou nulo se há empate no topo.</summary>
        public int? Winner
        {
            get
            {
                int best = 0; bool tie = false;
                for (int i = 1; i < Score.Length; i++)
                    if (Score[i] > Score[best]) { best = i; tie = false; }
                    else if (Score[i] == Score[best]) tie = true;
                return tie ? (int?)null : best;
            }
        }
        /// <summary>Time ordenado por abates e, no empate, por menos quedas.</summary>
        public List<Member> Ranking(int team) => Ranking().FindAll(m => m.Team == team);
        /// <summary>Todos os participantes, na mesma ordem.</summary>
        public List<Member> Ranking()
        {
            var list = new List<Member>(Members);
            list.Sort((a, b) => b.Kills != a.Kills ? b.Kills - a.Kills : a.Deaths != b.Deaths ? a.Deaths - b.Deaths : a.Id - b.Id);
            return list;
        }
    }
}
