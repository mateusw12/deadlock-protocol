using System;
using System.Collections.Generic;
using System.Linq;

namespace Deadlock.Core
{
    /// <summary>Acessório de arma. Os fatores multiplicam a ficha da arma; 1 não muda nada. Todo acessório ajuda em algo e cobra em outra coisa.</summary>
    public sealed class AttachmentDef
    {
        public AttachmentId Id; public AttachmentSlot Slot; public string Name, Description;
        /// <summary>Em moedas do perfil, uma vez só, para todas as armas em que cabe.</summary>
        public int Price;
        public float Damage = 1, Reach = 1, Recoil = 1, RecoilSide = 1, Spread = 1, HipSpread = 1, AimSpread = 1, AimTime = 1, Reload = 1, Capacity = 1, Mobility = 1, Flash = 1, Pierce = 1, Brace = 1;
        /// <summary>Até onde os bots ouvem o tiro, em metros; 0 não muda.</summary>
        public float Quiet;
        /// <summary>Ampliação nova: o FOV fica no máximo nisto. 0 não muda.</summary>
        public float Zoom;
        /// <summary>Parte da ampliação da mira de ferro que sobra.</summary>
        public float ZoomKeep = 1;
        /// <summary>Dano somado à coronhada.</summary>
        public float Butt;
    }

    public static class Attachments
    {
        /// <summary>Na ordem do enum e da tela.</summary>
        public static readonly IReadOnlyList<AttachmentDef> All = new[]
        {
            new AttachmentDef { Id = AttachmentId.Silencer, Slot = AttachmentSlot.Muzzle, Name = "Silenciador", Price = 1200, Quiet = 12, Flash = 0.05f, Reach = 0.85f, Description = "Só quem está perto ouve o tiro, e o clarão some. Perde alcance." },
            new AttachmentDef { Id = AttachmentId.Compensator, Slot = AttachmentSlot.Muzzle, Name = "Compensador", Price = 700, Recoil = 0.8f, Spread = 1.1f, Flash = 1.3f, Description = "A arma sobe menos. O primeiro tiro sai um pouco mais aberto e o clarão cresce." },
            new AttachmentDef { Id = AttachmentId.FlashHider, Slot = AttachmentSlot.Muzzle, Name = "Quebra-chamas", Price = 400, Flash = 0.25f, RecoilSide = 1.08f, Description = "O clarão quase some da frente da mira. A arma balança um pouco mais para os lados." },
            new AttachmentDef { Id = AttachmentId.LongBarrel, Slot = AttachmentSlot.Muzzle, Name = "Cano longo", Price = 900, Reach = 1.2f, Mobility = 0.97f, AimTime = 1.1f, Description = "Mantém a força mais longe. Pesa e demora mais a mirar." },
            new AttachmentDef { Id = AttachmentId.RedDot, Slot = AttachmentSlot.Sight, Name = "Ponto vermelho", Price = 300, AimTime = 0.9f, ZoomKeep = 0.5f, Description = "Mira limpa e rápida. Quase não aproxima." },
            new AttachmentDef { Id = AttachmentId.Holographic, Slot = AttachmentSlot.Sight, Name = "Holográfica", Price = 500, AimSpread = 0.92f, ZoomKeep = 0.8f, Description = "Mira firme com a visão aberta em volta. Aproxima um pouco menos que a mira de ferro." },
            new AttachmentDef { Id = AttachmentId.Scope2, Slot = AttachmentSlot.Sight, Name = "Luneta 2×", Price = 800, Zoom = 0.5f, AimSpread = 0.85f, AimTime = 1.12f, Description = "Alvo a média distância fica fácil. Demora mais a mirar." },
            new AttachmentDef { Id = AttachmentId.Scope4, Slot = AttachmentSlot.Sight, Name = "Luneta 4×", Price = 1400, Zoom = 0.3f, AimSpread = 0.7f, AimTime = 1.25f, Description = "Longa distância em fuzil comum. É a mais lenta para mirar e atrapalha de perto." },
            new AttachmentDef { Id = AttachmentId.VerticalGrip, Slot = AttachmentSlot.Under, Name = "Empunhadura vertical", Price = 600, Recoil = 0.88f, RecoilSide = 0.88f, AimTime = 1.08f, Description = "Segura o recuo em rajadas longas. Mirar fica mais lento." },
            new AttachmentDef { Id = AttachmentId.AngledGrip, Slot = AttachmentSlot.Under, Name = "Empunhadura angular", Price = 600, AimTime = 0.88f, Recoil = 1.06f, Description = "A mira sobe mais rápido. O recuo aumenta um pouco." },
            new AttachmentDef { Id = AttachmentId.Bipod, Slot = AttachmentSlot.Under, Name = "Bipé", Price = 900, Brace = 0.55f, Mobility = 0.95f, Description = "Agachado e parado, quase metade do recuo some. Pesa o tempo todo." },
            new AttachmentDef { Id = AttachmentId.Laser, Slot = AttachmentSlot.Side, Name = "Laser", Price = 700, HipSpread = 0.75f, AimTime = 1.1f, Description = "Tiro sem mirar sai mais fechado. Mirar fica mais lento." },
            new AttachmentDef { Id = AttachmentId.BigMag, Slot = AttachmentSlot.Magazine, Name = "Carregador estendido", Price = 1000, Capacity = 1.33f, Reload = 1.15f, Mobility = 0.98f, Description = "Um terço a mais de tiros. Recarrega mais devagar." },
            new AttachmentDef { Id = AttachmentId.FastMag, Slot = AttachmentSlot.Magazine, Name = "Carregador rápido", Price = 800, Reload = 0.8f, Capacity = 0.85f, Description = "Recarga curta. Leva menos tiros." },
            new AttachmentDef { Id = AttachmentId.PiercingMag, Slot = AttachmentSlot.Magazine, Name = "Munição perfurante", Price = 900, Pierce = 1.5f, Damage = 0.92f, Description = "Atravessa madeira e chapa mais grossas. Fere um pouco menos." },
            new AttachmentDef { Id = AttachmentId.LightStock, Slot = AttachmentSlot.Stock, Name = "Coronha leve", Price = 600, Mobility = 1.04f, Recoil = 1.1f, Description = "Anda e corre mais rápido. O recuo aumenta." },
            new AttachmentDef { Id = AttachmentId.HeavyStock, Slot = AttachmentSlot.Stock, Name = "Coronha pesada", Price = 600, Recoil = 0.9f, Butt = 10, Mobility = 0.97f, Description = "Firma o recuo e a coronhada dói mais. Pesa." },
        };
        /// <summary>None devolve nulo.</summary>
        public static AttachmentDef Get(AttachmentId id) => id == AttachmentId.None ? null : All[(int)id - 1];

        private const AttachmentId
            Quiet = AttachmentId.Silencer, Comp = AttachmentId.Compensator, Hider = AttachmentId.FlashHider, Long = AttachmentId.LongBarrel, Dot = AttachmentId.RedDot, Holo = AttachmentId.Holographic, X2 = AttachmentId.Scope2, X4 = AttachmentId.Scope4,
            Grip = AttachmentId.VerticalGrip, Angled = AttachmentId.AngledGrip, Bipod = AttachmentId.Bipod, Laser = AttachmentId.Laser, Big = AttachmentId.BigMag, Fast = AttachmentId.FastMag, Pierce = AttachmentId.PiercingMag, Light = AttachmentId.LightStock, Heavy = AttachmentId.HeavyStock;
        private static readonly AttachmentId[]
            None = new AttachmentId[0],
            Pistol = { Quiet, Comp, Hider, Long, Dot, Laser, Big, Fast, Pierce },
            Lever = { Dot, X2, Light, Heavy },
            // Mira de ferro: aceita as duas miras abertas, mas não luneta, que não é arma de longe.
            Grease = { Quiet, Comp, Hider, Long, Dot, Holo, Big, Fast, Pierce },
            Support = { Quiet, Comp, Hider, Long, Dot, Holo, Grip, Angled, Bipod, Laser, Big, Fast, Pierce, Light, Heavy },
            // O silenciador já é o cano.
            Silent = { Holo, Grip, Angled, Laser, Big, Fast, Pierce, Light, Heavy },
            // Submetralhadoras e os fuzis Korv-7 e Silte X2 já vêm com ponto vermelho: trocam pela holográfica, mas não levam luneta (pedido do dono).
            Smg = { Quiet, Comp, Hider, Long, Holo, Grip, Angled, Laser, Big, Fast, Pierce, Light, Heavy },
            Rifle = { Quiet, Comp, Hider, Long, Holo, Grip, Angled, Bipod, Laser, Big, Fast, Pierce, Light, Heavy },
            Battle = { Quiet, Comp, Hider, Long, Dot, Holo, X2, X4, Grip, Angled, Bipod, Laser, Big, Fast, Pierce, Light, Heavy },
            // Já vem com luneta própria.
            Scoped = { Quiet, Comp, Hider, Long, Grip, Angled, Bipod, Laser, Big, Fast, Pierce, Light, Heavy },
            Sniper = { Quiet, Comp, Hider, Long, Bipod, Big, Fast, Pierce, Light, Heavy },
            // Espingarda e metralhadora ficam com a mira delas.
            Shotgun = { Comp, Hider, Long, Grip, Angled, Laser, Light, Heavy },
            Drum = { Comp, Hider, Long, Grip, Angled, Laser, Big, Fast, Light, Heavy },
            Lmg = { Comp, Hider, Long, Bipod, Laser, Light, Heavy };

        /// <summary>O que cabe nesta arma, na ordem da tela.</summary>
        public static IReadOnlyList<AttachmentId> For(WeaponId weapon)
        {
            switch (weapon)
            {
                case WeaponId.Pistol: case WeaponId.Autopistol: case WeaponId.Magnum: return Pistol;
                case WeaponId.Revolver: return new[] { Dot };
                case WeaponId.Lever: return Lever;
                case WeaponId.Smg: case WeaponId.Pdw: return Smg;
                case WeaponId.Carbine: case WeaponId.Bullpup: return Rifle;
                case WeaponId.Battle: return Battle;
                case WeaponId.Scout: case WeaponId.Dmr: return Scoped;
                case WeaponId.Marksman: case WeaponId.Precision: return Sniper;
                case WeaponId.Shotgun: case WeaponId.Pump: return Shotgun;
                case WeaponId.Drum: return Drum;
                case WeaponId.Lmg: return Lmg;
                case WeaponId.Grease: return Grease;
                case WeaponId.Support: return Support;
                case WeaponId.Silent: return Silent;
                case WeaponId.Antimat: return new[] { Bipod };
                default: return None;
            }
        }
    }

    public static class AttachmentRules
    {
        /// <summary>Quantos cabem numa arma, um por encaixe.</summary>
        public const int Max = 3;

        /// <summary>Só o que cabe na arma, sem repetir encaixe e até o limite; vale o que veio primeiro.</summary>
        public static AttachmentId[] Clean(WeaponId weapon, IEnumerable<AttachmentId> kit)
        {
            var list = new List<AttachmentId>(Max); if (kit == null) return list.ToArray();
            var fits = Attachments.For(weapon);
            foreach (var id in kit) if (list.Count < Max && fits.Contains(id) && !list.Exists(o => Attachments.Get(o).Slot == Attachments.Get(id).Slot)) list.Add(id);
            return list.ToArray();
        }

        /// <summary>Ficha da arma com os acessórios. Sem nenhum, é a própria ficha.</summary>
        public static WeaponDef Fit(WeaponDef gun, IEnumerable<AttachmentId> kit)
        {
            var ids = Clean(gun.Id, kit); if (ids.Length == 0) return gun;
            var w = gun.Clone(); w.Kit = ids;
            foreach (var id in ids)
            {
                var a = Attachments.Get(id);
                w.Damage *= a.Damage; w.MinDamage *= a.Damage; w.Range *= a.Reach; w.RangeMax *= a.Reach; w.Recoil *= a.Recoil; w.RecoilSide *= a.RecoilSide;
                w.Spread *= a.Spread; w.HipSpread *= a.HipSpread; w.AimSpread *= a.AimSpread; w.AimTime *= a.AimTime; w.ReloadTime *= a.Reload; w.Mobility *= a.Mobility;
                w.Flash *= a.Flash; w.Pierce *= a.Pierce; w.Brace *= a.Brace; w.ButtBonus += a.Butt;
                w.Capacity = Math.Max(1, (int)MathF.Round(w.Capacity * a.Capacity));
                if (a.Quiet > 0) w.Quiet = a.Quiet;
                w.AimZoom = 1 - (1 - w.AimZoom) * a.ZoomKeep; if (a.Zoom > 0) w.AimZoom = MathF.Min(w.AimZoom, a.Zoom);
            }
            return w;
        }

        // ---- bots

        private static readonly AttachmentSlot[] Wish = { AttachmentSlot.Sight, AttachmentSlot.Muzzle, AttachmentSlot.Under, AttachmentSlot.Magazine, AttachmentSlot.Stock };

        /// <summary>O que um bot leva: nada no Fácil e mais um por nível. Depende só do lugar dele, sem sorteio, e repete a cada volta.</summary>
        public static AttachmentId[] BotKit(WeaponId weapon, BotSkill skill, int seat)
        {
            var kit = new List<AttachmentId>(); int count = Math.Min(Max, (int)skill);
            // Bot não apoia bipé.
            var fits = Attachments.For(weapon).Where(id => id != AttachmentId.Bipod).ToList();
            for (int i = 0; i < Wish.Length && kit.Count < count; i++)
            {
                var slot = Wish[(seat + i) % Wish.Length]; var options = fits.FindAll(id => Attachments.Get(id).Slot == slot);
                if (options.Count > 0) kit.Add(options[(seat / Wish.Length + seat) % options.Count]);
            }
            return kit.ToArray();
        }

        /// <summary>Ficha do bot com os acessórios. Ele atira por conta própria: recuo e dispersão viram erro de mira, e só isso, o dano, o peso e o barulho contam.</summary>
        public static EnemyDef Fit(EnemyDef bot, IEnumerable<AttachmentId> kit)
        {
            var gun = Weapons.Get(bot.Weapon); var w = Fit(gun, kit); if (w == gun && gun.Quiet == 0) return bot;
            var d = bot.Clone(); float steady = w.Recoil / gun.Recoil * (w.Spread / gun.Spread) * (w.AimSpread / gun.AimSpread), pace = w.Mobility / gun.Mobility;
            d.Kit = w.Kit; d.Quiet = w.Quiet; d.Flash = w.Flash; d.AimError *= MathF.Sqrt(steady); d.Damage *= w.Damage / gun.Damage; d.WalkSpeed *= pace; d.RunSpeed *= pace;
            return d;
        }
    }
}
