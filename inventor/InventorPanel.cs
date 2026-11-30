using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
// NOTE: no "using Inventor;" — Inventor.Path/Inventor.File collide with System.IO. The one interop
// type used here (Application) is referenced as global::Inventor.Application.

namespace Forge.Inventor
{
    /// <summary>
    /// Forge panel hosted in an Inventor DockableWindow. Hosts THE shared bundle (solidworks/panel.html —
    /// never forked) in WebView2. SCAFFOLD: loads the bundle; the intent
    /// bridge (panel → Tier-2/canonical tools) is the porting work that follows first build-green.
    /// The SW add-in's ForgePanel is the reference implementation for the bridge shape.
    /// </summary>
    public class InventorPanel : UserControl
    {
        private readonly global::Inventor.Application _app;
        private WebView2 _web;

        public InventorPanel(global::Inventor.Application app)
        {
            _app = app;
            Dock = DockStyle.Fill;
            Load += OnLoad;
        }

        private async void OnLoad(object sender, EventArgs e)
        {
            try
            {
                _web = new WebView2 { Dock = DockStyle.Fill };
                Controls.Add(_web);
                await _web.EnsureCoreWebView2Async();

                // The shared bundle sits next to the DLL (csproj links ..\solidworks\panel.html in).
                string dir = Path.GetDirectoryName(GetType().Assembly.Location);
                string html = !string.IsNullOrEmpty(dir) ? Path.Combine(dir, "panel.html") : null;
                if (!string.IsNullOrEmpty(html) && File.Exists(html))
                    _web.CoreWebView2.Navigate(new UriBuilder { Scheme = Uri.UriSchemeFile, Host = string.Empty, Path = html }.Uri.AbsoluteUri);
                else
                    _web.CoreWebView2.NavigateToString("<html><body style=\"font-family:sans-serif;padding:24px\"><h2>Forge panel bundle not found</h2><p>Expected panel.html next to the add-in DLL" + (string.IsNullOrEmpty(html) ? "." : ": " + html) + "</p></body></html>");

                // TODO(port): wire the bridge — window.chrome.webview messages → intent pipeline.
                // SW reference: solidworks/ForgePanel.cs. Bridge shape:
                // only the postMessage shim differs per host; the bundle is not forked.
            }
            catch (Exception ex)
            {
                // A panel that can't init must say so in the add-in, not crash Inventor.
                System.Diagnostics.Debug.WriteLine(ex);
                try
                {
                    if (_web != null && _web.CoreWebView2 != null)
                        _web.CoreWebView2.NavigateToString("<html><body style=\"font-family:sans-serif;padding:24px\"><h2>Forge panel failed to load</h2><p>Check that WebView2 Runtime is installed, then restart Inventor.</p></body></html>");
                    else
                    {
                        Controls.Clear();
                        Controls.Add(new Label { Dock = DockStyle.Fill, Padding = new Padding(24), Text = "Forge panel unavailable — WebView2 initialization failed. Install the WebView2 Runtime and restart Inventor." });
                    }
                }
                catch { }
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            try
            {
                if (_web != null)
                    _web.Dispose();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
            }
            finally
            {
                _web = null;
                base.OnHandleDestroyed(e);
            }
        }
    }
}
