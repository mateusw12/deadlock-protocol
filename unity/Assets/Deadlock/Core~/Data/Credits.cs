using System.Collections.Generic;

namespace Deadlock.Core
{
    public sealed class CreditItem { public readonly string Name, Note, Licence; public CreditItem(string name, string note, string licence) { Name = name; Note = note; Licence = licence; } }
    public sealed class CreditGroup { public readonly string Title; public readonly IReadOnlyList<CreditItem> Items; public CreditGroup(string title, params CreditItem[] items) { Title = title; Items = items; } }

    public static class Credits
    {
        public static readonly IReadOnlyList<CreditGroup> All = new[]
        {
            new CreditGroup("Feito para Deadlock Protocol",
                new CreditItem("Fases, regras e interface", "Código e mapas próprios", "Original"),
                new CreditItem("Equipamentos, granadas, mãos e adversários", "Modelados por script no Blender", "Original"),
                new CreditItem("Todos os sons", "Sintetizados por código próprio", "Original")),
            new CreditGroup("Poly Haven (polyhaven.com)",
                new CreditItem("Texturas PBR", "Concreto, tijolo, metal, asfalto, madeira e outras", "CC0 1.0"),
                new CreditItem("Objetos de cenário", "Caixas, barris, móveis, carro coberto e outros", "CC0 1.0"),
                new CreditItem("Céus HDRI", "Usados no céu e na luz ambiente", "CC0 1.0")),
            new CreditGroup("Programas",
                new CreditItem("Unity", "Motor do jogo", "Unity Terms of Service"),
                new CreditItem("Saira Condensed", "Omnibus-Type", "SIL OFL 1.1")),
        };
    }
}
