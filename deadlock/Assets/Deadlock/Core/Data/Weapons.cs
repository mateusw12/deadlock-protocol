using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    public sealed class MeleeAttack
    {
        /// <summary>Dano do golpe solto e dos encadeados sem pausa.</summary>
        public float Damage, Chained;
        /// <summary>Segundos entre golpes e do comando até a lâmina chegar.</summary>
        public float Interval, Windup;
        /// <summary>Alcance a partir dos olhos, em metros.</summary>
        public float Reach;
        /// <summary>Meia-abertura do golpe, em graus.</summary>
        public float Arc;
        /// <summary>Multiplicador ao acertar pelas costas.</summary>
        public float Back;
    }
    public sealed class MeleeDef { public MeleeAttack Slash, Stab; public MeleeAttack this[MeleeKind k] => k == MeleeKind.Slash ? Slash : Stab; }

    public sealed class WeaponDef
    {
        public WeaponId Id; public string Name, Kind; public WeaponSlot Slot; public WeaponWeight Weight; public string Description;
        /// <summary>Dano por projétil a curta distância.</summary>
        public float Damage;
        /// <summary>Projéteis por disparo (escopeta > 1).</summary>
        public int Pellets;
        /// <summary>Disparos por minuto.</summary>
        public float FireRate;
        public bool Automatic; public int Capacity;
        /// <summary>Munição de reserva no início de cada fase.</summary>
        public int Reserve;
        /// <summary>Segundos; com PerShell, por cartucho.</summary>
        public float ReloadTime;
        /// <summary>Recarrega um cartucho por vez, e um disparo interrompe.</summary>
        public bool PerShell;
        /// <summary>Dispersão base e máxima, em graus.</summary>
        public float Spread, SpreadMax, SpreadPerShot, SpreadRecovery;
        /// <summary>Multiplicador da dispersão ao mirar.</summary>
        public float AimSpread;
        /// <summary>Dano cheio até Range; cai linearmente até MinDamage em RangeMax.</summary>
        public float Range, RangeMax, MinDamage;
        public float Headshot;
        /// <summary>Recuo visual, em graus por disparo.</summary>
        public float Recoil, RecoilSide;
        /// <summary>FOV multiplicado ao mirar.</summary>
        public float AimZoom;
        public bool Scope;
        /// <summary>Segundos que os canos levam para girar antes do primeiro disparo; 0 é sem giro.</summary>
        public float SpinUp;
        /// <summary>Só facas: golpes no lugar de tiros.</summary>
        public MeleeDef Melee;
        /// <summary>Fator de velocidade de movimento com o item na mão.</summary>
        public float Mobility;
        /// <summary>Preço; 0 é o inicial.</summary>
        public int Cost;
        /// <summary>Fatores que só os acessórios mudam: dispersão sem mirar, tempo de mirar, clarão, espessura que a bala vence e recuo agachado e parado.</summary>
        public float HipSpread = 1, AimTime = 1, Flash = 1, Pierce = 1, Brace = 1;
        /// <summary>Até onde se ouve o tiro, em metros; 0 é a audição de cada um.</summary>
        public float Quiet;
        /// <summary>Dano somado à coronhada.</summary>
        public float ButtBonus;
        /// <summary>Acessórios já contados nesta ficha; nulo é nenhum.</summary>
        public AttachmentId[] Kit;
        public WeaponDef Clone() => (WeaponDef)MemberwiseClone();
    }

    public static class Weapons
    {
        /// <summary>Faca: campos de arma de fogo neutros, para compartilhar loja e troca de equipamento.</summary>
        private static WeaponDef Knife(WeaponId id, string name, string kind, string description, int cost, MeleeAttack slash, MeleeAttack stab) => new WeaponDef
        {
            Id = id, Name = name, Kind = kind, Description = description, Cost = cost, Melee = new MeleeDef { Slash = slash, Stab = stab },
            Slot = WeaponSlot.Melee, Weight = WeaponWeight.Light, Damage = slash.Damage, Pellets = 1, FireRate = MathF.Round(60 / slash.Interval), Automatic = true,
            AimSpread = 1, Range = slash.Reach, RangeMax = slash.Reach, MinDamage = slash.Damage, Headshot = 1, AimZoom = 1, Mobility = 1.12f,
        };

        /// <summary>Na ordem do original.</summary>
        public static readonly IReadOnlyList<WeaponDef> All = new[]
        {
            new WeaponDef
            {
                Id = WeaponId.Pistol, Name = "Vesk 9", Kind = "Pistola", Slot = WeaponSlot.Sidearm, Weight = WeaponWeight.Light,
                Description = "Sua desde o começo. Saque rápido e precisa em tiros espaçados.", Damage = 28, Pellets = 1, FireRate = 360, Capacity = 14, Reserve = 70,
                ReloadTime = 1.4f, Spread = 0.35f, SpreadMax = 3.2f, SpreadPerShot = 0.7f, SpreadRecovery = 6, AimSpread = 0.45f, Range = 18, RangeMax = 45,
                MinDamage = 14, Headshot = 2.2f, Recoil = 1.1f, RecoilSide = 0.35f, AimZoom = 0.84f, Mobility = 1.04f, Cost = 0,
            },
            new WeaponDef
            {
                Id = WeaponId.Smg, Name = "Tessin 4", Kind = "Submetralhadora", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Light,
                Description = "Cadência altíssima para limpar salas. Perde força à distância.", Damage = 19, Pellets = 1, FireRate = 900, Automatic = true,
                Capacity = 32, Reserve = 160, ReloadTime = 1.9f, Spread = 0.8f, SpreadMax = 4.2f, SpreadPerShot = 0.32f, SpreadRecovery = 8, AimSpread = 0.55f,
                Range = 14, RangeMax = 38, MinDamage = 9, Headshot = 1.7f, Recoil = 0.55f, RecoilSide = 0.4f, AimZoom = 0.8f, Mobility = 1.02f, Cost = 900,
            },
            new WeaponDef
            {
                Id = WeaponId.Carbine, Name = "Korv-7", Kind = "Carabina", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Equilíbrio entre controle, dano e alcance. Serve em qualquer fase.", Damage = 31, Pellets = 1, FireRate = 640, Automatic = true,
                Capacity = 30, Reserve = 120, ReloadTime = 2.2f, Spread = 0.4f, SpreadMax = 3.4f, SpreadPerShot = 0.36f, SpreadRecovery = 7, AimSpread = 0.35f,
                Range = 32, RangeMax = 80, MinDamage = 19, Headshot = 2, Recoil = 0.8f, RecoilSide = 0.42f, AimZoom = 0.72f, Mobility = 0.96f, Cost = 1800,
            },
            new WeaponDef
            {
                Id = WeaponId.Shotgun, Name = "Bastra 12", Kind = "Escopeta", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Nove projéteis por disparo. Decide encontros em corredores.", Damage = 15, Pellets = 9, FireRate = 85, Capacity = 7, Reserve = 35,
                ReloadTime = 2.6f, Spread = 3.1f, SpreadMax = 5, SpreadPerShot = 0.8f, SpreadRecovery = 4, AimSpread = 0.75f, Range = 9, RangeMax = 26, MinDamage = 4,
                Headshot = 1.4f, Recoil = 3.4f, RecoilSide = 0.6f, AimZoom = 0.86f, Mobility = 0.95f, Cost = 1500,
            },
            new WeaponDef
            {
                Id = WeaponId.Marksman, Name = "Halvor LR", Kind = "Precisão", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Heavy,
                Description = "Luneta de alta ampliação. Um tiro na cabeça encerra a conversa.", Damage = 95, Pellets = 1, FireRate = 52, Capacity = 6, Reserve = 30,
                ReloadTime = 2.9f, Spread = 2.4f, SpreadMax = 5, SpreadPerShot = 1.5f, SpreadRecovery = 4, AimSpread = 0.02f, Range = 90, RangeMax = 180,
                MinDamage = 80, Headshot = 2.5f, Recoil = 4.2f, RecoilSide = 0.7f, AimZoom = 0.24f, Scope = true, Mobility = 0.88f, Cost = 2600,
            },
            new WeaponDef
            {
                Id = WeaponId.Revolver, Name = "Tarn .6", Kind = "Revólver", Slot = WeaponSlot.Sidearm, Weight = WeaponWeight.Light,
                Description = "Seis tiros pesados. Substitui a pistola para quem não erra.", Damage = 62, Pellets = 1, FireRate = 170, Capacity = 6, Reserve = 36,
                ReloadTime = 2.3f, Spread = 0.45f, SpreadMax = 4.5f, SpreadPerShot = 1.6f, SpreadRecovery = 5, AimSpread = 0.3f, Range = 26, RangeMax = 60,
                MinDamage = 34, Headshot = 2.4f, Recoil = 3, RecoilSide = 0.6f, AimZoom = 0.8f, Mobility = 1.02f, Cost = 1200,
            },
            new WeaponDef
            {
                Id = WeaponId.Bullpup, Name = "Silte X2", Kind = "Fuzil compacto", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Cano longo em corpo curto: rápido de girar e firme em rajadas.", Damage = 25, Pellets = 1, FireRate = 780, Automatic = true,
                Capacity = 34, Reserve = 136, ReloadTime = 2.5f, Spread = 0.45f, SpreadMax = 3.2f, SpreadPerShot = 0.3f, SpreadRecovery = 8, AimSpread = 0.38f,
                Range = 28, RangeMax = 70, MinDamage = 15, Headshot = 1.9f, Recoil = 0.62f, RecoilSide = 0.32f, AimZoom = 0.74f, Mobility = 1, Cost = 2300,
            },
            new WeaponDef
            {
                Id = WeaponId.Drum, Name = "Molk 20", Kind = "Escopeta automática", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Heavy,
                Description = "Tambor de dezesseis cartuchos. Menos força por disparo, sem pausa entre eles.", Damage = 11, Pellets = 8, FireRate = 230,
                Automatic = true, Capacity = 16, Reserve = 64, ReloadTime = 3.2f, Spread = 3.6f, SpreadMax = 6.5f, SpreadPerShot = 0.9f, SpreadRecovery = 5,
                AimSpread = 0.8f, Range = 8, RangeMax = 24, MinDamage = 3, Headshot = 1.4f, Recoil = 2, RecoilSide = 0.8f, AimZoom = 0.86f, Mobility = 0.9f,
                Cost = 2700,
            },
            new WeaponDef
            {
                Id = WeaponId.Dmr, Name = "Lynge 5", Kind = "Rifle semiautomático", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Luneta curta e tiro rápido a média distância, sem fechar a visão.", Damage = 54, Pellets = 1, FireRate = 260, Capacity = 14,
                Reserve = 70, ReloadTime = 2.4f, Spread = 0.7f, SpreadMax = 3.6f, SpreadPerShot = 0.8f, SpreadRecovery = 5.5f, AimSpread = 0.08f, Range = 55,
                RangeMax = 120, MinDamage = 40, Headshot = 2.2f, Recoil = 1.7f, RecoilSide = 0.4f, AimZoom = 0.5f, Mobility = 0.93f, Cost = 3000,
            },
            new WeaponDef
            {
                Id = WeaponId.Lmg, Name = "Ordan 60", Kind = "Metralhadora leve", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Heavy,
                Description = "Caixa de noventa tiros para segurar uma posição. Pesada e lenta para recarregar.", Damage = 29, Pellets = 1, FireRate = 700,
                Automatic = true, Capacity = 90, Reserve = 270, ReloadTime = 4.6f, Spread = 0.9f, SpreadMax = 4.4f, SpreadPerShot = 0.2f, SpreadRecovery = 5,
                AimSpread = 0.5f, Range = 30, RangeMax = 85, MinDamage = 18, Headshot = 1.8f, Recoil = 0.85f, RecoilSide = 0.6f, AimZoom = 0.76f, Mobility = 0.8f,
                Cost = 3600,
            },
            new WeaponDef
            {
                Id = WeaponId.Autopistol, Name = "Wisp 18", Kind = "Pistola automática", Slot = WeaponSlot.Sidearm, Weight = WeaponWeight.Light,
                Description = "Esvazia o pente em um segundo. Salva quando a arma principal seca de perto.", Damage = 17, Pellets = 1, FireRate = 950,
                Automatic = true, Capacity = 18, Reserve = 108, ReloadTime = 1.6f, Spread = 0.9f, SpreadMax = 5, SpreadPerShot = 0.42f, SpreadRecovery = 7,
                AimSpread = 0.6f, Range = 10, RangeMax = 30, MinDamage = 8, Headshot = 1.7f, Recoil = 0.8f, RecoilSide = 0.55f, AimZoom = 0.84f, Mobility = 1.04f,
                Cost = 1000,
            },
            new WeaponDef
            {
                Id = WeaponId.Pdw, Name = "Nimbet 50", Kind = "Defesa pessoal", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Light,
                Description = "Cinquenta tiros no carregador de cima. Alcança mais que a Tessin 4 e quase não recarrega.", Damage = 18, Pellets = 1, FireRate = 850,
                Automatic = true, Capacity = 50, Reserve = 200, ReloadTime = 2.6f, Spread = 0.6f, SpreadMax = 3.6f, SpreadPerShot = 0.24f, SpreadRecovery = 8,
                AimSpread = 0.45f, Range = 20, RangeMax = 48, MinDamage = 11, Headshot = 1.8f, Recoil = 0.45f, RecoilSide = 0.3f, AimZoom = 0.78f, Mobility = 1.03f,
                Cost = 2000,
            },
            new WeaponDef
            {
                Id = WeaponId.Battle, Name = "Sucuri", Kind = "Fuzil pesado", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Derruba com dois tiros o que a carabina derruba com três. Cobra isso no recuo.", Damage = 41, Pellets = 1, FireRate = 510,
                Automatic = true, Capacity = 30, Reserve = 120, ReloadTime = 2.7f, Spread = 0.5f, SpreadMax = 4.6f, SpreadPerShot = 0.62f, SpreadRecovery = 5.5f,
                AimSpread = 0.35f, Range = 34, RangeMax = 90, MinDamage = 27, Headshot = 2, Recoil = 1.5f, RecoilSide = 0.7f, AimZoom = 0.74f, Mobility = 0.91f,
                Cost = 2900,
            },
            new WeaponDef
            {
                Id = WeaponId.Scout, Name = "Carcará", Kind = "Fuzil de precisão curta", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Automático com luneta de baixa ampliação. Rajadas curtas que chegam longe.", Damage = 32, Pellets = 1, FireRate = 560, Automatic = true,
                Capacity = 25, Reserve = 125, ReloadTime = 2.4f, Spread = 0.6f, SpreadMax = 3.4f, SpreadPerShot = 0.34f, SpreadRecovery = 7, AimSpread = 0.15f,
                Range = 48, RangeMax = 110, MinDamage = 24, Headshot = 2.1f, Recoil = 0.7f, RecoilSide = 0.3f, AimZoom = 0.5f, Mobility = 0.94f, Cost = 3300,
            },
            new WeaponDef
            {
                Id = WeaponId.Lever, Name = "Mandacaru", Kind = "Rifle de alavanca", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Oito tiros fortes, um por vez. Barata e certeira para quem escolhe o alvo.", Damage = 82, Pellets = 1, FireRate = 90, Capacity = 8,
                Reserve = 40, ReloadTime = 3.4f, Spread = 0.5f, SpreadMax = 4, SpreadPerShot = 1.4f, SpreadRecovery = 4.5f, AimSpread = 0.15f, Range = 26,
                RangeMax = 75, MinDamage = 46, Headshot = 2.3f, Recoil = 2.8f, RecoilSide = 0.5f, AimZoom = 0.72f, Mobility = 0.98f, Cost = 1600,
            },
            new WeaponDef
            {
                Id = WeaponId.Rotary, Name = "Vortiga 6", Kind = "Metralhadora rotativa", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Heavy,
                Description = "Seis canos e cento e cinquenta tiros. Demora a girar, depois nada fica de pé na frente dela.", Damage = 21, Pellets = 1,
                FireRate = 1200, Automatic = true, Capacity = 150, Reserve = 300, ReloadTime = 6, Spread = 1.5f, SpreadMax = 4, SpreadPerShot = 0.12f,
                SpreadRecovery = 5, AimSpread = 0.6f, Range = 24, RangeMax = 70, MinDamage = 12, Headshot = 1.5f, Recoil = 0.5f, RecoilSide = 0.5f, AimZoom = 0.85f,
                SpinUp = 0.6f, Mobility = 0.68f, Cost = 4300,
            },
            new WeaponDef
            {
                Id = WeaponId.Minigun, Name = "Kronvald 100", Kind = "Metralhadora giratória", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Heavy,
                Description = "Caixa de cem tiros e canos grossos. Bate mais forte que a Vortiga 6, mas pesa e demora mais a girar.", Damage = 32, Pellets = 1,
                FireRate = 900, Automatic = true, Capacity = 100, Reserve = 200, ReloadTime = 6.4f, Spread = 1.4f, SpreadMax = 4.4f, SpreadPerShot = 0.16f,
                SpreadRecovery = 5, AimSpread = 0.6f, Range = 30, RangeMax = 80, MinDamage = 19, Headshot = 1.5f, Recoil = 0.8f, RecoilSide = 0.7f, AimZoom = 0.85f,
                SpinUp = 0.9f, Mobility = 0.62f, Cost = 5200,
            },
            new WeaponDef
            {
                Id = WeaponId.Pump, Name = "Cascavel", Kind = "Escopeta de bombear", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Heavy,
                Description = "Um disparo resolve de perto. Bombeia a cada tiro e recarrega cartucho a cartucho, sem travar quem precisa atirar.", Damage = 22,
                Pellets = 9, FireRate = 68, Capacity = 8, Reserve = 32, ReloadTime = 0.55f, PerShell = true, Spread = 2.9f, SpreadMax = 5, SpreadPerShot = 0.9f,
                SpreadRecovery = 4, AimSpread = 0.75f, Range = 10, RangeMax = 28, MinDamage = 5, Headshot = 1.4f, Recoil = 4.2f, RecoilSide = 0.7f, AimZoom = 0.86f,
                Mobility = 0.9f, Cost = 2200,
            },
            new WeaponDef
            {
                Id = WeaponId.Antimat, Name = "Harpia", Kind = "Fuzil antimaterial", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Heavy,
                Description = "Calibre .50 de ferrolho. Um tiro no corpo basta, mesmo contra colete leve. Errar custa caro.", Damage = 160, Pellets = 1, FireRate = 36,
                Capacity = 5, Reserve = 20, ReloadTime = 3.8f, Spread = 3.2f, SpreadMax = 6, SpreadPerShot = 2, SpreadRecovery = 3.5f, AimSpread = 0.012f, Range = 120,
                RangeMax = 240, MinDamage = 140, Headshot = 2, Recoil = 6, RecoilSide = 0.9f, AimZoom = 0.18f, Scope = true, Mobility = 0.74f, Cost = 4500,
            },
            new WeaponDef
            {
                Id = WeaponId.Precision, Name = "Ilder 10", Kind = "Rifle de precisão", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Semiautomático de madeira com luneta média. Dois tiros no corpo, e o segundo não demora.", Damage = 72, Pellets = 1, FireRate = 150,
                Capacity = 10, Reserve = 50, ReloadTime = 2.7f, Spread = 1.6f, SpreadMax = 4.4f, SpreadPerShot = 1.1f, SpreadRecovery = 4.8f, AimSpread = 0.035f,
                Range = 75, RangeMax = 160, MinDamage = 58, Headshot = 2.3f, Recoil = 2.5f, RecoilSide = 0.5f, AimZoom = 0.34f, Scope = true, Mobility = 0.92f,
                Cost = 3400,
            },
            Knife(WeaponId.Knife, "Slivr", "Faca de combate", "Sempre no cinto. Silenciosa, e fatal na estocada pelas costas.", 0,
                new MeleeAttack { Damage = 40, Chained = 25, Interval = 0.4f, Windup = 0.07f, Reach = 1.9f, Arc = 22, Back = 2 },
                new MeleeAttack { Damage = 65, Chained = 65, Interval = 1, Windup = 0.12f, Reach = 1.55f, Arc = 14, Back = 3.4f }),
            Knife(WeaponId.Karambit, "Talu", "Lâmina em garra", "Cortes mais rápidos e cruéis pelas costas, em troca de chegar mais perto.", 1300,
                new MeleeAttack { Damage = 36, Chained = 24, Interval = 0.32f, Windup = 0.06f, Reach = 1.6f, Arc = 24, Back = 2.8f },
                new MeleeAttack { Damage = 62, Chained = 62, Interval = 1, Windup = 0.12f, Reach = 1.45f, Arc = 14, Back = 3.6f }),
            new WeaponDef
            {
                Id = WeaponId.Magnum, Name = "Varn .45", Kind = "Pistola pesada", Slot = WeaponSlot.Sidearm, Weight = WeaponWeight.Light,
                Description = "Nove tiros de calibre grosso. Bate mais que a Vesk 9 e atira mais rápido que a Tarn .6.", Damage = 40, Pellets = 1, FireRate = 270,
                Capacity = 9, Reserve = 45, ReloadTime = 1.7f, Spread = 0.4f, SpreadMax = 4, SpreadPerShot = 1.1f, SpreadRecovery = 5.5f, AimSpread = 0.4f, Range = 22,
                RangeMax = 52, MinDamage = 22, Headshot = 2.3f, Recoil = 2, RecoilSide = 0.45f, AimZoom = 0.82f, Mobility = 1.03f, Cost = 800,
            },
            new WeaponDef
            {
                Id = WeaponId.Grease, Name = "Lodek 9", Kind = "Submetralhadora", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Light,
                Description = "Lenta e barata. Bate forte e quase não sai do lugar.", Damage = 26, Pellets = 1, FireRate = 560, Automatic = true,
                Capacity = 25, Reserve = 125, ReloadTime = 2.1f, Spread = 0.7f, SpreadMax = 3.4f, SpreadPerShot = 0.26f, SpreadRecovery = 8, AimSpread = 0.5f,
                Range = 16, RangeMax = 42, MinDamage = 13, Headshot = 1.7f, Recoil = 0.45f, RecoilSide = 0.25f, AimZoom = 0.8f, Mobility = 1, Cost = 1300,
            },
            new WeaponDef
            {
                Id = WeaponId.Sawnoff, Name = "Bacamarte", Kind = "Cano duplo serrado", Slot = WeaponSlot.Sidearm, Weight = WeaponWeight.Medium,
                Description = "Dois cartuchos no lugar da pistola. Encostado resolve; de longe, só assusta.", Damage = 12, Pellets = 10, FireRate = 200, Capacity = 2,
                Reserve = 18, ReloadTime = 2.2f, Spread = 4.2f, SpreadMax = 6.5f, SpreadPerShot = 1, SpreadRecovery = 4, AimSpread = 0.85f, Range = 6, RangeMax = 18,
                MinDamage = 2, Headshot = 1.3f, Recoil = 5, RecoilSide = 0.9f, AimZoom = 0.88f, Mobility = 1.02f, Cost = 1100,
            },
            new WeaponDef
            {
                Id = WeaponId.Support, Name = "Hadrek 45", Kind = "Fuzil de apoio", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Medium,
                Description = "Quarenta e cinco tiros em carregador comum. Segura a posição sem o peso da Ordan 60.", Damage = 28, Pellets = 1, FireRate = 620,
                Automatic = true, Capacity = 45, Reserve = 180, ReloadTime = 3.2f, Spread = 0.6f, SpreadMax = 3.8f, SpreadPerShot = 0.26f, SpreadRecovery = 6,
                AimSpread = 0.42f, Range = 32, RangeMax = 85, MinDamage = 18, Headshot = 1.9f, Recoil = 0.75f, RecoilSide = 0.5f, AimZoom = 0.75f, Mobility = 0.88f,
                Cost = 3000,
            },
            new WeaponDef
            {
                Id = WeaponId.Silent, Name = "Coral", Kind = "Submetralhadora silenciada", Slot = WeaponSlot.Primary, Weight = WeaponWeight.Light,
                Description = "O silenciador é parte do cano. Só se ouve de perto, quase não tem clarão e o tiro não aparece no mapa.", Damage = 23, Pellets = 1,
                FireRate = 650, Automatic = true, Capacity = 30, Reserve = 120, ReloadTime = 2.1f, Spread = 0.6f, SpreadMax = 3.4f, SpreadPerShot = 0.28f,
                SpreadRecovery = 8, AimSpread = 0.45f, Range = 15, RangeMax = 40, MinDamage = 12, Headshot = 1.8f, Recoil = 0.5f, RecoilSide = 0.3f, AimZoom = 0.78f,
                Quiet = 12, Flash = 0.05f, Mobility = 1.01f, Cost = 1700,
            },
            Knife(WeaponId.Machete, "Terçado", "Facão", "Corta mais fundo e de mais longe, com um golpe mais demorado.", 1100,
                new MeleeAttack { Damage = 55, Chained = 40, Interval = 0.62f, Windup = 0.13f, Reach = 2.2f, Arc = 26, Back = 1.9f },
                new MeleeAttack { Damage = 75, Chained = 75, Interval = 1.25f, Windup = 0.2f, Reach = 2, Arc = 12, Back = 2.8f }),
        };

        private static readonly WeaponDef[] ById = Index();
        private static WeaponDef[] Index() { var a = new WeaponDef[All.Count + 1]; foreach (var w in All) a[(int)w.Id] = w; return a; }
        /// <summary>None não tem ficha e devolve nulo.</summary>
        public static WeaponDef Get(WeaponId id) => ById[(int)id];

        /// <summary>Ordem da loja: por espaço e preço.</summary>
        public static readonly IReadOnlyList<WeaponDef> List = Shop();
        private static WeaponDef[] Shop()
        {
            var list = new List<WeaponDef>(All);
            // Desempate pela posição original: List.Sort não é estável.
            list.Sort((a, b) => Order(a.Slot) != Order(b.Slot) ? Order(a.Slot) - Order(b.Slot) : a.Cost != b.Cost ? a.Cost - b.Cost : (int)a.Id - (int)b.Id);
            return list.ToArray();
        }
        private static int Order(WeaponSlot s) => s == WeaponSlot.Sidearm ? 0 : s == WeaponSlot.Primary ? 1 : 2;

        public static readonly IReadOnlyList<WeaponId> Starting = new[] { WeaponId.Pistol, WeaponId.Knife };
        public static string WeightLabel(WeaponWeight w) => w == WeaponWeight.Light ? "Leve" : w == WeaponWeight.Medium ? "Média" : "Pesada";
    }
}
