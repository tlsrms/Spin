using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Spin.Rhythm
{
    public static class MapFileStore
    {
        public const long MaximumAudioBytes = 256L * 1024 * 1024;
        public const int MaximumAudioSeconds = 1200;
        private const long MaximumJsonBytes = 32L * 1024 * 1024;
        public static string Root => Path.Combine(Application.persistentDataPath, "CustomMaps");

        public static SpinMapDocument Read(string path, out string audioPath)
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Length > MaximumJsonBytes) throw new IOException("Map file is missing or too large.");
            SpinMapDocument map;
            try { map = JsonUtility.FromJson<SpinMapDocument>(File.ReadAllText(file.FullName, Encoding.UTF8)); }
            catch (ArgumentException error) { throw new IOException("Invalid map JSON.", error); }
            if (map == null) throw new IOException("Map is empty.");
            if (!map.TryValidate(out string problem)) throw new IOException(problem);
            if (!SpinMapDocument.IsAudioFileName(map.audioFile)) throw new IOException("Map has no valid audio filename.");
            audioPath = Path.Combine(file.DirectoryName, map.audioFile);
            CheckAudioFile(audioPath);
            return map;
        }

        public static void CheckAudioFile(string path)
        {
            var file = new FileInfo(path);
            if (!SpinMapDocument.IsAudioFileName(file.Name) || !file.Exists || file.Length == 0 || file.Length > MaximumAudioBytes)
                throw new IOException("Choose a WAV, OGG or MP3 file smaller than 256 MB.");
        }

        public static string Save(SpinMapDocument document, AudioClip clip, string sourceAudioPath, out string savedAudioPath,
            string destination = null)
        {
            if (!document.TryValidate(out string problem)) throw new IOException(problem);
            if (clip == null || clip.length <= 0 || clip.length > MaximumAudioSeconds)
                throw new IOException("Choose an audio clip between 0 and 20 minutes.");
            destination = Path.GetFullPath(destination ?? Path.Combine(Root, document.id, "map.json"));
            if (!string.Equals(Path.GetExtension(destination), ".json", StringComparison.OrdinalIgnoreCase))
                throw new IOException("Save the map as a JSON file.");
            string folder = Path.GetDirectoryName(destination);
            Directory.CreateDirectory(folder);
            string audioPath;
            bool reuse = !string.IsNullOrEmpty(sourceAudioPath)
                && string.Equals(Path.GetDirectoryName(Path.GetFullPath(sourceAudioPath)), Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase);
            if (reuse)
            {
                CheckAudioFile(sourceAudioPath);
                audioPath = sourceAudioPath;
            }
            else
            {
                string extension = string.IsNullOrEmpty(sourceAudioPath) ? ".wav" : Path.GetExtension(sourceAudioPath).ToLowerInvariant();
                audioPath = Path.Combine(folder, "audio-" + Guid.NewGuid().ToString("N") + extension);
                string stagingAudio = audioPath + ".tmp";
                try
                {
                    if (string.IsNullOrEmpty(sourceAudioPath)) WriteWave(stagingAudio, clip);
                    else { CheckAudioFile(sourceAudioPath); File.Copy(sourceAudioPath, stagingAudio, false); }
                    File.Move(stagingAudio, audioPath);
                }
                finally { if (File.Exists(stagingAudio)) File.Delete(stagingAudio); }
            }
            var saved = document.Copy();
            saved.audioFile = Path.GetFileName(audioPath);
            string staging = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                string json = JsonUtility.ToJson(saved, true);
                if (Encoding.UTF8.GetByteCount(json) > MaximumJsonBytes) throw new IOException("Map JSON exceeds 32 MB.");
                File.WriteAllText(staging, json, new UTF8Encoding(false));
                if (File.Exists(destination)) File.Replace(staging, destination, destination + ".bak");
                else File.Move(staging, destination);
            }
            finally { if (File.Exists(staging)) File.Delete(staging); }
            // shortcut: old audio versions remain for backup recovery, add pruning when map storage needs it.
            savedAudioPath = audioPath;
            return destination;
        }

        private static void WriteWave(string path, AudioClip clip)
        {
            long bytes = (long)clip.samples * clip.channels * 2;
            if (clip.channels < 1 || clip.channels > 2 || bytes + 44 > MaximumAudioBytes)
                throw new IOException("WAV export supports mono/stereo clips up to 256 MB.");
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write((int)bytes + 36);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
                writer.Write((short)1); writer.Write((short)clip.channels);
                writer.Write(clip.frequency); writer.Write(clip.frequency * clip.channels * 2);
                writer.Write((short)(clip.channels * 2)); writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write((int)bytes);
                var samples = new float[4096 * clip.channels];
                var encoded = new byte[samples.Length * 2];
                for (int frame = 0; frame < clip.samples; frame += 4096)
                {
                    if (!clip.GetData(samples, frame)) throw new IOException("Audio is not readable. Load a local audio file instead.");
                    int count = Math.Min(4096, clip.samples - frame) * clip.channels;
                    for (int index = 0; index < count; index++)
                    {
                        float sample = samples[index];
                        if (float.IsNaN(sample) || float.IsInfinity(sample)) sample = 0;
                        short pcm = (short)Math.Round(Mathf.Clamp(sample, -1f, 1f) * 32767);
                        encoded[index * 2] = (byte)pcm;
                        encoded[index * 2 + 1] = (byte)(pcm >> 8);
                    }
                    writer.Write(encoded, 0, count * 2);
                }
            }
        }
    }
}
