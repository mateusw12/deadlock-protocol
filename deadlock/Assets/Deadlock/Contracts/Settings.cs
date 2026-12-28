namespace Deadlock.Core
{
    /// <summary>Teto de memória de vídeo do jogo inteiro: Low 0,85 GB, Medium 1,7 GB, High 2,6 GB, Ultra 4 GB.</summary>
    public enum QualityTier { Low, Medium, High, Ultra }
    /// <summary>Quality trava em 60 FPS e prioriza imagem estável. Performance solta o limite e deixa a resolução cair para manter a taxa.</summary>
    public enum PerfMode { Quality, Performance }
    /// <summary>A que distância os objetos perdem detalhe, por cima do que o nível gráfico já define.</summary>
    public enum DetailLevel { Low, Normal, High }
    /// <summary>Quanto a chuva, a neve e a névoa se detalham; Auto segue o nível gráfico. Só muda o desenho, nunca as regras.</summary>
    public enum WeatherLevel { Auto, Low, Medium, High, Ultra }
    /// <summary>Nitidez, distância e suavidade das sombras; Auto segue o nível gráfico.</summary>
    public enum ShadowLevel { Auto, Off, Low, Medium, High, Ultra }
    /// <summary>Tamanho, memória e nitidez de lado das texturas; Auto segue o nível gráfico.</summary>
    public enum TextureLevel { Auto, Low, Medium, High, Ultra }
    public enum Language { Pt, En }

    /// <summary>Configurações do jogador. Só dados: gravar, ler e validar fica no Core; aplicar, em Render, Audio e Game.</summary>
    public sealed class GameSettings
    {
        public int Version = 2;
        public QualityTier Quality = QualityTier.Medium;
        public PerfMode Mode = PerfMode.Quality;
        /// <summary>Só no modo Performance; 0 é sem limite.</summary>
        public int FpsLimit = 0;
        public bool VSync = false;
        /// <summary>Fração da resolução da tela (0,5 a 1). Com AutoResolution, é o teto.</summary>
        public float Resolution = 1f;
        public bool AutoResolution = true;
        public int Width, Height; public bool Fullscreen = true;
        public DetailLevel Detail = DetailLevel.Normal; public bool Reflections = true;
        public ShadowLevel Shadows = ShadowLevel.Auto; public WeatherLevel Weather = WeatherLevel.Auto; public TextureLevel Textures = TextureLevel.Auto;
        /// <summary>Desligado, o tempo não muda no meio da partida.</summary>
        public bool DynamicWeather = true;
        /// <summary>Chuva e neve na câmera em primeira pessoa.</summary>
        public bool LensDrops = true;
        /// <summary>Menos clarões, tremor e raios.</summary>
        public bool ReduceEffects; public bool Blood = true;
        public float Fov = 75f, Sensitivity = 1f; public bool InvertY;
        public float VolMaster = 0.8f, VolSfx = 0.9f, VolAmbience = 0.6f, VolUi = 0.6f, VolMusic = 0.5f;
        public bool Subtitles, Minimap = true, ShowFps; public Language Language = Language.Pt;
        /// <summary>Teclas trocadas, no JSON de SaveBindingOverridesAsJson do Input System; vazio é o padrão.</summary>
        public string Bindings = "";
        public GameSettings Clone() => (GameSettings)MemberwiseClone();
    }
}
