using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>
    /// Sujeira de qualquer fase, tirada da própria planta: sombra de contato, barro no pé da parede, mancha, asfalto quebrado, folha, papel, cartaz, grafite e lixo miúdo.
    /// Só aparência: nada colide nem tapa a vista. A mesma fase sai sempre igual.
    /// </summary>
    internal sealed class Grime
    {
        private const float Region = 24, Step = 1.3f; private const int Probe = 700;
        // Células da folha (tools/unity/art/grime.py).
        private const int Drip = 0, Rise = 1, Crack = 2, Hole = 3, Card = 4, Leaves = 5, Sparse = 6, Tag = 7, Sheet = 9, Gravel = 10, Stain = 11, Contact = 12, Bill = 13, Foot = 14, Skid = 15;
        private enum Ground { Clean, Hard, Street, Soil, Snow }

        private readonly Stage _stage; private readonly LevelDef _level; private readonly System.Random _dice; private readonly Dictionary<(int, int), List<Solid>> _near = new Dictionary<(int, int), List<Solid>>();
        private readonly Dictionary<(int, int), Patch> _flat = new Dictionary<(int, int), Patch>(); private readonly Dictionary<(int, int, string), MeshKit> _junk = new Dictionary<(int, int, string), MeshKit>(); private readonly RaycastHit[] _hits = new RaycastHit[24];
        private Grime(Stage stage) { _stage = stage; _level = stage.Level; _dice = new System.Random(911 + _level.Index * 37); }

        /// <summary>Uma parte por quadro; pede os colisores já no lugar.</summary>
        public static IEnumerator<bool> Build(Stage stage, List<Mesh> owned)
        {
            var mat = Resources.Load<Material>("Render/Grime"); if (mat == null) yield break; var g = new Grime(stage); g.Index(); g.Shadows(); yield return true;
            Vector3 a = stage.Bounds.min, b = stage.Bounds.max; int n = 0;
            for (float x = a.x + Step / 2; x < b.x; x += Step) for (float z = a.z + Step / 2; z < b.z; z += Step) { g.Column(x + g.Roll(-0.5f, 0.5f) * Step, z + g.Roll(-0.5f, 0.5f) * Step, b.y + 1, b.y - a.y + 2); if (++n % Probe == 0) yield return true; }
            var root = new GameObject("Sujeira").transform; root.SetParent(stage.transform, false);
            foreach (var p in g._flat.Values) { var m = p.Bake(); owned.Add(m); MeshKit.Show("Sujeira", root, m, mat, false).motionVectorGenerationMode = MotionVectorGenerationMode.Camera; }
            foreach (var p in g._free.Values) { var m = p.Bake(true); owned.Add(m); MeshKit.Show("Sombra solta", root, m, mat, false).motionVectorGenerationMode = MotionVectorGenerationMode.Camera; }
            var worn = Resources.Load<Material>("Render/Cracks"); if (worn != null && g.Marks() is Patch marks) { var m = marks.Bake(true); owned.Add(m); MeshKit.Show("Marcas", root, m, worn, false).motionVectorGenerationMode = MotionVectorGenerationMode.Camera; }
            foreach (var s in g._spots) { var at = s.Value; stage.Shades[s.Key] = () => at.On.Wipe(at.From, at.To); }
            foreach (var kv in g._junk) { var m = kv.Value.Bake("lixo"); owned.Add(m); string id = kv.Key.Item3; MeshKit.Show("Lixo", root, m, Paint.Shared(id, out var all) ? all : Paint.Of(id), false).motionVectorGenerationMode = MotionVectorGenerationMode.Camera; }
        }

        private float Roll(float a = 0, float b = 1) => a + (b - a) * (float)_dice.NextDouble();
        private bool Chance(float k) => _dice.NextDouble() < k;

        // ---------------------------------------------------------------- planta

        private void Index()
        {
            foreach (var s in _level.Solids)
            {
                if (!s.Visible || s.Collider != SolidCollider.World || s.Model >= 0 || s.Shape != SolidShape.Box) continue; float r = new Vector2(s.S.X, s.S.Z).magnitude / 2; bool turned = s.Ry != 0; float hx = turned ? r : s.S.X / 2, hz = turned ? r : s.S.Z / 2;
                for (int x = Mathf.FloorToInt((-s.P.X - hx) / 4); x <= Mathf.FloorToInt((-s.P.X + hx) / 4); x++) for (int z = Mathf.FloorToInt((s.P.Z - hz) / 4); z <= Mathf.FloorToInt((s.P.Z + hz) / 4); z++) { if (!_near.TryGetValue((x, z), out var l)) _near[(x, z)] = l = new List<Solid>(); l.Add(s); }
            }
        }

        /// <summary>Peça da fase que contém o ponto; nula em objeto, porta e vazio.</summary>
        private Solid At(Vector3 p)
        {
            if (!_near.TryGetValue((Mathf.FloorToInt(p.x / 4), Mathf.FloorToInt(p.z / 4)), out var l)) return null;
            foreach (var s in l)
            {
                var d = p - Map.P(s.P); if (s.Rx != 0 || s.Ry != 0 || s.Rz != 0) d = Quaternion.Inverse(Map.Euler(s.Rx, s.Ry, s.Rz)) * d;
                if (Mathf.Abs(d.x) <= s.S.X / 2 + 0.001f && Mathf.Abs(d.y) <= s.S.Y / 2 + 0.001f && Mathf.Abs(d.z) <= s.S.Z / 2 + 0.001f) return s;
            }
            return null;
        }

        /// <summary>Piso liso e livre no ponto, na altura dada.</summary>
        private bool Floor(float x, float y, float z) { var s = At(new Vector3(x, y - 0.012f, z)); return s != null && s.Rx == 0 && s.Rz == 0 && Mathf.Abs(s.P.Y + s.S.Y / 2 - y) < 0.012f && At(new Vector3(x, y + 0.05f, z)) == null; }

        private static Ground Kind(string m) => m.Contains("snow") || m == "ice" ? Ground.Snow : m.Contains("asphalt") || m.Contains("cobble") ? Ground.Street : m.Contains("grass") || m.Contains("dirt") || m.Contains("gravel") || m.Contains("mud") || m.Contains("sand") || m.Contains("ballast") ? Ground.Soil : m.Contains("carpet") || m.Contains("canvas") || m.Contains("glow") || m.Contains("glass") ? Ground.Clean : Ground.Hard;

        // ---------------------------------------------------------------- sombra de contato

        /// <summary>Objetos que não enchem a própria caixa junto ao chão (medido nas malhas): a faixa fina riscaria no piso um retângulo onde não há nada encostado. Fica só a sombra larga.</summary>
        private static readonly HashSet<string> Airy = new HashSet<string>("barrel_wood barrel_wood_small bench bench_wood boulder_b boulder_c cafe_chair cafe_table cliff_a cliff_b cliff_c covered_car drawer_cabinet fallen_trunk fern flowers_gazania flowers_violet flowers_yellow industrial_storage_cart ladder_wood metal_office_desk modular_fire_escape office_chair office_chair_broken office_chair_used potted_pachira potted_palm potted_plant_02 rock_a rock_b rock_c rock_d rock_e steel_frame_shelves_03 street_lamp_01 table_round trailer trailer_short tree_stump truck_cab worn_metal_rack".Split(' '));

        private void Shadows()
        {
            foreach (var s in _level.Solids)
            {
                if (!s.Visible || s.Collider != SolidCollider.World || s.Model >= 0 || s.Shape != SolidShape.Box || s.Rx != 0 || s.Rz != 0 || s.S.Y < 0.25f || ((Core.Materials.Get(s.Mat).Transparent ?? 0) > 0)) continue;
                float y = s.P.Y - s.S.Y / 2; var c = Map.P(s.P); if (At(new Vector3(c.x, y - 0.03f, c.z)) == null) { y = float.NaN; if (s.S.Y > 1) for (int k = 0; k < 4 && float.IsNaN(y); k++) { var o = Map.Turn(s.Ry) * new Vector3(k < 2 ? (k * 2 - 1) * (s.S.X / 2 + 0.1f) : 0, 0, k < 2 ? 0 : (k * 2 - 5) * (s.S.Z / 2 + 0.1f)); if (Physics.Raycast(new Vector3(c.x + o.x, c.y, c.z + o.z), Vector3.down, out var h, s.S.Y / 2 + 0.05f, Stage.Solid) && h.normal.y > 0.9f) y = h.point.y; } }
                if (float.IsNaN(y)) continue; float tall = s.P.Y + s.S.Y / 2 - y; Skirt(c, y, s.S.X / 2, s.S.Z / 2, Map.Turn(s.Ry), Mathf.Clamp(tall * 0.5f, 0.18f, 0.85f), 0.5f, false); Skirt(c, y, s.S.X / 2, s.S.Z / 2, Map.Turn(s.Ry), 0.09f, 0.65f, false);
            }
            for (int n = 0; n < _level.Props.Count; n++)
            {
                var p = _level.Props[n]; if (!Core.Props.Has(p.Id)) continue; var i = Core.Props.Get(p.Id); bool plant = p.Id.StartsWith("tree") || p.Id.StartsWith("pine") || p.Id.StartsWith("bush") || p.Id.StartsWith("shrub"); float k = p.Scale, h = i.Size.Y * k; if (h < 0.12f) continue;
                var c = Map.P(p.P); if (At(c + Vector3.down * 0.03f) == null) continue; float x = i.Size.X * k * (plant ? 0.2f : 0.46f), z = i.Size.Z * k * (plant ? 0.2f : 0.46f); bool free = i.Mass > 0 || Breakable.Get(p.Id) != null;
                if (free) { var at = (Mathf.FloorToInt(c.x / Region), Mathf.FloorToInt(c.z / Region)); if (!_free.TryGetValue(at, out _into)) _free[at] = _into = new Patch(); _spots[n] = (_into, _into.Count, 0); }
                if (plant) Skirt(c, p.P.Y, x, z, Map.Turn(p.Ry), x * 1.5f, 0.45f, true); else { Skirt(c, p.P.Y, x, z, Map.Turn(p.Ry), Mathf.Clamp(h * 0.55f, 0.14f, 0.7f), 0.6f, true); if (!Airy.Contains(p.Id)) Skirt(c, p.P.Y, x, z, Map.Turn(p.Ry), 0.07f, 0.7f, false); }
                if (free) { _spots[n] = (_into, _spots[n].From, _into.Count); _into = null; }
            }
            // Máquina, geladeira e banco são só desenho: a colisão é um sólido invisível, que não faz sombra lá em cima. O rodapé é recuado: a sombra vai também debaixo.
            foreach (var p in _level.Models)
            {
                bool seat = p.Id.StartsWith("waiting_seats"); if (!seat && !p.Id.StartsWith("vending") && !p.Id.StartsWith("fridge") && p.Id != "cooler") continue;
                var i = Core.Props.Get(p.Id).Size; var c = Map.P(p.P); float x = i.X * 0.46f, z = i.Z * 0.46f; Skirt(c, p.P.Y, x, z, Map.Turn(p.Ry), Mathf.Clamp(i.Y * 0.5f, 0.18f, 0.7f), seat ? 0.6f : 0.5f, true); if (!seat) Skirt(c, p.P.Y, x, z, Map.Turn(p.Ry), 0.09f, 0.65f, false);
            }
        }

        /// <summary>Faixa escura em volta da base. `whole`: também debaixo, para o que tem pés. Lado comprido vai em pedaços, só onde há piso.</summary>
        private void Skirt(Vector3 c, float y, float hx, float hz, Quaternion turn, float m, float dark, bool whole)
        {
            var under = At(new Vector3(c.x, y - 0.03f, c.z)); if (under != null && Kind(under.Mat) == Ground.Snow) dark *= 0.4f; // neve devolve luz: a sombra de contato quase some
            y += 0.004f; Vector3 W(float x, float z) { var o = turn * new Vector3(x, 0, z); return new Vector3(c.x + o.x, y, c.z + o.z); } bool Ok(Vector3 p) => Floor(p.x, y - 0.004f, p.z);
            void Cell(float x0, float x1, float z0, float z1, float u0, float u1, float v0, float v1, bool sure) { if (sure || Ok(W((x0 + x1) / 2, (z0 + z1) / 2))) Of(c).Quad(W(x0, z0), W(x1, z0), W(x1, z1), W(x0, z1), Vector3.up, Contact, new Rect4(u0, v0, u1, v1), dark, 1, 0xffffff); }
            if (whole) Cell(-hx, hx, -hz, hz, 0.25f, 0.75f, 0.25f, 0.75f, true);
            for (int s = -1; s <= 1; s += 2)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(hx * 2 / 2.2f)); for (int k = 0; k < n; k++) Cell(-hx + hx * 2 * k / n, -hx + hx * 2 * (k + 1) / n, s * hz, s * (hz + m), 0.4f, 0.6f, 0.5f + 0.25f * s, 0.5f + 0.49f * s, false);
                n = Mathf.Max(1, Mathf.CeilToInt(hz * 2 / 2.2f)); for (int k = 0; k < n; k++) Cell(s * hx, s * (hx + m), -hz + hz * 2 * k / n, -hz + hz * 2 * (k + 1) / n, 0.5f + 0.25f * s, 0.5f + 0.49f * s, 0.4f, 0.6f, false);
                for (int t = -1; t <= 1; t += 2) Cell(s * hx, s * (hx + m), t * hz, t * (hz + m), 0.5f + 0.25f * s, 0.5f + 0.49f * s, 0.5f + 0.25f * t, 0.5f + 0.49f * t, false);
            }
        }

        // ---------------------------------------------------------------- espalhar

        /// <summary>Cada piso debaixo do ponto, de cima para baixo.</summary>
        private void Column(float x, float z, float top, float deep)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(x, top, z), Vector3.down, _hits, deep, Stage.Solid); System.Array.Sort(_hits, 0, n, ByFar); float above = top + 50;
            for (int i = 0; i < n; i++) { var h = _hits[i]; float roof = above; above = h.point.y; if (h.normal.y < 0.99f || roof - h.point.y < 1.7f) continue; var s = At(h.point + Vector3.down * 0.012f); if (s != null && s.S.X * s.S.Z > 5 && Floor(x, h.point.y, z)) Spot(h.point, Kind(s.Mat), roof - h.point.y < 14); }
        }
        private static readonly IComparer<RaycastHit> ByFar = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        private void Spot(Vector3 p, Ground on, bool roofed)
        {
            if (on == Ground.Clean) return; float far = 1.5f; var wall = Vector3.zero; Vector3 foot = p;
            for (int k = 0; k < 4; k++) { var d = Quaternion.Euler(0, k * 90, 0) * Vector3.forward; if (Physics.Raycast(p + Vector3.up * 0.6f, d, out var h, far, Stage.Solid) && Mathf.Abs(h.normal.y) < 0.05f && At(h.point - h.normal * 0.02f) != null) { far = h.distance; wall = h.normal; foot = new Vector3(h.point.x, p.y, h.point.z); } }
            bool by = wall != Vector3.zero, street = on == Ground.Street, snow = on == Ground.Snow, soil = on == Ground.Soil; float edge = by ? 1 : 0;

            if (by && !snow && Chance(0.62f)) { float w = Roll(1.1f, 2.2f), d = Roll(0.3f, 0.6f); Strip(foot, wall, w, d, roofed ? Roll(0.35f, 0.6f) : Roll(0.5f, 0.8f)); }
            if (by && far < 1.2f) Wall(foot, wall, roofed, snow);

            if (street && !roofed)
            {
                if (Chance(0.07f)) { int row = _dice.Next(3); Lay(p, Roll(2.2f, 3.6f), 0.25f, Crack, new Rect4(0, row * 0.25f, 1, row * 0.25f + 0.25f), 0.85f, 0.95f, 0x8c8c8c); }
                if (Chance(0.03f)) Lay(p, Roll(0.7f, 1.3f), 1, Hole, Sub(2, _dice.Next(4)), 0.9f, 0.95f, 0x8a8680);
                if (Chance(0.025f)) Lay(p, Roll(1.7f, 1.9f), 2.2f, Skid, Rect4.All, Roll(0.4f, 0.8f), 0.8f, 0xffffff);
            }
            if (!snow && !soil && Chance(street ? 0.05f : 0.075f)) { int k = _dice.Next(4); Lay(p, Roll(0.8f, 2.3f), 1, Stain, Sub(2, k), Roll(0.3f, 0.75f), k == 0 ? 0.35f : 0.85f, 0xffffff); }
            if (!snow && Chance(edge * 0.2f + (roofed ? 0.015f : 0.05f))) Lay(Lean(p, foot, wall, by), Roll(0.7f, 1.5f), 1, Gravel, Rect4.All, 0.95f, 0.9f, soil ? 0xb8a888 : 0xd0ccc4);
            if (!roofed && !snow) { if (Chance(edge * 0.16f + 0.02f)) Lay(Lean(p, foot, wall, by), Roll(0.9f, 1.9f), 1, Leaves, Rect4.All, 1, 0.8f, 0xffffff); if (Chance(soil ? 0.2f : 0.1f)) Lay(p, Roll(1.1f, 2f), 1, Sparse, Rect4.All, 1, 0.8f, 0xffffff); }
            else if (snow && !roofed && Chance(edge * 0.05f + 0.012f)) Lay(Lean(p, foot, wall, by), Roll(0.5f, 1.1f), 1, Leaves, Rect4.All, 0.9f, 0.8f, 0xb8a894);
            else if (roofed && Chance(edge * 0.03f)) Lay(Lean(p, foot, wall, by), Roll(0.7f, 1.1f), 1, Sparse, Rect4.All, 1, 0.8f, 0xffffff);
            if (!snow && Chance(0.055f + edge * 0.05f)) for (int k = _dice.Next(1, 4); k > 0; k--) Lay(p + new Vector3(Roll(-0.5f, 0.5f), 0, Roll(-0.5f, 0.5f)), Roll(0.3f, 0.42f), 1, Sheet, Sub(4, _dice.Next(16)), 1, 0.8f, 0xe8e4dc);
            if (!snow && Chance(0.02f + edge * 0.05f)) Lay(Lean(p, foot, wall, by), Roll(0.35f, 0.7f), 1, Card, Sub(4, _dice.Next(16)), 1, 0.9f, 0xffffff);
            if (!snow && Chance(0.025f + edge * 0.07f)) Junk(Lean(p, foot, wall, by), street || soil || !roofed);
        }

        private static Rect4 Sub(int n, int k) => new Rect4(k % n / (float)n, k / n / (float)n, (k % n + 1) / (float)n, (k / n + 1) / (float)n);
        /// <summary>Puxa o ponto para perto da parede, onde o vento e a vassoura deixam as coisas.</summary>
        private Vector3 Lean(Vector3 p, Vector3 foot, Vector3 wall, bool by) => by ? Vector3.Lerp(p, foot + wall * 0.4f, 0.8f) : p;

        /// <summary>Peça deitada no chão, em giro qualquer; só onde os quatro cantos têm piso.</summary>
        private void Lay(Vector3 p, float wide, float ratio, int cell, Rect4 uv, float alpha, float rough, int tint)
        {
            var turn = Quaternion.Euler(0, Roll(0, 360), 0); Vector3 u = turn * Vector3.right * wide / 2, v = turn * Vector3.forward * wide * ratio / 2, a = p - u - v, b = p + u - v, c = p + u + v, d = p - u + v; if (!Floor(p.x, p.y, p.z)) return; float k = wide > 0.6f ? 0.8f : 0.5f;
            foreach (var q in new[] { a, b, c, d }) { var e = Vector3.Lerp(p, q, k); if (!Floor(e.x, p.y, e.z)) return; }
            var up = Vector3.up * Roll(0.005f, 0.012f); Of(p).Quad(a + up, b + up, c + up, d + up, Vector3.up, cell, new Rect4(uv.X0, uv.Y1, uv.X1, uv.Y0), alpha, rough, tint);
        }

        private void Strip(Vector3 foot, Vector3 wall, float w, float d, float alpha)
        {
            var along = Vector3.Cross(Vector3.up, wall) * w / 2; for (int k = -1; k <= 1; k += 2) { var e = foot + along * k * 0.95f; if (!Floor(e.x + wall.x * d, foot.y, e.z + wall.z * d) || At(e - wall * 0.03f + Vector3.up * 0.1f) == null) return; }
            float u = Roll(0, 0.4f); var up = Vector3.up * Roll(0.005f, 0.009f); Of(foot).Quad(foot - along + up, foot + along + up, foot + along + wall * d + up, foot - along + wall * d + up, Vector3.up, Foot, new Rect4(u, 0.98f, u + 0.55f, 0.2f), alpha, 0.95f, 0xffffff);
        }

        /// <summary>Escorrido, barro que sobe, cartaz e grafite, onde a parede é lisa e do tamanho.</summary>
        private void Wall(Vector3 foot, Vector3 n, bool roofed, bool snow)
        {
            var s = At(foot + Vector3.up * 0.6f - n * 0.02f); if (s == null || s.S.Y < 1.6f || (Core.Materials.Get(s.Mat).Transparent ?? 0) > 0 || s.Mat.Contains("window") || s.Mat.Contains("glow")) return; var along = Vector3.Cross(n, Vector3.up);
            void Hang(float w, float y0, float h, int cell, Rect4 uv, float alpha, float rough, int tint, float lean)
            {
                var turn = Quaternion.AngleAxis(lean, n); Vector3 mid = foot + Vector3.up * (y0 + h / 2), u = turn * along * w / 2, v = turn * Vector3.up * h / 2;
                for (int k = 0; k < 5; k++) { var q = k == 4 ? mid : mid + u * (k % 2 * 2 - 1) * 0.96f + v * (k / 2 * 2 - 1) * 0.96f; var on = At(q - n * 0.02f); if (on == null || At(q + n * 0.03f) != null || (Core.Materials.Get(on.Mat).Transparent ?? 0) > 0 || on.Mat.Contains("window")) return; }
                if (cell == Bill || cell == Tag || cell == Tag + 1) _signs.Add(mid); mid += n * Roll(0.004f, 0.009f); Of(foot).Quad(mid - u - v, mid + u - v, mid + u + v, mid - u + v, n, cell, new Rect4(uv.X0, uv.Y1, uv.X1, uv.Y0), alpha, rough, tint);
            }
            float top = s.P.Y + s.S.Y / 2 - foot.y; bool plain = !s.Mat.Contains("wood") && !s.Mat.Contains("crate"); float thin = s.Mat.Contains("container") || s.Mat.Contains("corrugated") || s.Mat.Contains("sheet") || s.Mat.Contains("shutter") ? 0.5f : 1; // chapa ondulada: a mancha é plana e taparia as ondas
            if (Chance(roofed ? 0.16f : 0.34f)) Hang(Roll(1.2f, 2.2f), 0, Mathf.Min(top, Roll(0.8f, 1.7f)), Rise, new Rect4(0, 0.1f, 1, 1), (roofed ? 0.45f : 0.75f) * thin, 0.9f, 0xffffff, 0);
            if (top > 2 && Chance(roofed ? 0.08f : 0.24f)) { float h = Mathf.Min(top, Roll(1.4f, 2.6f)); Hang(Roll(1f, 2f), Mathf.Min(top - h, 6), h, Drip, Rect4.All, (roofed ? 0.4f : 0.7f) * thin, 0.85f, 0xffffff, 0); }
            if (!plain || snow) return;
            if (!roofed && Chance(0.05f)) { int k = _dice.Next(8); var c = Sub(2, k % 4); Hang(Roll(1.3f, 2.1f), Roll(0.5f, 1f), Roll(1.2f, 1.5f), Tag + k / 4, c, 0.85f, 0.6f, 0xffffff, Roll(-5, 5)); }
            else if (Chance(roofed ? 0.02f : 0.07f)) for (int k = _dice.Next(1, 4), at = 0; k > 0; k--, at++) { int b = _dice.Next(8); var keep = foot; foot += along * (at * 0.62f + Roll(-0.03f, 0.03f)); if (At(foot + Vector3.up - n * 0.02f) == s) Hang(0.56f, 1.05f + Roll(-0.05f, 0.05f), 1.05f, Bill, new Rect4(b % 4 * 0.25f, b / 4 * 0.5f, b % 4 * 0.25f + 0.25f, b / 4 * 0.5f + 0.5f), 1, 0.75f, 0xd8d4cc, Roll(-2.5f, 2.5f)); foot = keep; }
        }

        // ---------------------------------------------------------------- marcas de parede

        private const int MarkCap = 48; private const float MarkArea = 45, MarkGap = 5;

        /// <summary>
        /// Rachadura e reboco caído nas paredes grandes de alvenaria (folha de tools/unity/fx/cracks.py). Dado próprio, para não mudar a sujeira de sempre; no máximo MarkCap por fase, numa malha só.
        /// Fora de porta, janela, vidro e objeto: nada pode passar pela frente nem ficar por baixo da marca. Nula se a fase não tem parede que sirva.
        /// </summary>
        private Patch Marks()
        {
            var walls = new List<Solid>(); float area = 0;
            foreach (var s in _level.Solids) if (s.Visible && s.Collider == SolidCollider.World && s.Model < 0 && s.Shape == SolidShape.Box && s.Rx == 0 && s.Rz == 0 && s.S.Y >= 2.4f && Mathf.Max(s.S.X, s.S.Z) >= 2.5f && Masonry(s.Mat)) { float a = Mathf.Max(s.S.X, s.S.Z) * Mathf.Min(s.S.Y, 5); area += a; for (int k = Mathf.CeilToInt(a / 12); k > 0; k--) walls.Add(s); }
            if (walls.Count == 0) return null; var dice = new System.Random(4201 + _level.Index * 53); float D(float a, float b) => a + (b - a) * (float)dice.NextDouble(); int want = Mathf.Min(MarkCap, Mathf.CeilToInt(area / MarkArea)); var busy = Busy(); var done = new List<Vector3>(); var o = new Patch();
            for (int t = 0; t < 1500 && done.Count < want; t++)
            {
                var s = walls[dice.Next(walls.Count)]; int side = dice.Next(4); bool x = side < 2; float wide = x ? s.S.Z : s.S.X, half = (x ? s.S.X : s.S.Z) / 2; float at = D(-0.5f, 0.5f), up = D(0, 1), size = D(0, 1), tall = D(0.8f, 1.2f), lean = D(-9, 9); int roll = dice.Next(10); bool flip = dice.Next(2) == 0, edge = dice.Next(2) == 0; if (edge) at = at < 0 ? -0.5f : 0.5f; // metade na ponta do bloco, que é quina ou lado de janela; metade em qualquer lugar junto do rodapé
                bool plaster = s.Mat.StartsWith("plaster") && s.Mat != "plasterWhitewash" && s.Mat != "plaster"; /* a foto de "plaster" já tem reboco caído */ int cell = plaster ? roll < 2 ? 0 : roll < 3 ? 1 : roll < 4 ? 7 : roll < 5 ? 2 : roll < 6 ? 4 : roll < 8 ? 3 : roll < 9 ? 5 : 6 : roll < 4 ? 0 : roll < 7 ? 1 : 7; bool bare = cell == 3 || cell == 5 || cell == 6, chip = cell == 2 || cell == 4; float w = bare ? 0.9f + 1.1f * size : chip ? 0.9f + 0.8f * size : 1.5f + 1.1f * size, h = bare || chip ? w * tall : w; if (wide < w + 0.4f) continue;
                var turn = Map.Turn(s.Ry); var n = turn * (x ? Vector3.right : Vector3.forward) * (side % 2 == 0 ? 1 : -1); var along = Vector3.Cross(n, Vector3.up); var c = Map.P(s.P) + n * half + along * at * (wide - w - 0.3f);
                if (!Physics.Raycast(new Vector3(c.x, s.P.Y + s.S.Y / 2 - 0.05f, c.z) + n * 0.6f, Vector3.down, out var foot, s.S.Y + 1, Stage.Solid)) continue;
                float low = Mathf.Max(foot.point.y, s.P.Y - s.S.Y / 2) + 0.12f + h / 2, high = Mathf.Min(s.P.Y + s.S.Y / 2 - 0.1f - h / 2, foot.point.y + 2.4f); if (high < low) continue; c.y = Mathf.Lerp(low, high, edge ? up : up * up * 0.35f); // no meio da parede e no alto, a marca parece colada
                if (!done.TrueForAll(q => (q - c).sqrMagnitude > MarkGap * MarkGap) || _signs.Exists(q => (q - c).magnitude < w / 2 + 0.9f)) continue; Vector3 u = along * w / 2, v = Vector3.up * h / 2; bool ok = true;
                for (int i = -2; i <= 2 && ok; i++) for (int j = -2; j <= 2 && ok; j++) { var q = c + u * i * 0.5f + v * j * 0.5f; var on = At(q - n * 0.02f); ok = on != null && on.Mat == s.Mat && At(q + n * 0.03f) == null; }
                if (!ok || Physics.CheckBox(c + n * 0.14f, new Vector3(w / 2, h / 2, 0.11f), Quaternion.LookRotation(n), Stage.Solid)) continue;
                var box = new Bounds(c, new Vector3(Mathf.Abs(along.x) * w + Mathf.Abs(n.x) * 0.4f, h, Mathf.Abs(along.z) * w + Mathf.Abs(n.z) * 0.4f)); if (busy.Exists(b => b.Intersects(box))) continue;
                var spin = Quaternion.AngleAxis(bare || chip ? lean * 0.15f : lean, n); u = spin * u; v = spin * v; c += n * 0.011f; done.Add(c); o.Quad(c - u - v, c + u - v, c + u + v, c - u + v, n, cell, flip ? new Rect4(1, 1, 0, 0) : new Rect4(0, 1, 1, 0), plaster ? 0.95f : 0.8f, 0.95f, 0xffffff, 2, 4);
            }
            return done.Count > 0 ? o : null;
        }

        /// <summary>Cartaz e grafite já colados: a rachadura não passa por cima.</summary>
        private readonly List<Vector3> _signs = new List<Vector3>();
        private static bool Masonry(string m) => m.Contains("concrete") || m.Contains("plaster") || m.Contains("brick");

        /// <summary>O que uma marca não pode tocar: enfeite sem colisão (janela, moldura, placa), objeto, porta com o curso dela e vidro.</summary>
        private List<Bounds> Busy()
        {
            var l = new List<Bounds>(); void Put(Vec3 p, float x, float y, float z, bool turned) { float r = turned ? Mathf.Sqrt(x * x + z * z) : 0; l.Add(new Bounds(Map.P(p), new Vector3(turned ? r : x, y, turned ? r : z))); }
            foreach (var s in _level.Solids) if (s.Visible && s.Collider != SolidCollider.World) Put(s.P, s.S.X, s.S.Y, s.S.Z, s.Rx != 0 || s.Ry != 0 || s.Rz != 0);
            foreach (var all in new[] { _level.Props, _level.Models }) foreach (var p in all) if (Core.Props.Has(p.Id)) { var i = Core.Props.Get(p.Id).Size; Put(new Vec3(p.P.X, p.P.Y + i.Y * p.Scale / 2, p.P.Z), i.X * p.Scale, i.Y * p.Scale, i.Z * p.Scale, p.Ry != 0); }
            foreach (var d in _level.Fixtures.Doors) Put(new Vec3(d.P.X, d.P.Y + d.H / 2, d.P.Z), d.W * 3, d.H + 0.4f, d.W * 3, false); foreach (var p in _level.Fixtures.Panes) Put(p.P, p.S.X, p.S.Y, p.S.Z, p.Ry != 0); return l;
        }

        private static Vector2[] Cut(params float[] v) { var c = new Vector2[v.Length / 2]; for (int i = 0; i < c.Length; i++) c[i] = new Vector2(v[i * 2], v[i * 2 + 1]); return c; }
        private static readonly Vector2[] Can = Cut(0, 0.006f, 0.022f, 0.002f, 0.033f, 0.011f, 0.033f, 0.045f, 0.033f, 0.078f, 0.033f, 0.108f, 0.027f, 0.12f, 0.024f, 0.116f, 0, 0.116f),
            Bottle = Cut(0, 0.008f, 0.026f, 0, 0.034f, 0.007f, 0.034f, 0.135f, 0.031f, 0.155f, 0.02f, 0.18f, 0.0145f, 0.2f, 0.0125f, 0.238f, 0.0158f, 0.24f, 0.0158f, 0.25f, 0.011f, 0.252f, 0.01f, 0.24f, 0, 0.23f), Label = Cut(0.0343f, 0.04f, 0.0343f, 0.115f);

        /// <summary>Lata, garrafa, tijolo e sarrafo, em volume de verdade.</summary>
        private void Junk(Vector3 p, bool rough)
        {
            if (!Floor(p.x, p.y, p.z)) return; int kind = _dice.Next(rough ? 5 : 3); float ry = Roll(0, 6.28f); Solid S(float x, float y, float z, float w, float h, float d, SolidShape f, float rx = 0, float rz = 0) => new Solid { Shape = f, P = new Vec3(-(p.x + x), p.y + y, p.z + z), S = new Vec3(w, h, d), Ry = ry, Rx = rx, Rz = rz };
            // Deitada, a peça torneada rola em volta do próprio eixo e encosta no chão pelo raio.
            void Turned(string mat, Vector2[] cut, float radius, bool up, int sides, params int[] dye) => Kit(p, mat).Lathe(up ? p : p + Vector3.up * radius, up ? Quaternion.Euler(0, ry * Mathf.Rad2Deg, 0) : Quaternion.Euler(90, ry * Mathf.Rad2Deg, 0), cut, sides, dye);
            if (kind < 2) { int paint = new[] { 0xb03028, 0x2f5f8c, 0xc9c9c4, 0x3c7a48, 0xd09a30 }[_dice.Next(5)], band = paint == 0xc9c9c4 ? 0x2f5f8c : 0xd8d6cc; const int Tin = 0xb4b6b8; Turned("metalFlat", Can, 0.033f, Chance(0.35f), 14, Tin, Tin, paint, band, paint, Tin, Tin, Tin); return; }
            var o = Kit(p, "flat");
            if (kind == 2) { Turned("ice", Bottle, 0.034f, false, 16, Chance(0.5f) ? 0x3f6a34 : 0x6e3c16); Turned("flat", Label, 0.034f, false, 16, new[] { 0xc8bfa4, 0xb8b4a8, 0x9a3a2c }[_dice.Next(3)]); }
            else if (kind == 3) for (int k = _dice.Next(1, 5); k > 0; k--) { ry = Roll(0, 6.28f); o.Tint = Chance(0.6f) ? 0x8a4c38 : 0x8d8a82; o.Add(S(Roll(-0.35f, 0.35f), 0.03f, Roll(-0.35f, 0.35f), Roll(0.08f, 0.2f), 0.06f, 0.1f, SolidShape.Box, 0, Roll(-0.06f, 0.06f)), 0, null); }
            else for (int k = _dice.Next(1, 3); k > 0; k--) { ry += Roll(-0.5f, 0.5f); o.Tint = Chance(0.5f) ? 0x7a6448 : 0x5c4a36; o.Add(S(Roll(-0.1f, 0.1f), 0.012f + k * 0.018f, Roll(-0.1f, 0.1f), Roll(0.5f, 1.1f), 0.022f, 0.09f, SolidShape.Box), 0, null); }
        }

        /// <summary>Sombras do que anda ou quebra: à parte, para sumirem com o objeto. _into: onde Of escreve enquanto não é nulo.</summary>
        private readonly Dictionary<(int, int), Patch> _free = new Dictionary<(int, int), Patch>(); private readonly Dictionary<int, (Patch On, int From, int To)> _spots = new Dictionary<int, (Patch, int, int)>(); private Patch _into;
        private Patch Of(Vector3 p) { if (_into != null) return _into; var k = (Mathf.FloorToInt(p.x / Region), Mathf.FloorToInt(p.z / Region)); if (!_flat.TryGetValue(k, out var m)) _flat[k] = m = new Patch(); return m; }
        private MeshKit Kit(Vector3 p, string mat) { var k = (Mathf.FloorToInt(p.x / Region), Mathf.FloorToInt(p.z / Region), mat); if (!_junk.TryGetValue(k, out var m)) _junk[k] = m = new MeshKit(); return m; }

        /// <summary>Pedaço da célula, 0 a 1, com Y para baixo como na folha.</summary>
        private readonly struct Rect4 { public readonly float X0, Y0, X1, Y1; public Rect4(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; } public static readonly Rect4 All = new Rect4(0, 0, 1, 1); }

        private sealed class Patch
        {
            private readonly List<Vector3> _pos = new List<Vector3>(), _nor = new List<Vector3>(); private readonly List<Vector2> _uv = new List<Vector2>(); private readonly List<Vector4> _look = new List<Vector4>(); private readonly List<Color32> _dye = new List<Color32>(); private readonly List<int> _idx = new List<int>();
            /// <summary>a, b, c, d em volta; o canto a leva (X0, Y0) e o c, (X1, Y1). `side` e `rows`: colunas e linhas da folha.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int cell, Rect4 r, float alpha, float rough, int tint, int side = 4, int rows = 4)
            {
                int i = _pos.Count; _pos.Add(a); _pos.Add(b); _pos.Add(c); _pos.Add(d); var dye = new Color32((byte)(tint >> 16), (byte)(tint >> 8), (byte)tint, 255); Vector2 U(float x, float y) => new Vector2((cell % side + Mathf.Lerp(0.006f, 0.994f, x)) / side, 1 - (cell / side + Mathf.Lerp(0.006f, 0.994f, y)) / rows);
                _uv.Add(U(r.X0, r.Y0)); _uv.Add(U(r.X1, r.Y0)); _uv.Add(U(r.X1, r.Y1)); _uv.Add(U(r.X0, r.Y1)); for (int k = 0; k < 4; k++) { _nor.Add(n); _look.Add(new Vector4(alpha, rough, 0, 0)); _dye.Add(dye); }
                bool ok = Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0; _idx.Add(i); _idx.Add(ok ? i + 1 : i + 2); _idx.Add(ok ? i + 2 : i + 1); _idx.Add(i); _idx.Add(ok ? i + 2 : i + 3); _idx.Add(ok ? i + 3 : i + 2);
            }
            public int Count => _pos.Count; private Mesh _live;
            /// <summary>Some com um pedaço da malha solta.</summary>
            public void Wipe(int from, int to) { if (_live == null) return; for (int i = from; i < to; i++) _pos[i] = _pos[from]; _live.SetVertices(_pos); }
            public Mesh Bake(bool live = false)
            {
                var m = new Mesh { name = "sujeira", hideFlags = HideFlags.DontSave, indexFormat = _pos.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(_pos); m.SetNormals(_nor); m.SetUVs(0, _uv); m.SetUVs(3, _look); m.SetColors(_dye); m.SetTriangles(_idx, 0); m.RecalculateTangents(); m.RecalculateBounds(); if (live) _live = m; m.UploadMeshData(!live); return m;
            }
        }
    }
}
