using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Interior do Edifício Relógio (Avenida): móveis no lugar, sem fechar passagem.</summary>
    public class CityRoomsTests
    {
        private ArenaSurvey _s;
        [OneTimeSetUp] public void Load() => _s = new ArenaSurvey(Levels.All().First(l => l.Id == "city"), null, ArenaRules.Get("city"));

        private static readonly (string Name, Vec3 P)[] Rooms =
        {
            ("porta da frente", new Vec3(18, 0.14f, -10.5f)), ("recepção", new Vec3(14.8f, 0.14f, -15.5f)), ("saguão", new Vec3(20.8f, 0.14f, -16)), ("porta oeste", new Vec3(11.2f, 0.14f, -21)), ("porta interna", new Vec3(15, 0.14f, -18.6f)), ("porta leste", new Vec3(25, 0.14f, -20)),
            ("porta sul", new Vec3(22, 0.14f, -29)), ("expedição", new Vec3(20.4f, 0.14f, -27.6f)), ("corredor das estantes", new Vec3(18, 0.14f, -27.9f)), ("escritório", new Vec3(13.9f, 0.14f, -23.4f)),
            ("alto da escada", new Vec3(23.4f, 3.85f, -21.2f)), ("redação", new Vec3(15.4f, 3.85f, -17.5f)), ("janelas da frente", new Vec3(19.8f, 3.85f, -10.2f)), ("sala do rádio", new Vec3(14.6f, 3.85f, -26.8f)), ("copa", new Vec3(23, 3.85f, -27.6f)),
        };

        [Test]
        public void TodoAmbienteSeAlcancaDosDoisLadosDaRua()
        {
            var bad = new List<string>();
            foreach (var from in new[] { new Vec3(0, 0, 0), new Vec3(22, 0, -32) }) foreach (var (name, p) in Rooms) if (_s.Nav.FindPath(from, p).Count == 0 || !_s.Nav.Walkable(p)) bad.Add(name);
            Assert.That(bad, Is.Empty);
        }
        [Test] public void TodoItemSeAlcanca() => Assert.That(_s.Level.Pickups.Where(k => _s.Nav.FindPath(new Vec3(0, 0, 0), k.P).Count == 0).Select(k => $"{k.Kind} {k.P}"), Is.Empty);

        private static bool Inside(string s) { var m = System.Text.RegularExpressions.Regex.Match(s, @"\((-?[\d.,]+), (-?[\d.]+), (-?[\d.]+)\)"); if (!m.Success) return true; float F(int i) => float.Parse(m.Groups[i].Value.Trim(','), System.Globalization.CultureInfo.InvariantCulture); return F(1) > 10 && F(1) < 26 && F(3) > -30 && F(3) < -9; }
        [Test] public void NadaFicaSobreposto() => Assert.That(_s.Overlaps().Where(Inside), Is.Empty);
        [Test] public void NadaFlutua() => Assert.That(_s.Floating().Where(Inside), Is.Empty);
        [Test] public void NenhumPisoPiscaComOutro() => Assert.That(_s.Flicker().Where(Inside), Is.Empty);
        [Test] public void HaObjetosQueQuebramEmCadaAndar()
        {
            foreach (float y in new[] { 0.14f, 3.85f }) Assert.That(_s.Level.Props.Count(p => p.P.X > 10 && p.P.X < 26 && p.P.Z > -30 && p.P.Z < -9 && p.P.Y >= y && p.P.Y < y + 3 && Breakable.Get(p.Id) != null), Is.GreaterThan(20));
        }
    }
}
