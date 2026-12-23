using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Deadlock.Audio;
using UnityEditor;
using UnityEngine;

namespace Deadlock.Editor
{
    /// <summary>Regras de importação dos clipes e montagem da AudioLibrary.</summary>
    public sealed class AudioImportRules : AssetPostprocessor
    {
        private const string Clips = "Assets/Deadlock/Audio/Clips/";

        // Subir ao mudar uma regra: o Editor reimporta sozinho.
        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Clips, StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            string id = assetPath.Substring(Clips.Length);
            bool bed = id.StartsWith("Ambience/bed_") || id.StartsWith("Ambience/rain_");
            bool distant = id.StartsWith("Ambience/") && !bed;
            bool tail = id.Contains("_tailin_") || id.Contains("_tailout_");
            bool pcm = id.StartsWith("UI/") || id.Contains("_loop_");

            // Leito e cauda são estéreo; o resto vai em mono para o 3D. Thunder toca solto, mas também cabe em mono.
            importer.forceToMono = !bed && !tail;
            importer.loadInBackground = bed;

            var s = importer.defaultSampleSettings;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = !bed;
            if (bed) { s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f; }
            else if (distant) { s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.5f; }
            else if (tail) { s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.ADPCM; }
            else { s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = pcm ? AudioCompressionFormat.PCM : AudioCompressionFormat.ADPCM; }
            importer.defaultSampleSettings = s;

            // Sem isto o Unity normaliza ao juntar em mono e desfaz o nivelamento por LUFS.
            var so = new SerializedObject(importer);
            var normalize = so.FindProperty("m_Normalize");
            if (normalize != null) { normalize.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var list in new[] { imported, deleted, moved, movedFrom })
                foreach (var path in list)
                    if (path.StartsWith(Clips, StringComparison.Ordinal))
                    {
                        EditorApplication.delayCall -= AudioLibraryBuilder.Build;
                        EditorApplication.delayCall += AudioLibraryBuilder.Build;
                        return;
                    }
        }
    }

    public static class AudioLibraryBuilder
    {
        private const string Root = "Assets/Deadlock/Audio";
        private const string Target = Root + "/Resources/Audio/AudioLibrary.asset";

        [InitializeOnLoadMethod]
        private static void BuildIfMissing() => EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Target)) Build();
        };

        [MenuItem("Deadlock/Audio/Montar biblioteca")]
        public static void Build()
        {
            // Id = caminho sem "_NN.wav".
            var sets = new SortedDictionary<string, SortedList<string, AudioClip>>(StringComparer.Ordinal);
            var number = new Regex(@"^(.*)_\d\d\.wav$");
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Clips" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var m = number.Match(path.Substring(Root.Length + "/Clips/".Length));
                if (!m.Success) continue;
                if (!sets.TryGetValue(m.Groups[1].Value, out var list)) sets[m.Groups[1].Value] = list = new SortedList<string, AudioClip>(StringComparer.Ordinal);
                list[path] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            if (sets.Count == 0) return;

            var entries = new AudioLibrary.Entry[sets.Count];
            int i = 0;
            foreach (var kv in sets)
            {
                var clips = new AudioClip[kv.Value.Count];
                kv.Value.Values.CopyTo(clips, 0);
                entries[i++] = new AudioLibrary.Entry { Id = kv.Key, Clips = clips };
            }

            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(Target);
            if (lib == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Target));
                AssetDatabase.Refresh();
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(lib, Target);
            }
            lib.Entries = entries;
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
            Debug.Log($"AudioLibrary: {entries.Length} sons");
        }
    }
}
