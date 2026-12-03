using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Spin.Rhythm.Editor
{
    public static class SpinMapAssetImporter
    {
        [MenuItem("SPIN/Maps/Import custom map as track asset")]
        private static void Import()
        {
            string source = EditorUtility.OpenFilePanel("Import SPIN map", MapFileStore.Root, "json");
            if (string.IsNullOrEmpty(source)) return;
            string destination = null, importedAudio = null;
            SpinTrack track = null;
            bool completed = false;
            try
            {
                SpinMapDocument map = MapFileStore.Read(source, out string audio);
                destination = EditorUtility.SaveFilePanelInProject("Create track asset", "CustomTrack", "asset",
                    "Choose where to save the track. Then assign it to a level in the stage catalog.");
                if (string.IsNullOrEmpty(destination)) return;
                if (File.Exists(destination)) throw new IOException("Choose a new asset filename to preserve existing tracks.");
                importedAudio = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(destination, null) + "_Audio" + Path.GetExtension(audio));
                File.Copy(audio, importedAudio, false);
                AssetDatabase.ImportAsset(importedAudio, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(importedAudio) as AudioImporter;
                if (importer != null)
                {
                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(importedAudio);
                if (clip == null || clip.length > MapFileStore.MaximumAudioSeconds) throw new IOException("Audio could not be imported or exceeds 20 minutes.");
                // Each new official asset owns its progress, even when importing the same map twice.
                map.id = Guid.NewGuid().ToString("N");
                track = SpinTrack.FromMap(map, clip);
                if (!track.TryValidate(out string error)) throw new IOException(error);
                AssetDatabase.CreateAsset(track, destination);
                AssetDatabase.SaveAssets();
                Selection.activeObject = track;
                EditorGUIUtility.PingObject(track);
                completed = true;
                Debug.Log("SPIN: Imported map as " + destination + ". Assign the track to a SpinLevel to publish it as an official stage.");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorUtility.DisplayDialog("SPIN map import failed", error.Message, "OK");
            }
            finally
            {
                if (!completed)
                {
                    if (track != null)
                    {
                        if (AssetDatabase.Contains(track)) AssetDatabase.DeleteAsset(destination);
                        else UnityEngine.Object.DestroyImmediate(track);
                    }
                    if (!string.IsNullOrEmpty(importedAudio)) AssetDatabase.DeleteAsset(importedAudio);
                }
            }
        }
    }
}
