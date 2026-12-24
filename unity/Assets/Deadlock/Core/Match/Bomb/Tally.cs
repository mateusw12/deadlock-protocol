using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Uma rodada encerrada: quem venceu, de que lado e como.</summary>
    public readonly struct RoundLog { public readonly int Winner; public readonly Side Side; public readonly EndReason Reason; public RoundLog(int winner, Side side, EndReason reason) { Winner = winner; Side = side; Reason = reason; } }
    public sealed class Marks { public int Kills, Deaths, Plants, Defuses, Heads, Survived; }
    /// <summary>Na ordem em que a tela mostra.</summary>
    public enum FeatKind { Defuse, Plant, Kill, Ally }
    public readonly struct Gain { public readonly FeatKind What; public readonly int Times, Total; public Gain(FeatKind what, int times, int total) { What = what; Times = times; Total = total; } }

    /// <summary>Conta o que o placar mostra. Não decide nada da partida.</summary>
    public sealed class Tally
    {
        private struct Prize { public int Id; public FeatKind What; public int Value; }

        public readonly List<RoundLog> Rounds = new List<RoundLog>();
        public readonly Marks[] Marks;
        private readonly int _mine;
        /// <summary>Prêmios de cada um nesta rodada, fora o do resultado.</summary>
        private readonly List<Prize> _earned = new List<Prize>();
        /// <summary>Quem desarmou ou plantou nesta rodada.</summary>
        public int? Hero;

        public Tally(int mine = BombRules.PerTeam, int rivals = BombRules.PerTeam)
        {
            _mine = mine;
            Marks = new Marks[mine + rivals];
            for (int i = 0; i < Marks.Length; i++) Marks[i] = new Marks();
        }

        /// <summary>Chamar antes de avisar a regra: vale a fase em que a queda aconteceu.</summary>
        public void Kill(int? by, int victim, bool head, BombMatch rules)
        {
            if (victim >= 0 && victim < Marks.Length) Marks[victim].Deaths++;
            if (!by.HasValue || by < 0 || by >= Marks.Length || by == victim) return;
            int k = by.Value;
            bool ally = rules.Members[k].Team == rules.Members[victim].Team, paid = rules.Phase == Phase.Live || rules.Phase == Phase.Planted;
            Marks[k].Kills += ally ? -1 : 1;
            if (head && !ally) Marks[k].Heads++;
            if (paid) Earn(k, ally ? FeatKind.Ally : FeatKind.Kill, ally ? -BombRules.AllyFine : BombRules.KillPrize);
        }

        /// <summary>Recebe os avisos da partida; os que não são da bomba não fazem nada.</summary>
        public void On(SimEvent e, BombMatch rules)
        {
            switch (e)
            {
                case BombRound _: _earned.Clear(); Hero = null; break;
                case BombPlanted p: Marks[p.By].Plants++; Hero = p.By; Earn(p.By, FeatKind.Plant, BombRules.PlantPrize); break;
                case BombDefused d: Marks[d.By].Defuses++; Hero = d.By; Earn(d.By, FeatKind.Defuse, BombRules.DefusePrize); break;
                case BombRoundEnd r:
                    Rounds.Add(new RoundLog(r.Winner, r.Side, r.Reason));
                    foreach (var m in rules.Members) if (m.Alive) Marks[m.Id].Survived++;
                    break;
            }
        }
        private void Earn(int id, FeatKind what, int value) => _earned.Add(new Prize { Id = id, What = what, Value = value });

        /// <summary>Quantas vezes e quanto rendeu cada feito de alguém na rodada.</summary>
        public List<Gain> Gains(int id)
        {
            var list = new List<Gain>();
            for (var what = FeatKind.Defuse; what <= FeatKind.Ally; what++)
            {
                int times = 0, total = 0;
                foreach (var e in _earned) if (e.Id == id && e.What == what) { times++; total += e.Value; }
                if (times > 0) list.Add(new Gain(what, times, total));
            }
            return list;
        }

        /// <summary>Mais abates primeiro; no empate, menos quedas.</summary>
        public List<int> Ranking(int team)
        {
            var ids = new List<int>();
            for (int id = 0; id < Marks.Length; id++) if ((id < _mine ? 0 : 1) == team) ids.Add(id);
            ids.Sort((a, b) => Marks[b].Kills != Marks[a].Kills ? Marks[b].Kills - Marks[a].Kills : Marks[a].Deaths != Marks[b].Deaths ? Marks[a].Deaths - Marks[b].Deaths : a - b);
            return ids;
        }
    }

    public static class TallyRules
    {
        /// <summary>Nome de um participante: muda com o lado, junto com a roupa.</summary>
        public static string NameOf(int id, BombMatch rules, int? human) => id == human ? "Você" : Squads.Get(rules.Squads[rules.Members[id].Team]).Names[rules.SeatOf(id)];
    }
}
