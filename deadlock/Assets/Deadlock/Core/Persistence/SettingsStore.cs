using System;

namespace Deadlock.Core
{
    /// <summary>Validação, leitura e gravação de GameSettings.</summary>
    public static class SettingsStore
    {
        public const int SettingsVersion = 2;
        private const string Key = "settings";

        /// <summary>Faixas aceitas; a tela de configurações usa as mesmas.</summary>
        public const float MinResolution = 0.5f, MaxResolution = 1, MinFov = 60, MaxFov = 100, MinSensitivity = 0.1f, MaxSensitivity = 4;
        /// <summary>Limite de FPS: 0 (livre) ou dentro desta faixa.</summary>
        public const int MinFpsLimit = 30, MaxFpsLimit = 500;

        public static GameSettings DefaultSettings() => new GameSettings();

        /// <summary>Campo ausente ou estragado fica no padrão; o resto do arquivo continua valendo.</summary>
        public static GameSettings Parse(string raw)
        {
            var s = new GameSettings();
            var d = Json.ParseObject(raw);
            if (d == null || !d.Number("version", out double version) || version != SettingsVersion) return s;
            float F(string key, float now) => d.Number(key, out double v) ? (float)v : now;
            bool B(string key, bool now) => d.Bool(key, out bool v) ? v : now;
            int I(string key, int now) => d.Number(key, out double v) ? (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, Math.Floor(v))) : now;
            if (Names.TryParse(d.Text("quality"), out QualityTier quality)) s.Quality = quality;
            if (Names.TryParse(d.Text("mode"), out PerfMode mode)) s.Mode = mode;
            if (Names.TryParse(d.Text("detail"), out DetailLevel detail)) s.Detail = detail;
            // Até a versão com níveis, "shadows" era ligado ou desligado.
            if (Names.TryParse(d.Text("shadows"), out ShadowLevel shadows)) s.Shadows = shadows; else if (!B("shadows", true)) s.Shadows = ShadowLevel.Off;
            if (Names.TryParse(d.Text("weather"), out WeatherLevel weather)) s.Weather = weather;
            if (Names.TryParse(d.Text("textures"), out TextureLevel textures)) s.Textures = textures;
            s.DynamicWeather = B("dynamicWeather", s.DynamicWeather); s.Reflections = B("reflections", s.Reflections); s.LensDrops = B("lensDrops", s.LensDrops);
            if (Names.TryParse(d.Text("language"), out Language language)) s.Language = language;
            s.FpsLimit = I("fpsLimit", s.FpsLimit); s.VSync = B("vSync", s.VSync);
            s.Resolution = F("resolution", s.Resolution); s.AutoResolution = B("autoResolution", s.AutoResolution);
            s.Width = I("width", 0); s.Height = I("height", 0); s.Fullscreen = B("fullscreen", s.Fullscreen);
            s.ReduceEffects = B("reduceEffects", s.ReduceEffects); s.Blood = B("blood", s.Blood);
            s.Fov = F("fov", s.Fov); s.Sensitivity = F("sensitivity", s.Sensitivity); s.InvertY = B("invertY", s.InvertY);
            s.VolMaster = F("volMaster", s.VolMaster); s.VolSfx = F("volSfx", s.VolSfx); s.VolAmbience = F("volAmbience", s.VolAmbience); s.VolUi = F("volUi", s.VolUi); s.VolMusic = F("volMusic", s.VolMusic);
            s.Subtitles = B("subtitles", s.Subtitles); s.Minimap = B("minimap", s.Minimap); s.ShowFps = B("showFps", s.ShowFps);
            s.Bindings = d.Text("bindings") ?? "";
            return Validate(s);
        }

        /// <summary>Traz tudo para dentro das faixas, no próprio objeto, e o devolve. Teclas que não são um JSON de objeto são descartadas.</summary>
        public static GameSettings Validate(GameSettings s)
        {
            var d = new GameSettings();
            float In(float v, float min, float max, float other) => float.IsNaN(v) ? other : Mathx.Clamp(v, min, max);
            s.Version = SettingsVersion;
            if (!Enum.IsDefined(typeof(QualityTier), s.Quality)) s.Quality = d.Quality;
            if (!Enum.IsDefined(typeof(PerfMode), s.Mode)) s.Mode = d.Mode;
            if (!Enum.IsDefined(typeof(DetailLevel), s.Detail)) s.Detail = d.Detail;
            if (!Enum.IsDefined(typeof(ShadowLevel), s.Shadows)) s.Shadows = d.Shadows;
            if (!Enum.IsDefined(typeof(WeatherLevel), s.Weather)) s.Weather = d.Weather;
            if (!Enum.IsDefined(typeof(TextureLevel), s.Textures)) s.Textures = d.Textures;
            if (!Enum.IsDefined(typeof(Language), s.Language)) s.Language = d.Language;
            s.FpsLimit = s.FpsLimit <= 0 ? 0 : Math.Max(MinFpsLimit, Math.Min(MaxFpsLimit, s.FpsLimit));
            s.Resolution = In(s.Resolution, MinResolution, MaxResolution, d.Resolution);
            // Sem largura ou altura plausível vale a da tela.
            if (s.Width < 320 || s.Height < 200 || s.Width > 16384 || s.Height > 16384) s.Width = s.Height = 0;
            s.Fov = In(s.Fov, MinFov, MaxFov, d.Fov); s.Sensitivity = In(s.Sensitivity, MinSensitivity, MaxSensitivity, d.Sensitivity);
            s.VolMaster = In(s.VolMaster, 0, 1, d.VolMaster); s.VolSfx = In(s.VolSfx, 0, 1, d.VolSfx); s.VolAmbience = In(s.VolAmbience, 0, 1, d.VolAmbience);
            s.VolUi = In(s.VolUi, 0, 1, d.VolUi); s.VolMusic = In(s.VolMusic, 0, 1, d.VolMusic);
            if (string.IsNullOrEmpty(s.Bindings) || Json.ParseObject(s.Bindings) == null) s.Bindings = "";
            return s;
        }

        public static string Write(GameSettings s) => Json.Write(new JsonObject
        {
            ["version"] = SettingsVersion, ["quality"] = Names.Of(s.Quality), ["mode"] = Names.Of(s.Mode), ["fpsLimit"] = s.FpsLimit, ["vSync"] = s.VSync,
            ["resolution"] = s.Resolution, ["autoResolution"] = s.AutoResolution, ["width"] = s.Width, ["height"] = s.Height, ["fullscreen"] = s.Fullscreen,
            ["detail"] = Names.Of(s.Detail), ["shadows"] = Names.Of(s.Shadows), ["weather"] = Names.Of(s.Weather), ["textures"] = Names.Of(s.Textures), ["dynamicWeather"] = s.DynamicWeather, ["reflections"] = s.Reflections, ["lensDrops"] = s.LensDrops,
            ["reduceEffects"] = s.ReduceEffects, ["blood"] = s.Blood, ["fov"] = s.Fov, ["sensitivity"] = s.Sensitivity, ["invertY"] = s.InvertY,
            ["volMaster"] = s.VolMaster, ["volSfx"] = s.VolSfx, ["volAmbience"] = s.VolAmbience, ["volUi"] = s.VolUi, ["volMusic"] = s.VolMusic,
            ["subtitles"] = s.Subtitles, ["minimap"] = s.Minimap, ["showFps"] = s.ShowFps, ["language"] = Names.Of(s.Language), ["bindings"] = s.Bindings,
        });

        /// <summary>first é verdadeiro quando nada foi gravado ainda: aí o nível gráfico é sugerido pela placa.</summary>
        public static GameSettings Load(ISaveStore store, out bool first)
        {
            string raw = Storage.Read(store, Key);
            first = raw == null;
            return Parse(raw);
        }
        /// <summary>Falso quando não foi possível gravar.</summary>
        public static bool Store(ISaveStore store, GameSettings s) => Storage.Write(store, Key, Write(s));
    }
}
