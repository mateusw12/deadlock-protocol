using System;
using System.Collections.Generic;
using System.Globalization;

namespace Deadlock.Core
{
    public sealed class LevelRecord { public float BestTime, BestAccuracy; }

    /// <summary>Progresso da campanha. Trate como imutável: a loja devolve sempre uma cópia.</summary>
    public sealed class SaveData
    {
        public int Version, Credits;
        public List<WeaponId> Weapons = new List<WeaponId>();
        /// <summary>None quando o escudo ocupa a mão ou nada foi comprado.</summary>
        public WeaponId Primary;
        /// <summary>Arma do segundo espaço; a pistola inicial é o padrão.</summary>
        public WeaponId Sidearm = WeaponId.Pistol;
        public WeaponId Melee = WeaponId.Knife;
        /// <summary>Granadas compradas e ainda não usadas.</summary>
        public GrenadeCounts Grenades = new GrenadeCounts();
        /// <summary>Coletes e escudo comprados, e o que está em uso. O escudo ocupa o lugar da arma principal.</summary>
        public List<GearId> Gear = new List<GearId>();
        public GearId Vest;
        public bool Shield;
        public UpgradeLevels Upgrades = new UpgradeLevels();
        /// <summary>Quantas fases foram concluídas em sequência (a próxima está desbloqueada).</summary>
        public int Completed;
        public Dictionary<int, LevelRecord> Records = new Dictionary<int, LevelRecord>();

        /// <summary>Arma escolhida em cada espaço.</summary>
        public WeaponId this[WeaponSlot slot]
        {
            get => slot == WeaponSlot.Primary ? Primary : slot == WeaponSlot.Sidearm ? Sidearm : Melee;
            set { if (slot == WeaponSlot.Primary) Primary = value; else if (slot == WeaponSlot.Sidearm) Sidearm = value; else Melee = value; }
        }

        public SaveData Clone()
        {
            var c = (SaveData)MemberwiseClone();
            c.Weapons = new List<WeaponId>(Weapons); c.Gear = new List<GearId>(Gear); c.Grenades = Grenades.Clone(); c.Upgrades = Upgrades.Clone(); c.Records = new Dictionary<int, LevelRecord>(Records);
            return c;
        }
    }

    public static class SaveRules
    {
        public const int SaveVersion = 6;
        private const string Key = "save";

        public static SaveData NewSave() => new SaveData { Version = SaveVersion, Credits = 900, Weapons = new List<WeaponId>(Weapons.Starting) };

        private static int Count(JsonObject d, string key, int max) => d.Number(key, out double v) ? (int)Math.Max(0, Math.Min(max, Math.Floor(v))) : 0;

        /// <summary>Lê qualquer versão conhecida e descarta valores inválidos em vez de falhar.</summary>
        public static SaveData ParseSave(string raw, int levelCount)
        {
            var save = NewSave();
            var d = Json.ParseObject(raw);
            if (d == null || !d.Number("version", out double version) || version > SaveVersion) return save;
            save.Credits = Count(d, "credits", 9_999_999);
            var weapons = d.List("weapons");
            if (weapons != null) foreach (object w in weapons) if (Names.TryParse(w as string, out WeaponId id) && !save.Weapons.Contains(id)) save.Weapons.Add(id);
            var upgrades = d.Obj("upgrades");
            if (upgrades != null) foreach (var u in Upgrades.All) save.Upgrades[u.Id] = Count(upgrades, Names.Of(u.Id), u.Costs.Length);
            // v1 guardava a lista de fases concluídas; v2 guarda só a contagem em sequência.
            var done = d.List("completed");
            if (done != null) while (done.Contains((double)save.Completed)) save.Completed++; else save.Completed = Count(d, "completed", levelCount);
            save.Completed = Math.Min(save.Completed, levelCount);
            WeaponId Owns(string key, WeaponSlot slot) => Names.TryParse(d.Text(key), out WeaponId id) && save.Weapons.Contains(id) && Weapons.Get(id).Slot == slot ? id : WeaponId.None;
            WeaponId Or(WeaponId id, WeaponId other) => id == WeaponId.None ? other : id;
            save.Primary = Owns("primary", WeaponSlot.Primary);
            // Saves até a v2 não tinham escolha de arma secundária.
            save.Sidearm = Or(Owns("sidearm", WeaponSlot.Sidearm), WeaponId.Pistol);
            // Saves até a v3 não tinham faca; ela entra em Weapons com o equipamento inicial.
            save.Melee = Or(Owns("melee", WeaponSlot.Melee), WeaponId.Knife);
            // Saves até a v4 não tinham granadas.
            var grenades = d.Obj("grenades");
            if (grenades != null) foreach (var g in Grenades.All) save.Grenades[g.Id] = Count(grenades, Names.Of(g.Id), g.Max);
            // Saves até a v5 não tinham coletes nem escudo.
            var gear = d.List("gear");
            if (gear != null) foreach (var g in Gears.All) if (gear.Contains(Names.Of(g.Id))) save.Gear.Add(g.Id);
            if (Names.TryParse(d.Text("vest"), out GearId vest) && GearRules.IsVest(vest) && save.Gear.Contains(vest)) save.Vest = vest;
            save.Shield = d.Is("shield") && save.Gear.Contains(GearId.Shield);
            if (save.Shield) save.Primary = WeaponId.None;
            var records = d.Obj("records");
            if (records != null)
                foreach (var kv in records)
                    if (kv.Value is JsonObject r && int.TryParse(kv.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int level) && r.Number("bestTime", out double time) && r.Number("bestAccuracy", out double accuracy))
                        save.Records[level] = new LevelRecord { BestTime = (float)time, BestAccuracy = (float)accuracy };
            return save;
        }

        public static string WriteSave(SaveData s)
        {
            var upgrades = new JsonObject();
            foreach (var u in Upgrades.All) if (s.Upgrades[u.Id] > 0) upgrades[Names.Of(u.Id)] = s.Upgrades[u.Id];
            var records = new JsonObject();
            foreach (var kv in s.Records) records[kv.Key.ToString(CultureInfo.InvariantCulture)] = new JsonObject { ["bestTime"] = kv.Value.BestTime, ["bestAccuracy"] = kv.Value.BestAccuracy };
            var grenades = new JsonObject();
            foreach (var g in Grenades.All) grenades[Names.Of(g.Id)] = s.Grenades[g.Id];
            return Json.Write(new JsonObject
            {
                ["version"] = s.Version, ["credits"] = s.Credits, ["weapons"] = s.Weapons.ConvertAll(w => Names.Of(w)), ["primary"] = Names.Of(s.Primary), ["sidearm"] = Names.Of(s.Sidearm), ["melee"] = Names.Of(s.Melee),
                ["grenades"] = grenades, ["gear"] = s.Gear.ConvertAll(g => Names.Of(g)), ["vest"] = Names.Of(s.Vest), ["shield"] = s.Shield, ["upgrades"] = upgrades, ["completed"] = s.Completed, ["records"] = records,
            });
        }

        public static SaveData LoadSave(ISaveStore store, int levelCount) => ParseSave(Storage.Read(store, Key), levelCount);
        /// <summary>Falso quando não foi possível gravar.</summary>
        public static bool StoreSave(ISaveStore store, SaveData s) => Storage.Write(store, Key, WriteSave(s));
    }
}
