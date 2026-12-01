using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Listary.FileAppPlugin.Tessoa
{
    internal static class Win32Utils
    {
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint GA_ROOT = 2;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassNameW(IntPtr hWnd, StringBuilder className, int maxCount);

        /// <summary>
        /// Window class of tessoa's file dialog: the window that stands in for the system Open
        /// and Save As dialogs once tessoa has taken them over. tessoa's other windows keep
        /// winit's default class.
        /// </summary>
        /// <remarks>
        /// Mirrors <c>PICKER_WINDOW_CLASS</c> in tessoa's <c>src/pick.rs</c>. Nothing checks that
        /// the two copies agree, so change both together. Older tessoa builds give the file
        /// dialog the default class as well; there it stays with the file manager plugin, as
        /// before.
        /// </remarks>
        internal const string PickerWindowClass = "tessoa.picker";

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageNameW(IntPtr process, uint flags,
                                                              StringBuilder exeName, ref uint size);

        public static int GetProcessId(IntPtr hWnd)
        {
            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            return (int)pid;
        }

        /// <summary>Full path of the executable backing a process, or an empty string.</summary>
        public static string GetProcessPath(int processId)
        {
            IntPtr process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)processId);
            if (process == IntPtr.Zero)
            {
                return string.Empty;
            }
            try
            {
                uint size = 1024;
                var buffer = new StringBuilder((int)size);
                if (QueryFullProcessImageNameW(process, 0, buffer, ref size))
                {
                    return buffer.ToString(0, (int)size);
                }
                return string.Empty;
            }
            finally
            {
                CloseHandle(process);
            }
        }

        /// <summary>Whether <paramref name="hWnd"/> still names a window.</summary>
        public static bool Exists(IntPtr hWnd) => IsWindow(hWnd);

        /// <summary>Whether <paramref name="hWnd"/> is a tessoa file dialog (see <see cref="PickerWindowClass"/>).</summary>
        public static bool IsPickerWindow(IntPtr hWnd)
        {
            var name = new StringBuilder(64);
            return GetClassNameW(hWnd, name, name.Capacity) > 0
                && string.Equals(name.ToString(), PickerWindowClass, StringComparison.Ordinal);
        }

        /// <summary>
        /// The process id and executable path behind a visible, titled, top-level tessoa window,
        /// or <c>null</c> for any other window.
        /// </summary>
        public static (int ProcessId, string Path)? TessoaWindow(IntPtr hWnd)
        {
            if (!IsTopLevelWindow(hWnd))
            {
                return null;
            }
            int processId = GetProcessId(hWnd);
            if (processId == 0)
            {
                return null;
            }
            string path = GetProcessPath(processId);
            if (!path.EndsWith("\\tessoa.exe", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            return (processId, path);
        }

        /// <summary>A visible, titled, top-level window (as opposed to a popup or a child).</summary>
        public static bool IsTopLevelWindow(IntPtr hWnd)
        {
            return GetAncestor(hWnd, GA_ROOT) == hWnd
                && IsWindowVisible(hWnd)
                && GetWindowTextLength(hWnd) > 0;
        }
    }
}
