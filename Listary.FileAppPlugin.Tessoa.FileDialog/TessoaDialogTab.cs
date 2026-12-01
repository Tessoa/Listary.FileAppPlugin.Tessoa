using System.Threading.Tasks;
using Listary.FileAppPlugin.Tessoa;

namespace Listary.FileAppPlugin.Tessoa.FileDialog
{
    /// <summary>
    /// The tab in front of a tessoa file dialog, resolved by tessoa each time it is asked.
    ///
    /// <para>
    ///   Not pinned to a tab id: the user may switch tabs in the dialog between two Quick Switch
    ///   jumps, and each jump belongs to the tab in front at that moment.
    /// </para>
    /// </summary>
    public class TessoaDialogTab : IFileTab, IGetFolder, IOpenFolder, IOpenFolderAndSelectFile, IOpenFile
    {
        private readonly TessoaDialogWindow _window;

        internal TessoaDialogTab(TessoaDialogWindow window)
        {
            _window = window;
        }

        /// <returns>
        /// The folder the dialog shows, or an empty string when there is none to report, such as
        /// This PC. tessoa answers for its dialog only when asked about that window by handle.
        /// </returns>
        public async Task<string> GetCurrentFolder()
        {
            string folder = await TessoaQuery.GetCurrentFolder(_window.ProcessId, _window.Handle);
            PluginLog.Trace(_window.Host?.Logger, "GetCurrentFolder(dialog {Handle}) -> '{Folder}'",
                            _window.Handle, folder);
            return folder;
        }

        /// <summary>Move the dialog to <paramref name="path"/>. Back returns to where it was.</summary>
        public Task<bool> OpenFolder(string path) => _window.Open(path, select: false);

        public Task<bool> OpenFolderAndSelectFile(string path) => _window.Open(path, select: true);

        /// <summary>
        /// A file picked in the dialog's search bar: move to its folder and select it. The user
        /// still confirms in the dialog; nothing is opened or saved on their behalf.
        /// </summary>
        public Task<bool> OpenFile(string path) => _window.Open(path, select: true);
    }
}
