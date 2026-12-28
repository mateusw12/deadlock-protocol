using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Um dos lados de qualquer modo por equipes: nome, cor e aparência. As regras de cada modo ficam fora daqui.</summary>
    public sealed class SquadDef
    {
        public SquadId Id; public string Name;
        /// <summary>"da Polícia", "pela Ferrugem".</summary>
        public string Of, By;
        /// <summary>Como reconhecer de longe.</summary>
        public string Look;
        /// <summary>Cor na interface, no minimapa e nos marcadores ("#rrggbb").</summary>
        public string Color;
        /// <summary>Cor da manga em primeira pessoa.</summary>
        public string Sleeve;
        /// <summary>Um por lugar no time; o jogador ocupa o primeiro do time dele.</summary>
        public IReadOnlyList<string> Names;
    }

    public static class Squads
    {
        public static readonly IReadOnlyList<SquadDef> All = new[]
        {
            new SquadDef
            {
                Id = SquadId.Police, Name = "Polícia", Of = "da Polícia", By = "pela Polícia", Color = "#6db4ff", Sleeve = "#23427c",
                Look = "Farda azul-marinho, capacete e colete com letreiro",
                Names = new[] { "Moura", "Siqueira", "Valença", "Prado", "Quintela", "Bastos", "Arruda", "Tavares", "Lacerda", "Fontes", "Brandão", "Sampaio", "Vilela", "Noronha", "Peçanha", "Goulart",
                    "Teles", "Barreto", "Queiroz", "Furtado", "Meireles", "Pacheco", "Rangel", "Aguiar", "Seixas", "Dutra", "Falcão", "Camargo", "Nogueira", "Bittencourt", "Paiva", "Rezende" },
            },
            new SquadDef
            {
                Id = SquadId.Rust, Name = "Ferrugem", Of = "da Ferrugem", By = "pela Ferrugem", Color = "#ff9440", Sleeve = "#cf5a1c",
                Look = "Roupa laranja, boné, gorro ou capuz, sem colete",
                Names = new[] { "Lastro", "Fagulha", "Bitola", "Manivela", "Dormente", "Apito", "Brita", "Vagonete", "Sucata", "Rebite", "Estopa", "Limalha", "Bigorna", "Parafuso", "Graxa", "Cascalho",
                    "Trilho", "Fornalha", "Alicate", "Engate", "Bobina", "Polia", "Martelo", "Arruela", "Caldeira", "Maçarico", "Talha", "Serrote", "Pistão", "Carvão", "Chaminé", "Esmeril" },
            },
        };
        public static readonly IReadOnlyList<SquadId> Ids = new[] { SquadId.Police, SquadId.Rust };
        public static SquadDef Get(SquadId id) => All[(int)id];
    }

    public static class SquadsRules
    {
        /// <summary>Os dois lados de uma partida, na ordem dos times da simulação: o do jogador e o rival.</summary>
        public static SquadDef[] SidesOf(SquadId mine) => new[] { Squads.Get(mine), Squads.Get(mine == SquadId.Police ? SquadId.Rust : SquadId.Police) };
        /// <summary>Todos os corpos de um time usam a roupa dele, seja qual for a função.</summary>
        public static string BodyOf(SquadId squad, EnemyKind kind) => Names.Of(squad) + "_" + Names.Of(kind);
    }
}
