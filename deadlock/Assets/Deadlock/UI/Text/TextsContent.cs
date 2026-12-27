using System.Collections.Generic;

namespace Deadlock.UI
{
    /// <summary>Conteúdo do jogo em inglês. Nome de arma é marca e não se traduz; mapa, sim.</summary>
    static class TextsContent
    {
        public static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "part.silencer.name", "Silencer" }, { "part.silencer.note", "Only those nearby hear the shot, and the flash disappears. Loses range." },
            { "part.compensator.name", "Compensator" }, { "part.compensator.note", "The gun climbs less. The first shot is a little wider and the flash grows." },
            { "part.flashHider.name", "Flash hider" }, { "part.flashHider.note", "The flash almost vanishes from your view. The gun sways a little more sideways." },
            { "part.longBarrel.name", "Long barrel" }, { "part.longBarrel.note", "Keeps its force further out. Heavier and slower to aim." },
            { "part.redDot.name", "Red dot" }, { "part.redDot.note", "Clean, quick sight. Barely zooms." },
            { "part.holographic.name", "Holographic" }, { "part.holographic.note", "Steady aim with an open view around it. Zooms a little less than iron sights." },
            { "part.scope2.name", "2× scope" }, { "part.scope2.note", "Mid-range targets become easy. Slower to aim." },
            { "part.scope4.name", "4× scope" }, { "part.scope4.note", "Long range on an ordinary rifle. The slowest to aim, and a hindrance up close." },
            { "part.verticalGrip.name", "Vertical grip" }, { "part.verticalGrip.note", "Holds recoil in long bursts. Slower to aim." },
            { "part.angledGrip.name", "Angled grip" }, { "part.angledGrip.note", "The sight comes up faster. Recoil grows a little." },
            { "part.bipod.name", "Bipod" }, { "part.bipod.note", "Crouched and still, almost half the recoil is gone. Its weight is always there." },
            { "part.laser.name", "Laser" }, { "part.laser.note", "Shots without aiming land closer together. Slower to aim." },
            { "part.bigMag.name", "Extended magazine" }, { "part.bigMag.note", "A third more rounds. Slower reload." },
            { "part.fastMag.name", "Quick magazine" }, { "part.fastMag.note", "Short reload. Holds fewer rounds." },
            { "part.piercingMag.name", "Piercing rounds" }, { "part.piercingMag.note", "Goes through thicker wood and sheet metal. Hurts a little less." },
            { "part.lightStock.name", "Light stock" }, { "part.lightStock.note", "Walk and run faster. Recoil grows." },
            { "part.heavyStock.name", "Heavy stock" }, { "part.heavyStock.note", "Steadies recoil and hits harder in melee. Heavy." },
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
