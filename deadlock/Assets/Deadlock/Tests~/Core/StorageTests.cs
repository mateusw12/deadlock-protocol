using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>JSON próprio, configurações e gravação.</summary>
    public class StorageTests
    {
        private sealed class Memory : ISaveStore { public readonly Dictionary<string, string> Data = new Dictionary<string, string>(); public string Read(string key) => Data.TryGetValue(key, out var v) ? v : null; public void Write(string key, string json) => Data[key] = json; }
        private sealed class Broken : ISaveStore { public string Read(string key) => throw new InvalidOperationException(); public void Write(string key, string json) => throw new InvalidOperationException(); }

        [Test] public void JsonIdaEVolta()
        {
            const string raw = "{\"a\":[1,-2.5,1000,true,false,null],\"b\":{\"c\":\"ação \\\"x\\\" \\\\ \\n\"},\"d\":{},\"e\":[]}";
            Assert.That(Json.TryParse(raw, out var v), Is.True);
            Assert.That(Json.Write(v), Is.EqualTo(raw));
            Assert.That(Json.ParseObject(" { \"\\u0061\" : 1e3 } ").Number("a", out double n) ? n : 0, Is.EqualTo(1000));
        }
        [TestCase("{")] [TestCase("{\"a\"}")] [TestCase("{\"a\":}")] [TestCase("[1,]")] [TestCase("{\"a\":1,}")] [TestCase("01")] [TestCase("1.")] [TestCase("-")] [TestCase("+1")] [TestCase("nul")] [TestCase("\"a")] [TestCase("\"\\x\"")] [TestCase("\"\\u12\"")] [TestCase("{} {}")] [TestCase("NaN")] [TestCase("\"a\nb\"")]
        public void JsonInvalidoNaoLancaNemPassa(string raw) => Assert.That(Json.TryParse(raw, out _), Is.False);
        [Test] public void JsonFundoDemaisENumeroEnormeNaoDerrubam()
        {
            Assert.That(Json.TryParse(new string('[', 100_000), out _), Is.False);
            Assert.That(Json.ParseObject("{\"a\":1e999}").Number("a", out _), Is.False);
            foreach (string cut in new[] { "{\"version\":2,\"fov\":80,\"quality\":\"high\"}" }) for (int i = 0; i < cut.Length; i++) Assert.That(Json.TryParse(cut.Substring(0, i), out _), Is.False);
        }

        [Test] public void ConfiguracaoIdaEVolta()
        {
            var s = new GameSettings
            {
                Quality = QualityTier.Ultra, Mode = PerfMode.Performance, FpsLimit = 144, VSync = true, Resolution = 0.85f, AutoResolution = false, Width = 1920, Height = 1080, Fullscreen = false, Detail = DetailLevel.High, Shadows = ShadowLevel.High, Weather = WeatherLevel.Low, Textures = TextureLevel.Ultra, DynamicWeather = false, Reflections = false, LensDrops = false, ReduceEffects = true, Blood = false,
                Fov = 92.5f, Sensitivity = 1.37f, InvertY = true, VolMaster = 0.1f, VolSfx = 0.2f, VolAmbience = 0.3f, VolUi = 0.4f, VolMusic = 0.55f, Subtitles = true, Minimap = false, ShowFps = true, Language = Language.En, Bindings = "{\"bindings\":[]}",
            };
            var store = new Memory();
            Assert.That(SettingsStore.Store(store, s), Is.True);
            var back = SettingsStore.Load(store, out bool first);
            Assert.That(first, Is.False);
            foreach (var f in typeof(GameSettings).GetFields()) Assert.That(f.GetValue(back), Is.EqualTo(f.GetValue(s)), f.Name);
        }
        [Test] public void TodoCampoDaConfiguracaoEGravado()
        {
            // Campo novo em GameSettings sem linha em SettingsStore derruba este teste.
            var d = Json.ParseObject(SettingsStore.Write(new GameSettings()));
            foreach (var f in typeof(GameSettings).GetFields()) Assert.That(d.ContainsKey(char.ToLowerInvariant(f.Name[0]) + f.Name.Substring(1)), Is.True, f.Name);
        }
        [TestCase(null)] [TestCase("")] [TestCase("{")] [TestCase("[]")] [TestCase("7")] [TestCase("{\"version\":1,\"fov\":90}")] [TestCase("{\"version\":2,\"fov\":\"x\",\"quality\":\"max\",\"blood\":\"não\",\"bindings\":\"{\",\"volSfx\":null}")]
        public void ConfiguracaoEstragadaViraPadrao(string raw) => Assert.That(SettingsStore.Write(SettingsStore.Parse(raw)), Is.EqualTo(SettingsStore.Write(new GameSettings())));
        [Test] public void ConfiguracaoForaDaFaixaEAparada()
        {
            var s = SettingsStore.Parse("{\"version\":2,\"resolution\":0.1,\"fov\":500,\"sensitivity\":-1,\"volMaster\":9,\"fpsLimit\":7,\"width\":12,\"height\":99999,\"quality\":\"high\"}");
            Assert.That((s.Resolution, s.Fov, s.Sensitivity, s.VolMaster, s.FpsLimit, s.Width, s.Height, s.Quality), Is.EqualTo((0.5f, 100f, 0.1f, 1f, 30, 0, 0, QualityTier.High)));
        }
        [TestCase("true", ShadowLevel.Auto)] [TestCase("false", ShadowLevel.Off)] [TestCase("\"ultra\"", ShadowLevel.Ultra)] [TestCase("\"x\"", ShadowLevel.Auto)]
        public void SombraAntigaDeLigaEDesligaContinuaValendo(string saved, ShadowLevel want) => Assert.That(SettingsStore.Parse("{\"version\":2,\"shadows\":" + saved + "}").Shadows, Is.EqualTo(want));
        [Test] public void SangueVemLigadoEGuardaAEscolha()
        {
            Assert.That(new GameSettings().Blood, Is.True);
            Assert.That(SettingsStore.Parse("{\"version\":2,\"blood\":false}").Blood, Is.False);
            Assert.That(SettingsStore.Parse("{\"version\":2}").Blood, Is.True);
        }

        [Test] public void PrimeiraVisitaEGravacaoBloqueada()
        {
            SettingsStore.Load(new Memory(), out bool first);
            Assert.That(first, Is.True);
            var bad = new Broken();
            Assert.That(SettingsStore.Store(bad, new GameSettings()) || MatchConfigRules.StoreMatch(bad, new MatchConfig()) || BombConfigRules.StoreBomb(bad, new BombConfig()), Is.False);
            Assert.That((MatchConfigRules.LoadMatch(bad, 5).PerTeam, BombConfigRules.LoadBomb(bad).Side, SettingsStore.Load(bad, out _).Fov), Is.EqualTo((5, Side.Attack, 75f)));
        }
        [Test] public void CadaGravacaoTemASuaChave()
        {
            var m = new Memory();
            SettingsStore.Store(m, new GameSettings { Fov = 90 }); MatchConfigRules.StoreMatch(m, new MatchConfig { PerTeam = 3 }); BombConfigRules.StoreBomb(m, new BombConfig { Level = 2 });
            Assert.That((SettingsStore.Load(m, out _).Fov, MatchConfigRules.LoadMatch(m, 5).PerTeam, BombConfigRules.LoadBomb(m).Level), Is.EqualTo((90f, 3, 2)));
        }
    }
}
