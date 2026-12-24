using System.Collections.Generic;

namespace Deadlock.UI
{
    /// <summary>Conteúdo do jogo em inglês. Nome próprio de arma e lugar não se traduz.</summary>
    static class TextsContent
    {
        public static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "level.warehouse.name", "Warehouse 12" }, { "level.warehouse.place", "Industrial district, 5:40 pm" },
            { "level.warehouse.desc", "A freight terminal between the railway and the offices. The warehouse splits the map in two: whoever holds the racks chooses the way in." },
            { "level.station.name", "Estação Lameiro" }, { "level.station.place", "Line 3, out of service, 11:15 pm" }, { "level.city.name", "Avenida do Relógio" }, { "level.city.place", "Central Vila Aurora, 11:05 am" }, { "level.lab.name", "Complexo Ícaro" }, { "level.lab.place", "Hélix basement, 3:30 am" }, { "level.port.name", "Cais Morto" }, { "level.port.place", "Terminal 5, 6:55 pm" },
        };
    }
}
