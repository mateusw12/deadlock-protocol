using System.Collections.Generic;

namespace Deadlock.UI
{
    /// <summary>Conteúdo do jogo em inglês. Nome de arma é marca e não se traduz; mapa, sim.</summary>
    static class TextsContent
    {
        public static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "level.warehouse.name", "Warehouse 12" }, { "level.warehouse.place", "Industrial district, 5:40 pm" },
            { "level.warehouse.desc", "A freight terminal between the railway and the offices. The warehouse splits the map in two: whoever holds the racks chooses the way in." },
            { "level.station.desc", "The cargo moves on beneath the city. Restore both power boards to open the tunnel gate, reach the train workshop and unlock the rear gate." },
            { "level.city.desc", "The district was evacuated and Hélix holds everything from the square to the crossing. Cross the square, go up the avenue, take the pale brick building, trigger the radio on the second floor and hold until extraction confirms." },
            { "level.lab.desc", "This is where the cargo becomes a weapon. Enter through the garage, pass the security room, shut down the quarantine in the east wing and copy the core data." },
            { "level.port.desc", "The ship leaves at dusk. Pass the gatehouse, take the warehouse, sabotage the crane, board to stop the engines and bring down the elite guarding the pier." },
            { "level.station.name", "Lameiro Station" }, { "level.station.place", "Line 3, out of service, 11:15 pm" }, { "level.city.name", "Clock Avenue" }, { "level.city.place", "Downtown Vila Aurora, 11:05 am" }, { "level.lab.name", "Icarus Complex" }, { "level.lab.place", "Hélix basement, 3:30 am" }, { "level.port.name", "Dead Quay" }, { "level.port.place", "Terminal 5, 6:55 pm" },
        };
    }
}
