using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using Deadlock.Core;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Deadlock.Render
{
    /// <summary>
    /// Prepara na placa, na tela de carregamento, os estados de desenho gravados em partida: o primeiro tiro não espera a compilação.
    /// API experimental: sem arquivo, com arquivo de outra API gráfica ou com qualquer falha, o jogo abre igual, só sem o preparo.
    /// Os arquivos saem do Bench (-benchtrace), um por nível gráfico.
    /// </summary>
    public sealed class StateWarmer
    {
        /// <summary>Pasta dos arquivos, só trocada pela medição.</summary>
        public static string Folder;
        /// <summary>Desliga o preparo, só para a medição.</summary>
        public static bool Off;
        /// <summary>Estados por lote: cada lote é um trabalho fora da linha principal.</summary>
        private const int Batch = 48;

        /// <summary>O que foi feito, para a medição.</summary>
        public string Note { get; private set; } = "não rodou";
        public bool Busy { get; private set; }

        private GraphicsStateCollection _set; private JobHandle _job; private QualityTier? _tier; private bool _hold;

        public static string PathOf(string folder, QualityTier tier) => Path.Combine(folder, tier + ".graphicsstate");

        /// <summary>Um lote por quadro. Nível já preparado nesta execução não repete.</summary>
        public IEnumerator Run(QualityTier tier)
        {
            _hold = false; if (Busy || Off || Application.isEditor || _tier == tier && _set == null) yield break;
            var clock = Stopwatch.StartNew(); if (_tier != tier && !Open(tier)) yield break;
            Busy = true; long read = clock.ElapsedMilliseconds; int before = -1;
            while (!_hold && Next(ref before)) { while (!_job.IsCompleted) yield return null; if (!Finish()) break; }
            Busy = false; if (_set == null) yield break;
            Note = $"{tier}: {_set.completedWarmupCount} de {_set.totalGraphicsStateCount} estados, {_set.variantCount} variantes, leitura {read} ms, total {clock.ElapsedMilliseconds} ms"; if (!_hold) Drop();
        }

        /// <summary>A partida vai começar: o que faltar fica para o próximo carregamento.</summary>
        public void Hold() => _hold = true;

        public void Close() { Finish(); Drop(); Busy = false; }

        private bool Open(QualityTier tier)
        {
            Drop(); _tier = tier;
            try
            {
                string path = PathOf(Folder ?? Path.Combine(Application.streamingAssetsPath, "States"), tier); if (!File.Exists(path)) { Note = "sem arquivo"; return false; }
                // Sem compilação em paralelo a Unity cairia no aquecimento antigo, que trava a tela.
                if (!SystemInfo.supportsParallelPSOCreation) { Note = "placa sem compilação em paralelo"; return false; }
                _set = new GraphicsStateCollection(); if (_set.LoadFromFile(path) && _set.graphicsDeviceType == SystemInfo.graphicsDeviceType && _set.totalGraphicsStateCount > 0) return true;
                Note = $"arquivo não serve ({_set.graphicsDeviceType}, {_set.totalGraphicsStateCount} estados)";
            }
            catch (Exception e) { Fail(e); }
            Drop(); return false;
        }

        // Falso quando acabou, ou quando o lote anterior não andou.
        private bool Next(ref int before)
        {
            try { int done = _set.completedWarmupCount; if (_set.isWarmedUp || done == before) return false; before = done; _job = _set.WarmUpProgressively(Batch); JobHandle.ScheduleBatchedJobs(); return true; }
            catch (Exception e) { Fail(e); Drop(); return false; }
        }

        private bool Finish() { try { _job.Complete(); _job = default; return true; } catch (Exception e) { Fail(e); Drop(); return false; } }
        private void Fail(Exception e) { Note = "falhou: " + e.Message; Debug.Log("Preparo de shaders ignorado: " + e.Message); }
        private void Drop() { if (_set != null) Object.Destroy(_set); _set = null; }
    }
}
