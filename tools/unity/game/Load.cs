using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Threading.Tasks; using Deadlock.Core; using Deadlock.Game; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Tempo de carga por etapa, em Play Mode. Ex.: ed.sh script run --file ../tools/unity/game/Load.cs --entry Load.Run --args '["C:/tmp/carga.txt","city,market",2]'.</summary>
public static class Load
{
    static GameHost H => GameHost.I; static readonly CultureInfo C = CultureInfo.InvariantCulture;
    /// <summary>Cada etapa de Stage.Build pelo progresso que ela devolve ao terminar.</summary>
    static string Step(float p) => p <= 0.1f ? "modelos" : p <= 0.3f ? "sólidos" : p <= 0.35f ? "colisores" : p < 0.85f ? "objetos" : p < 0.86f ? "luzes" : p < 0.88f ? "entorno" : p < 0.91f ? "sujeira" : p < 0.94f ? "espera da luz" : "fim da luz";

    public static string Run(string file, string levels, int rounds) { File.WriteAllText(file, ""); Go(file, levels.Split(','), rounds); return "medindo"; }
    static async void Go(string file, string[] levels, int rounds)
    {
        void Say(string s) => File.AppendAllText(file, s + "\n");
        try
        {
            for (int n = 0; n < rounds; n++) foreach (string id in levels)
            {
                // Só o cenário, etapa por etapa: tempo dentro da etapa e, à parte, o dos quadros entre elas.
                H.LeaveGame(); H.S.Ui.ShowMenu(); await Resources.UnloadUnusedAssets(); GC.Collect(); await Awaitable.WaitForSecondsAsync(2); var level = Setups.Level(id); var clock = Stopwatch.StartNew(); var stage = Stage.Create(H.transform, level); var steps = stage.Build();
                var spent = new Dictionary<string, double>(); var idle = new Dictionary<string, double>(); var count = new Dictionary<string, int>(); double worst = 0; string slow = "";
                while (true)
                {
                    double a = clock.Elapsed.TotalSeconds; bool more = steps.MoveNext(); double b = clock.Elapsed.TotalSeconds; string k = more ? Step(steps.Current) : "fim da luz"; spent[k] = spent.GetValueOrDefault(k) + b - a; count[k] = count.GetValueOrDefault(k) + 1; if (b - a > worst) { worst = b - a; slow = k; }
                    if (!more) break; await Awaitable.NextFrameAsync(); idle[k] = idle.GetValueOrDefault(k) + clock.Elapsed.TotalSeconds - b;
                }
                Say(string.Format(C, "{0} volta {1}: cenário {2:0.0} s; {3}; maior passo {4:0.00} s ({5}); {6} sólidos, {7} objetos, {8} lâmpadas", id, n + 1, clock.Elapsed.TotalSeconds, string.Join("; ", spent.Select(p => string.Format(C, "{0} {1:0.00} s + quadros {2:0.00} s em {3}", p.Key, p.Value, idle.GetValueOrDefault(p.Key), count[p.Key]))), worst, slow, level.Solids.Count, level.Props.Count, level.Lights.Count));
                // A conta da luz sozinha: dentro da carga ela roda junto das outras etapas e só aparece o que sobra.
                clock.Restart(); Light(level, stage.Bounds); Say(string.Format(C, "{0} volta {1}: só a luz rebatida {2:0.0} s", id, n + 1, clock.Elapsed.TotalSeconds));
                UnityEngine.Object.Destroy(stage.gameObject); await Awaitable.NextFrameAsync(); await Resources.UnloadUnusedAssets(); GC.Collect(); await Awaitable.WaitForSecondsAsync(2);
                // A carga inteira, como o jogador vê; as regras rodam em paralelo com o cenário.
                GameHost.Seed = 7; GameHost.Player = () => new Robot(); var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = level.Index; s.PerTeam = s.Rivals = 8;
                clock.Restart(); await Task.Run(() => Setups.Begin(s, level, 7)); double rules = clock.Elapsed.TotalSeconds; clock.Restart(); H.StartMatch(s);
                // Marcos vistos de fora: quando o cenário começa, quando a partida é criada e quando libera.
                double staged = 0, run = 0, long_ = 0, last = 0; int frames = 0;
                while (!H.Ready && clock.Elapsed.TotalSeconds < 120)
                {
                    await Awaitable.NextFrameAsync(); double t = clock.Elapsed.TotalSeconds; frames++; long_ = Math.Max(long_, t - last); last = t;
                    if (staged == 0 && H.transform.Find("Cenário " + id) != null) staged = t; if (run == 0 && H.Run != null) run = t;
                }
                Say(string.Format(C, "{0} volta {1}: partida inteira {2:0.0} s; só as regras {3:0.0} s; até o cenário {5:0.0} s, cenário e regras {6:0.0} s, preparo {7:0.0} s; {8} quadros, o maior de {9:0.00} s{4}", id, n + 1, clock.Elapsed.TotalSeconds, rules, H.Ready ? "" : "; NÃO ficou pronta", staged, run - staged, clock.Elapsed.TotalSeconds - run, frames, long_));
            }
            H.LeaveGame(); H.S.Ui.ShowMenu(); Say("FIM");
        }
        catch (Exception e) { Say("ERRO " + e); }
    }

    static void Light(LevelDef level, Bounds area)
    {
        var type = typeof(Stage).Assembly.GetType("Deadlock.Game.Bounce", true); var light = Activator.CreateInstance(type, level, area);
        ((Task)type.GetField("_work", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(light)).Wait();
    }
}
