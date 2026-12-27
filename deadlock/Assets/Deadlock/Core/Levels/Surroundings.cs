using System;
using System.Collections.Generic;
using System.Linq;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    public static class SurroundingsRules
    {
        public const double REACH = 390d;
        public const double RIDGE = 330d;
        /// <summary>Altura do morro no horizonte em cada direção.</summary>
        public static double Ridge(double a, double h) => h * (0.62 + 0.2 * Math.Sin(a * 3d + 1.1) + 0.12 * Math.Sin(a * 7d + 0.4) + 0.06 * Math.Sin(a * 17d));

        /// <summary>Galpão 12: distrito industrial com estrada na frente do portão.</summary>
        private static Yard WarehouseYard()
        {
            var y = new Yard(1201, 0x6d6a55, -0.06, 0.1, 210d, new Hills { Tint = 0x59624c, H = 34d }, new[] { new Rect { X0 = -68d, Z0 = -50d, X1 = 68d, Z1 = 70d } });
            y.Grid(new GridOpts { X = -52d, Z = 88d, W = 84d, D = 58d, Road = 12d, Reach = 290d }, (r, dist) =>
            {
                double w = r.X1 - r.X0;
                double d = r.Z1 - r.Z0;
                double k = y.Rnd();
                if (w < 9d || d < 9d) { y.Shed(r, y.Rnd(4d, 5.5)); return; }
                if (k < 0.62) y.Shed(new Rect { X0 = r.X0 + 1.5, Z0 = r.Z0 + 1d, X1 = r.X1 - 1.5, Z1 = r.Z1 - 1d }, y.Rnd(7d, 12d));
                else
                    if (k < 0.78) y.Block(new Rect { X0 = r.X0 + 2d, Z0 = r.Z0 + 1d, X1 = r.X1 - 3d, Z1 = r.Z1 - 2d }, 2d + Math.Floor(y.Rnd(0d, 3d)), "office");
                    else
                        if (k < 0.9 && dist < 220d)
                        {
                            for (double i = 0d; i < 6d; i++) y.Stack(r.X0 + 3d + (i % 3d) * 7.4, r.Z0 + 4d + Math.Floor(i / 3d) * 5d, 1d + Math.Floor(y.Rnd(0d, 3d)), false);
                            y.Tree(r.X1 - 3d, r.Z1 - 3d);
                        }
                        else { y.Silo((r.X0 + r.X1) / 2d - 5d, (r.Z0 + r.Z1) / 2d, 8d, y.Rnd(12d, 18d)); y.Silo((r.X0 + r.X1) / 2d + 5d, (r.Z0 + r.Z1) / 2d, 8d, y.Rnd(12d, 18d)); }
            }, 27d);
            y.Chimney(-30d, 118d, 34d);
            y.Chimney(66d, 104d, 28d, 0xb0aca2);
            y.Chimney(-92d, 40d, 38d);
            y.Chimney(118d, -20d, 32d, 0xb0aca2);
            y.Tank(56d, 74d, 17d);
            y.Tank(-84d, 22d, 15d);
            y.Gain = 0.52;
            // Renque de árvores e postes de luz junto às cercas.
            for (double z = -46d; z < 68d; z += 7.4) { y.Tree(-70.6 + y.Rnd(-0.6, 0.6), z, y.Rnd(5d, 8.5)); y.Tree(71d + y.Rnd(-0.6, 0.6), z + 2d, y.Rnd(5d, 8.5)); }
            for (double x = -64d; x < 66d; x += 9.6) y.Tree(x, 73.4, y.Rnd(4.5, 6.5));
            for (double x = -120d; x < 140d; x += 30d)
            {
                y.Add("box", "plain", x, 0d, 96.4, 0.3, 11d, 0.3, 0x6e5c48);
                y.Add("box", "plain", x, 9.8, 96.4, 0.14, 0.14, 2.6, 0x6e5c48);
                foreach (var k in new[] { -1.1, 0d, 1.1 }) y.Add("box", "plain", x + 15d, 9.75, 96.4 + k, 30d, 0.035, 0.035, 0x202224);
            }
            return y;
        }

        /// <summary>Avenida do Relógio: o resto do centro, com sobrados, prédios e torres ao fundo.</summary>
        private static Yard CityBlocks()
        {
            var y = new Yard(3703, 0x77756a, -0.34, 0.03, 230d, new Hills { Tint = 0x5f7260, H = 46d }, new[] { new Rect { X0 = -26d, Z0 = -56d, X1 = 28d, Z1 = -30d }, new Rect { X0 = -14d, Z0 = -62d, X1 = 14d, Z1 = -56d }, new Rect { X0 = -42d, Z0 = -30d, X1 = 44d, Z1 = 40d }, new Rect { X0 = 26d, Z0 = -40d, X1 = 44d, Z1 = -30d }, new Rect { X0 = -52d, Z0 = -10d, X1 = -42d, Z1 = 8d }, new Rect { X0 = 44d, Z0 = -10d, X1 = 56d, Z1 = 8d }, new Rect { X0 = -44d, Z0 = 29d, X1 = 44d, Z1 = 54d }, new Rect { X0 = -54d, Z0 = 53d, X1 = 54d, Z1 = 108d }, new Rect { X0 = -38d, Z0 = 106d, X1 = 38d, Z1 = 122d } });
            y.Grid(new GridOpts { X = 0d, Z = -1d, W = 46d, D = 40d, Road = 10d, Reach = 300d }, (r, dist) =>
            {
                double k = y.Rnd();
                var far = dist > 130d;
                if (far && k < 0.3) y.Block(new Rect { X0 = r.X0 + 1d, Z0 = r.Z0 + 1d, X1 = r.X1 - 1d, Z1 = r.Z1 - 1d }, 9d + Math.Floor(y.Rnd(0d, 10d)), y.Rnd() < 0.5 ? "office" : "homes");
                else
                    if (k < 0.72) y.Block(r, 3d + Math.Floor(y.Rnd(0d, 4d)));
                    else
                        if (k < 0.94) y.House(new Rect { X0 = r.X0 + 0.6, Z0 = r.Z0, X1 = r.X1 - 0.6, Z1 = r.Z1 - 1d }, 2d + Math.Floor(y.Rnd(0d, 2d)));
                        else for (double i = 0d; i < 4d; i++) y.Tree(r.X0 + 2.5 + (i % 2d) * (r.X1 - r.X0 - 5d), r.Z0 + 2.5 + Math.Floor(i / 2d) * (r.Z1 - r.Z0 - 5d));
            }, 14d);
            // Torre da matriz e prédio de rádio, que se reconhecem de longe.
            y.Add("box", "plain", -78d, 0d, 20d, 8d, 26d, 8d, 0xd9cfb8);
            y.Add("gable", "plain", -78d, 26d, 20d, 8.6, 7d, 8.6, 0x7c4a3a);
            y.Add("box", "plain", -78d, 33d, 20d, 0.2, 3d, 0.2, 0x3a3d3f);
            y.Block(new Rect { X0 = 84d, Z0 = 30d, X1 = 104d, Z1 = 50d }, 17d, "office", 0x8f9aa2);
            y.Add("box", "plain", 94d, 55d, 40d, 0.6, 22d, 0.6, 0xb04a38);
            return y;
        }

        /// <summary>Cais Morto: retroporto, cidade atrás e a outra margem do canal.</summary>
        private static Yard PortLand()
        {
            var y = new Yard(7105, 0x5d5a50, -0.06, 0.3, 260d, new Hills { Tint = 0x55605c, H = 40d }, new[] { new Rect { X0 = -60d, Z0 = -43d, X1 = 45d, Z1 = 99d } });
            y.Shore = -28.9;
            y.Grid(new GridOpts { X = 58d, Z = -56d, W = 72d, D = 50d, Road = 12d, Reach = 330d }, (r, dist) =>
            {
                double k = y.Rnd();
                double w = r.X1 - r.X0;
                double d = r.Z1 - r.Z0;
                if (w < 8d || d < 8d) { y.Block(r, 2d, "office"); return; }
                if (dist > 190d && k < 0.45) y.Block(new Rect { X0 = r.X0 + 2d, Z0 = r.Z0 + 1d, X1 = r.X1 - 2d, Z1 = r.Z1 - 1d }, 6d + Math.Floor(y.Rnd(0d, 11d)), y.Rnd() < 0.4 ? "office" : "homes");
                else
                    if (k < 0.55) y.Shed(new Rect { X0 = r.X0 + 1d, Z0 = r.Z0 + 1d, X1 = r.X1 - 1d, Z1 = r.Z1 - 1d }, y.Rnd(9d, 14d));
                    else
                        if (k < 0.8 && dist < 230d) for (double i = 0d; i < 9d; i++) y.Stack(r.X0 + 4d + (i % 3d) * 6.4, r.Z0 + 3d + Math.Floor(i / 3d) * 5d, 2d + Math.Floor(y.Rnd(0d, 4d)), false);
                        else
                            if (k < 0.9) { y.Silo(r.X0 + 7d, (r.Z0 + r.Z1) / 2d, 11d, y.Rnd(11d, 16d)); if (w > 22d) y.Silo(r.X1 - 7d, (r.Z0 + r.Z1) / 2d, 11d, y.Rnd(11d, 16d)); }
                            else y.Block(new Rect { X0 = r.X0 + 1d, Z0 = r.Z0 + 1d, X1 = r.X1 - 1d, Z1 = r.Z1 - 1d }, 3d + Math.Floor(y.Rnd(0d, 3d)), "office");
            }, 24d);
            // Pátio colado ao muro leste, faixa do cais que continua e guindastes dos terminais vizinhos.
            for (double i = 0d; i < 15d; i++) y.Stack(47.8 + (i % 2d) * 0.3, -36d + i * 9d, 2d + ((i * 5d) % 3d), true);
            for (double i = 0d; i < 10d; i++) { y.Stack(-18d + i * 6.6, -47.6, 2d + ((i * 7d) % 3d), false); y.Stack(-20d + i * 6.6, 103.4, 2d + ((i * 5d) % 3d), false); }
            y.Paint.Add(new Paint { X0 = -29d, Z0 = -400d, X1 = -14d, Z1 = 400d, Color = 0x8b8a84 });
            foreach (var x in new[] { -26d, -16d }) y.Paint.Add(new Paint { X0 = x - 0.2, Z0 = -400d, X1 = x + 0.2, Z1 = 400d, Color = 0x3a3d3f });
            foreach (var (x, z, s, t) in new[] { (-21d, -84d, 1d, 0xa8762e), (-21d, -138d, 1d, 0x4f6a78), (-21d, 142d, 1.05, 0xa8762e), (-21d, 196d, 1d, 0x4f6a78) }) y.Crane(x, z, s, t);
            // Outra margem: cais, armazéns, guindastes e prédios.
            y.Add("box", "plain", -330d, -4d, 0d, 384d, 5.2, 760d, 0x5a5c56);
            for (double i = 0d; i < 40d; i++)
            {
                double z = -370d + i * 19d;
                double d = y.Rnd(12d, 17d);
                double h = y.Rnd(7d, 13d);
                if (i % 5d == 4d) for (double k = 0d; k < 3d; k++) y.Stack(-143d, z - 6d + k * 4d, 2d + ((i + k) % 3d), false, 12d);
                else y.Add("box", (i % 3d) != 0 ? "shed" : "office", -150d, 1.2, z, 16d, h, d, y.Pick(Yard.SHEDS));
            }
            for (double i = 0d; i < 70d; i++)
            {
                double z = -372d + i * 10.8;
                double x = -y.Rnd(176d, 268d);
                double f = 4d + Math.Floor(Math.Pow(y.Rnd(0d, 1d), 2d) * 17d);
                y.Add("box", y.Rnd() < 0.4 ? "office" : "homes", x, 1.2, z, y.Rnd(11d, 18d), f * 3.1, y.Rnd(9d, 15d), y.Pick(Yard.WALLS));
            }
            foreach (var (z, s, t) in new[] { (-196d, 1d, 0x4a5a66), (-92d, 1.05, 0x8a5a34), (-40d, 1.1, 0x4a5a66), (58d, 0.95, 0x8a5a34), (112d, 1.1, 0x4a5a66), (214d, 1d, 0x8a5a34) })
            {
                int at = y.Pieces.Count;
                y.Crane(-136d, z, s, t);
                foreach (var p in y.Pieces.Skip(at)) p.P = V(-272d - p.P.X, p.P.Y + 1.2, p.P.Z);
                foreach (var p in y.Pieces.Skip(at)) p.Rz = -p.Rz;
            }
            // Navios fundeados.
            foreach (var (x, z, l) in new[] { (-92d, -110d, 46d), (-98d, 150d, 40d) })
            {
                y.Add("box", "plain", x, -3.4, z, 9d, 7d, l, 0x40302f);
                y.Add("box", "plain", x, 3.6, z, 9.2, 0.5, l + 0.4, 0x8f3324);
                y.Add("box", "office", x, 4.1, z + l * 0.36, 8d, 12d, 7d, 0xb8b8ae);
                y.Add("cyl", "plain", x, 16d, z + l * 0.4, 2.4, 4d, 2.4, 0x8f3324);
                for (double i = 0d; i < 4d; i++) for (double k = 0d; k < 2d; k++) y.Stack(x - 2d + k * 4d, z - l * 0.4 + i * 7d, 1d + ((i + k) % 3d), true);
                foreach (var p in y.Pieces.Skip(y.Pieces.Count - 24)) if (p.Look == "box" && Math.Abs(p.P.X - x) < 3d && Math.Abs(p.P.Z - z) < l / 2d) p.P = V(p.P.X, p.P.Y + 4d, p.P.Z);
            }
            return y;
        }

        /// <summary>Vila na montanha: encosta nevada com pinhais, chalés soltos e a cordilheira em volta.</summary>
        private static Yard VillageYard()
        {
            var y = new Yard(4402, 0xb8bcc4, -1.2, 0.35, 240d, new Hills { Tint = 0xc4ccd8, H = 74d }, new[] { new Rect { X0 = -82d, Z0 = -62d, X1 = 82d, Z1 = 62d } }) { Soil = "snow", Slope = "snow", Gain = 0.9 };
            void Fir(double x, double z, double h)
            {
                y.Clusters.Add(new Cluster { Kind = "fir", X = x, Z = z, H = h, At = y.Pieces.Count, Count = 9, Tint = 0x2c4434 });
                y.Add("cyl", "plain", x, 0d, z, 0.4, h * 0.3, 0.4, 0x4a3a2c);
                for (int i = 0; i < 4; i++)
                {
                    double w = h * (0.42 - i * 0.08), at = h * (0.2 + i * 0.19);
                    y.Add("box", "leaf", x, at, z, w, h * 0.16, w, 0x2c4434, x + i);
                    y.Add("box", "plain", x, at + h * 0.16, z, w * 0.7, h * 0.025, w * 0.7, 0xd8dee8, x + i);
                }
            }
            // Pinhal em manchas, mais ralo quanto mais longe.
            for (int i = 0; i < 520; i++)
            {
                double x = y.Rnd(-230d, 230d), z = y.Rnd(-210d, 210d);
                if (y.Free(x, z, 12d)) Fir(x, z, y.Rnd(6d, 12d));
            }
            foreach (var (x, z, w, d, f) in new[] { (-108d, -30d, 9d, 7d, 2d), (-112d, 38d, 8d, 8d, 1d), (106d, -44d, 10d, 7d, 2d), (114d, 22d, 8d, 7d, 1d), (-40d, 86d, 9d, 8d, 2d), (34d, 92d, 11d, 8d, 1d), (-26d, -90d, 8d, 8d, 1d), (52d, -84d, 9d, 7d, 2d) })
            {
                y.House(new Rect { X0 = x - w / 2, Z0 = z - d / 2, X1 = x + w / 2, Z1 = z + d / 2 }, f);
                y.Add("gable", "plain", x, f * 2.9 + 0.55, z, (w >= d ? w : d) + 1d, JsMath.Min(w, d) * 0.27, (w >= d ? d : w) + 1d, 0xdde3ec, w >= d ? 0d : Math.PI / 2d);
            }
            // Estrada que sai das duas bases.
            y.Paint.Add(new Paint { X0 = -300d, Z0 = 11.5, X1 = -82d, Z1 = 16.5, Color = 0x6d6c6a });
            y.Paint.Add(new Paint { X0 = 82d, Z0 = 11.5, X1 = 300d, Z1 = 16.5, Color = 0x6d6c6a });
            return y;
        }

        /// <summary>Mercado e becos: a cidade velha continua em quadras miúdas de casas baixas, com torres e morro seco ao fundo.</summary>
        private static Yard OldTown()
        {
            var y = new Yard(5209, 0x9a8a70, -0.06, 0.1, 230d, new Hills { Tint = 0x9a8466, H = 52d }, new[] { new Rect { X0 = -37d, Z0 = -38d, X1 = 37d, Z1 = 38d } });
            y.Grid(new GridOpts { X = 0d, Z = 0d, W = 30d, D = 26d, Road = 6d, Reach = 280d }, (r, dist) =>
            {
                double k = y.Rnd(), mx = (r.X0 + r.X1) / 2d + y.Rnd(-3d, 3d);
                if (r.X1 - r.X0 < 12d || r.Z1 - r.Z0 < 8d) { y.House(r, 1d + Math.Floor(y.Rnd(0d, 3d))); return; }
                if (dist > 150d && k < 0.25) { y.Block(new Rect { X0 = r.X0 + 1d, Z0 = r.Z0 + 1d, X1 = r.X1 - 1d, Z1 = r.Z1 - 1d }, 5d + Math.Floor(y.Rnd(0d, 6d)), "homes"); return; }
                if (k > 0.93) { for (double i = 0d; i < 4d; i++) y.Tree(r.X0 + 3d + (i % 2d) * (r.X1 - r.X0 - 6d), r.Z0 + 3d + Math.Floor(i / 2d) * (r.Z1 - r.Z0 - 6d)); return; }
                y.Block(new Rect { X0 = r.X0, Z0 = r.Z0, X1 = mx - 0.8, Z1 = r.Z1 }, 2d + Math.Floor(y.Rnd(0d, 2d))); y.Block(new Rect { X0 = mx + 0.8, Z0 = r.Z0 + 1d, X1 = r.X1, Z1 = r.Z1 - 1d }, 2d + Math.Floor(y.Rnd(0d, 3d)));
            }, 10d);
            // Torre do relógio e caixa-d'água, que se reconhecem de longe.
            y.Add("box", "plain", 66d, 0d, -58d, 6d, 30d, 6d, 0xd8c4a0);
            y.Add("box", "plain", 66d, 30d, -58d, 7.2, 1d, 7.2, 0xb8a078);
            y.Add("cyl", "plain", 66d, 31d, -58d, 4.4, 6d, 4.4, 0xe2d2b0);
            y.Tank(-74d, 60d, 15d);
            return y;
        }

        /// <summary>Entorno da fase, ou nulo nas que são fechadas.</summary>
        public static Yard SurroundingsOf(string id)
        {
            switch (id)
            {
                case "warehouse": return WarehouseYard();
                case "village": return VillageYard();
                case "market": return OldTown();
                case "snowbase": return ArenaSnowBase.Around();
                case "ruins": return RuinsYard.Around();
                case "city": return CityBlocks();
                case "port": return PortLand();
                default: return null;
            }
        }
    }
}
