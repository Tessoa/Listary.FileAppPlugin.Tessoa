using System;
using System.Globalization;
using System.Threading.Tasks;
using Listary.FileAppPlugin.Tessoa;
using Microsoft.Extensions.Logging;

namespace Listary.FileAppPlugin.Tessoa.FileDialog
{
    /// <summary>
    /// One tessoa file dialog.
    ///
    /// <para>
    ///   The dialog can hold several tabs, but whatever the user confirms comes from the tab in
    ///   front, so that is the only tab offered to Listary. A jump moves that tab in place, the
    ///   way clicking a folder inside the dialog does. In a Save As dialog the file name typed so
    ///   far stays, and keyboard focus stays in the name box.
    /// </para>
    /// </summary>
    public class TessoaDialogWindow : IFileWindow
    {
        /// <summary>
        /// File application API level at which tessoa answers for its file dialog and lets a tab
        /// level request move it. A process below this would not find the dialog among its
        /// windows and would open the folder in a main window instead.
        /// </summary>
        internal const int DialogApi = 3;

        private readonly IFileAppPluginHost _host;
        private readonly TessoaLauncher _launcher;

        public IntPtr Handle { get; }

        internal int ProcessId { get; }

        internal IFileAppPluginHost Host => _host;

        internal TessoaDialogWindow(IFileAppPluginHost host, IntPtr hWnd, int processId, TessoaLauncher launcher)
        {
            _host = host;
            Handle = hWnd;
            ProcessId = processId;
            _launcher = launcher;
        }

        public Task<IFileTab> GetCurrentTab()
        {
            PluginLog.Trace(_host?.Logger, "GetCurrentTab(dialog {Handle})", Handle);
            return Task.FromResult<IFileTab>(new TessoaDialogTab(this));
        }

        /// <summary>
        /// Whether a process that answered <c>query-tabs</c> with <paramref name="list"/> can move
        /// its file dialog. <c>null</c> is an older tessoa that does not list tabs at all.
        /// </summary>
        internal static bool CanMoveDialog(TabList list) => list != null && list.Api >= DialogApi;

        /// <summary>
        /// Move the dialog to <paramref name="path"/>, or to the parent folder of
        /// <paramref name="path"/> with it selected.
        /// </summary>
        /// <remarks>
        /// Every way this can fail ends in "the dialog did not move": the window is gone, tessoa
        /// is too old to know its dialog, or the request was turned down. None of them falls back
        /// to opening the folder somewhere else. The user is looking at the dialog, and a new tab
        /// in a main window behind it would look like nothing happened.
        /// </remarks>
        internal async Task<bool> Open(string path, bool select)
        {
            if (!Win32Utils.Exists(Handle))
            {
                PluginLog.Trace(_host?.Logger, "Open(dialog {Handle}) -> the dialog is gone", Handle);
                return false;
            }
            TabList list = await TessoaQuery.GetTabs(ProcessId, Handle);
            if (!CanMoveDialog(list))
            {
                _host?.Logger?.LogWarning(
                    "[tessoa] The running tessoa cannot move its file dialog. Update tessoa to use Quick Switch in it.");
                return false;
            }
            string scope = "--in-tab=" + Handle.ToInt64().ToString(CultureInfo.InvariantCulture);
            PluginLog.Trace(_host?.Logger, "Open(dialog {Handle}, select: {Select}, {Scope})", Handle, select, scope);
            return await _launcher.Open(path, select, scope, retryWithoutScope: false);
        }
    }
}
