using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Spin.Rhythm
{
    internal static class MapAudioFilePicker
    {
        public static string Open()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(desktop) || !Directory.Exists(desktop))
                desktop = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.OpenFilePanelWithFilters("Choose audio", desktop, new[] { "Audio", "wav,ogg,mp3" });
#elif UNITY_STANDALONE_WIN
            return ShowWindowsDialog("Choose audio", desktop, "Audio files\0*.wav;*.ogg;*.mp3\0\0");
#else
            throw Unsupported();
#endif
        }

        public static string OpenMap(string directory)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.OpenFilePanel("Open map", directory, "json");
#elif UNITY_STANDALONE_WIN
            return ShowWindowsDialog("Open map", directory, "Map files\0*.json\0\0");
#else
            throw Unsupported();
#endif
        }

        public static string SaveMap(string directory, string fileName)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.SaveFilePanel("Save map", directory, Path.GetFileNameWithoutExtension(fileName), "json");
#elif UNITY_STANDALONE_WIN
            return ShowWindowsDialog("Save map", directory, "Map files\0*.json\0\0", fileName);
#else
            throw Unsupported();
#endif
        }

#if !UNITY_EDITOR && !UNITY_STANDALONE_WIN
        // shortcut: native file selection supports Windows players; add platform bindings when shipping other desktop builds.
        private static NotSupportedException Unsupported() => new NotSupportedException("File selection is available in the Unity Editor and Windows builds.");
#endif

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static string ShowWindowsDialog(string title, string directory, string filter, string fileName = null)
        {
            const int capacity = 32768;
            const int Explorer = 0x00080000, FileMustExist = 0x00001000, PathMustExist = 0x00000800, NoChangeDirectory = 0x00000008;
            const int OverwritePrompt = 0x00000002;
            bool saving = fileName != null;
            string workingDirectory = Directory.GetCurrentDirectory();
            IntPtr buffer = Marshal.AllocHGlobal(capacity * sizeof(char));
            try
            {
                char[] initialFile = ((fileName ?? "") + "\0").ToCharArray();
                Marshal.Copy(initialFile, 0, buffer, initialFile.Length);
                var dialog = new OpenFileName
                {
                    size = Marshal.SizeOf<OpenFileName>(),
                    owner = GetActiveWindow(),
                    filter = filter,
                    filterIndex = 1,
                    file = buffer,
                    maximumFile = capacity,
                    initialDirectory = directory,
                    title = title,
                    defaultExtension = saving ? "json" : null,
                    flags = Explorer | PathMustExist | NoChangeDirectory | (saving ? OverwritePrompt : FileMustExist)
                };
                if (saving ? GetSaveFileName(ref dialog) : GetOpenFileName(ref dialog)) return Marshal.PtrToStringUni(buffer);
                int error = CommDlgExtendedError();
                if (error != 0) throw new IOException("Windows file selection failed (0x" + error.ToString("X") + ").");
                return "";
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
                // The common dialog can change the process directory despite OFN_NOCHANGEDIR.
                if (Directory.GetCurrentDirectory() != workingDirectory) Directory.SetCurrentDirectory(workingDirectory);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            public int size;
            public IntPtr owner, instance;
            public string filter;
            public IntPtr customFilter;
            public int maximumCustomFilter, filterIndex;
            public IntPtr file;
            public int maximumFile;
            public IntPtr fileTitle;
            public int maximumFileTitle;
            public string initialDirectory, title;
            public int flags;
            public short fileOffset, extensionOffset;
            public string defaultExtension;
            public IntPtr customData, hook;
            public string template;
            public IntPtr reserved;
            public int reservedCount, extendedFlags;
        }

        [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOpenFileName(ref OpenFileName dialog);

        [DllImport("comdlg32.dll", EntryPoint = "GetSaveFileNameW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSaveFileName(ref OpenFileName dialog);

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        private static extern int CommDlgExtendedError();

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetActiveWindow();
#endif
    }
}
