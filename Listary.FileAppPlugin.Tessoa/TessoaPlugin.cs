using System;
using System.Threading.Tasks;

namespace Listary.FileAppPlugin.Tessoa
{
    /// <summary>
    /// Listary file application plugin for tessoa.
    ///
    /// <para>
    ///   tessoa is a file manager, so its windows act as a source of opened folders (Quick Switch
    ///   reads from them) rather than as Quick Switch targets. The one exception is the window
    ///   tessoa shows in place of the system Open and Save As dialogs: that window is a file
    ///   dialog, and the companion plugin <c>Tessoa.FileDialog</c> binds it. This plugin leaves
    ///   it alone, so each window has exactly one role.
    /// </para>
    /// </summary>
    public class TessoaPlugin : IFileAppPlugin, IOpenFolder, IOpenFolderAndSelectFile
    {
        private IFileAppPluginHost _host;
        private TessoaLauncher _launcher;

        public bool IsOpenedFolderProvider => true;

        public bool IsQuickSwitchTarget => false;

        public bool IsSharedAcrossApplications => false;

        public SearchBarType SearchBarType => SearchBarType.Floating;

        public Task<bool> Initialize(IFileAppPluginHost host)
        {
            _host = host;
            _launcher = new TessoaLauncher(host.Logger);
            return Task.FromResult(true);
        }

        // Application level: where the folder lands is tessoa's call. It reuses an open tab when
        // there is one and opens a new tab otherwise. The window- and tab-level interfaces on
        // TessoaWindow and TessoaTab name the exact target instead.
        public Task<bool> OpenFolder(string path) => OpenAtApplicationLevel(path, select: false);

        public Task<bool> OpenFolderAndSelectFile(string path) => OpenAtApplicationLevel(path, select: true);

        private Task<bool> OpenAtApplicationLevel(string path, bool select)
        {
            PluginLog.Trace(_host?.Logger, "Open(application, select: {Select})", select);
            return _launcher.Open(path, select);
        }

        public IFileWindow BindFileWindow(IntPtr hWnd)
        {
            var window = Win32Utils.TessoaWindow(hWnd);
            if (window == null)
            {
                return null;
            }
            var (processId, path) = window.Value;

            _launcher.RememberExecutable(path);

            // tessoa's file dialog belongs to the file dialog plugin. Binding it here as well
            // would make it a Quick Switch source, and a jump would go to a new tab in a main
            // window instead of the dialog.
            if (Win32Utils.IsPickerWindow(hWnd))
            {
                PluginLog.Trace(_host?.Logger, "BindFileWindow({Handle}) -> file dialog, left to Tessoa.FileDialog", hWnd);
                return null;
            }

            PluginLog.Trace(_host?.Logger, "BindFileWindow({Handle}) -> pid {ProcessId}",
                            hWnd, processId);
            return new TessoaWindow(_host, hWnd, processId, _launcher);
        }
    }
}
