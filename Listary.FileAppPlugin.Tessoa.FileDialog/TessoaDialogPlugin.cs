using System;
using System.Threading.Tasks;
using Listary.FileAppPlugin.Tessoa;

namespace Listary.FileAppPlugin.Tessoa.FileDialog
{
    /// <summary>
    /// Listary file application plugin for tessoa's file dialog.
    ///
    /// <para>
    ///   tessoa can take over the system Open and Save As dialogs. Once it does, the dialog an
    ///   application shows is a tessoa window, and Listary no longer recognizes it as a file
    ///   dialog. This plugin hands it back to Listary as one, so Quick Switch can move it: the
    ///   Quick Switch hotkey, automatic Quick Switch, and picking a folder in the search bar
    ///   attached to the dialog.
    /// </para>
    /// <para>
    ///   The SDK decides "file manager or file dialog" once per plugin, not per window, and the
    ///   two need opposite answers. tessoa's main windows are a Quick Switch source and must not
    ///   be moved when the user switches away; the dialog is a target. Hence a second plugin,
    ///   the same split Listary uses for WinRAR's extract dialog. The dialog is told apart by its
    ///   window class (<see cref="Win32Utils.PickerWindowClass"/>), which tessoa sets when it
    ///   creates the window, so binding never has to wait for tessoa to publish anything.
    /// </para>
    /// </summary>
    public class TessoaDialogPlugin : IFileAppPlugin
    {
        private IFileAppPluginHost _host;
        private TessoaLauncher _launcher;

        public bool IsOpenedFolderProvider => false;

        public bool IsQuickSwitchTarget => true;

        public bool IsSharedAcrossApplications => false;

        public SearchBarType SearchBarType => SearchBarType.Fixed;

        public Task<bool> Initialize(IFileAppPluginHost host)
        {
            _host = host;
            _launcher = new TessoaLauncher(host.Logger);
            return Task.FromResult(true);
        }

        public IFileWindow BindFileWindow(IntPtr hWnd)
        {
            var window = Win32Utils.TessoaWindow(hWnd);
            if (window == null || !Win32Utils.IsPickerWindow(hWnd))
            {
                return null;
            }
            var (processId, path) = window.Value;
            _launcher.RememberExecutable(path);

            PluginLog.Trace(_host?.Logger, "BindFileWindow({Handle}) -> file dialog, pid {ProcessId}",
                            hWnd, processId);
            return new TessoaDialogWindow(_host, hWnd, processId, _launcher);
        }
    }
}
