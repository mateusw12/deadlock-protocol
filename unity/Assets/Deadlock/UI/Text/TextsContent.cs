using System.Collections.Generic;

namespace Deadlock.UI
{
    /// <summary>Conteúdo do jogo em inglês. Nome próprio de arma e lugar não se traduz.</summary>
    static class TextsContent
    {
        public static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "level.warehouse.name", "Galpão 12" }, { "level.warehouse.place", "Industrial district, 5:40 pm" },
            { "level.warehouse.brief", "The Hélix Consortium ships unregistered cargo from this warehouse. Cross the trailer yard, take the building, grab the manifest in sorting and leave through the north gate before the convoy returns." },
            { "level.warehouse.goal0", "Clear the trailer yard" }, { "level.warehouse.goal1", "Neutralise the warehouse guards" }, { "level.warehouse.goal2", "Grab the manifest in sorting" }, { "level.warehouse.goal3", "Hold off the reinforcements" }, { "level.warehouse.goal4", "Leave through the north gate" },
            { "level.station.name", "Estação Lameiro" }, { "level.station.place", "Line 3, out of service, 11:15 pm" },
            { "level.station.brief", "The cargo moves on beneath the city. Restore both power boards to open the tunnel floodgate, reach the train workshop and release the rear gate." },
            { "level.station.goal0", "Restore the power boards" }, { "level.station.goal1", "Break the siege" }, { "level.station.goal2", "Release the workshop gate" }, { "level.station.goal3", "Leave through the back of the workshop" },
            { "level.city.name", "Avenida do Relógio" }, { "level.city.place", "Central Vila Aurora, 11:05 am" },
            { "level.city.brief", "The district was evacuated and Hélix holds everything from the square to the crossing. Cross the square, go up the avenue, take the pale brick building, switch on the radio on the second floor and hold until extraction confirms." },
            { "level.city.goal0", "Take the clock square" }, { "level.city.goal1", "Switch on the second-floor radio" }, { "level.city.goal2", "Hold the building" }, { "level.city.goal3", "Get to extraction in the north plaza" },
            { "level.lab.name", "Complexo Ícaro" }, { "level.lab.place", "Hélix basement, 3:30 am" },
            { "level.lab.brief", "This is where the cargo becomes a weapon. Enter through the garage, pass the security room, shut down quarantine in the east wing and copy the data from the core." },
            { "level.lab.goal0", "Grant access in the security room" }, { "level.lab.goal1", "Shut down quarantine in the east wing" }, { "level.lab.goal2", "Connect to the core" }, { "level.lab.goal3", "Protect the data copy" }, { "level.lab.goal4", "Leave through the loading dock" },
            { "level.port.name", "Cais Morto" }, { "level.port.place", "Terminal 5, 6:55 pm" },
            { "level.port.brief", "The ship leaves at nightfall. Pass the gatehouse, take the storehouse, sabotage the crane, board and stop the engines, then bring down the elite guarding the pier. After that, the line ends." },
            { "level.port.goal0", "Take the terminal gatehouse" }, { "level.port.goal1", "Shut down the storehouse board" }, { "level.port.goal2", "Sabotage the crane" }, { "level.port.goal3", "Stop the ship's engines" }, { "level.port.goal4", "Bring down the elite detachment" }, { "level.port.goal5", "Board the launch at the pier" },

            { "weapon.pistol.kind", "Pistol" }, { "weapon.pistol.desc", "Yours from the start. Quick to draw and accurate when you space your shots." },
            { "weapon.smg.kind", "Submachine gun" }, { "weapon.smg.desc", "Very high rate of fire for clearing rooms. Loses power at a distance." },
            { "weapon.carbine.kind", "Carbine" }, { "weapon.carbine.desc", "A balance of control, damage and range. Works on any stop." },
            { "weapon.shotgun.kind", "Shotgun" }, { "weapon.shotgun.desc", "Nine pellets per shot. Settles meetings in corridors." },
            { "weapon.marksman.kind", "Sniper rifle" }, { "weapon.marksman.desc", "High-power scope. One shot to the head ends the conversation." },
            { "weapon.revolver.kind", "Revolver" }, { "weapon.revolver.desc", "Six heavy shots. Replaces the pistol for those who do not miss." },
            { "weapon.bullpup.kind", "Compact rifle" }, { "weapon.bullpup.desc", "Long barrel in a short body: fast to turn and steady in bursts." },
            { "weapon.drum.kind", "Automatic shotgun" }, { "weapon.drum.desc", "Sixteen-shell drum. Less force per shot, no pause between them." },
            { "weapon.dmr.kind", "Semi-automatic rifle" }, { "weapon.dmr.desc", "Short scope and fast shots at medium range without closing your view." },
            { "weapon.lmg.kind", "Light machine gun" }, { "weapon.lmg.desc", "Ninety-round box for holding a position. Heavy and slow to reload." },
            { "weapon.autopistol.kind", "Machine pistol" }, { "weapon.autopistol.desc", "Empties its magazine in a second. Saves you when the primary runs dry up close." },
            { "weapon.pdw.kind", "Personal defence" }, { "weapon.pdw.desc", "Fifty rounds in a top magazine. Reaches further than the Marimbondo and rarely needs a reload." },
            { "weapon.battle.kind", "Battle rifle" }, { "weapon.battle.desc", "Drops in two shots what the carbine drops in three. You pay for it in recoil." },
            { "weapon.scout.kind", "Short-range marksman rifle" }, { "weapon.scout.desc", "Automatic with a low-power scope. Short bursts that reach far." },
            { "weapon.lever.kind", "Lever-action rifle" }, { "weapon.lever.desc", "Eight strong shots, one at a time. Cheap and precise for those who pick their target." },
            { "weapon.rotary.kind", "Rotary machine gun" }, { "weapon.rotary.desc", "Six barrels and a hundred and fifty rounds. Slow to spin up, then nothing stands in front of it." },
            { "weapon.minigun.kind", "Heavy rotary gun" }, { "weapon.minigun.desc", "Hundred-round box and thick barrels. Hits harder than the Furacão, but it is heavy and takes longer to spin up." },
            { "weapon.pump.kind", "Pump shotgun" }, { "weapon.pump.desc", "One shot settles it up close. Pumps after each shot and reloads shell by shell, without locking you when you need to fire." },
            { "weapon.antimat.kind", "Anti-materiel rifle" }, { "weapon.antimat.desc", "Bolt-action .50 calibre. One body shot is enough, even against a light vest. Missing is expensive." },
            { "weapon.precision.kind", "Precision rifle" }, { "weapon.precision.desc", "Wooden semi-automatic with a medium scope. Two body shots, and the second comes quickly." },
            { "weapon.knife.kind", "Combat knife" }, { "weapon.knife.desc", "Always on your belt. Silent, and fatal when you stab from behind." },
            { "weapon.karambit.kind", "Claw blade" }, { "weapon.karambit.desc", "Faster cuts, crueller from behind, in exchange for getting closer." },

            { "grenade.frag.kind", "Explosive grenade" }, { "grenade.frag.desc", "Bounces, rolls and goes off in under two seconds. A wall stops the fragments; you do not." },
            { "grenade.smoke.kind", "Smoke grenade" }, { "grenade.smoke.desc", "Opens a four-metre cloud when it stops. Nobody sees through it, not them and not you." },
            { "grenade.flash.kind", "Flash grenade" }, { "grenade.flash.desc", "Blinds and stuns whoever is looking. Turn away before it lights up." },
            { "gear.vest.kind", "Police vest" }, { "gear.vest.desc", "Goes over your clothes and weighs nothing. Covers the torso; your head is still up to you." },
            { "gear.military.kind", "Military vest and helmet" }, { "gear.military.desc", "Rigid plates front and back and a ballistic helmet. Takes much more and slows you down a little." },
            { "gear.shield.kind", "Riot shield" }, { "gear.shield.desc", "Raised, it stops any shot that hits it. Takes a whole hand: only pistol, knife and grenades with it." },
            { "upgrade.reserve.name", "Extended belt" }, { "upgrade.reserve.desc", "More reserve ammunition for every weapon." }, { "upgrade.reserve.stat", "Reserve" },
            { "upgrade.armor.name", "Composite plates" }, { "upgrade.armor.desc", "Raises the protection you start each stop with." }, { "upgrade.armor.stat", "Protection" },
            { "upgrade.mobility.name", "Exo ankle braces" }, { "upgrade.mobility.desc", "Move faster standing, sprinting or crouched." }, { "upgrade.mobility.stat", "Speed" },
            { "upgrade.reload.name", "Precision gloves" }, { "upgrade.reload.desc", "Shortens the reload time of every weapon." }, { "upgrade.reload.stat", "Reload time" },
            { "upgrade.vitality.name", "Field injector" }, { "upgrade.vitality.desc", "Raises your maximum health." }, { "upgrade.vitality.stat", "Health" },
            { "upgrade.stability.name", "Stabiliser" }, { "upgrade.stability.desc", "Reduces recoil and built-up spread." }, { "upgrade.stability.stat", "Recoil" },
        };
    }
}
