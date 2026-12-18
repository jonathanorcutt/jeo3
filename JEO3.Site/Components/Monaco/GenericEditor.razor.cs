using System.Diagnostics;
using BlazorMonaco.Editor;
using JEO3.Site.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace JEO3.Site.Dashboard
{
    public partial class GenericEditor : IDisposable
    {
        #region Properties
        [Inject] private WSWorkspace W { get; set; }
        [Inject] private IJSRuntime JS { get; set; }
        [Parameter] public string Id { get; set; } = $"txtQueryEditor-{Guid.NewGuid()}";
        [Parameter] public MonacoLanguageType DefaultLanguage { get; set; } = MonacoLanguageType.CSharp;
        [Parameter] public string Title { get; set; } = string.Empty;
        [Parameter] public string DefaultText { get; set; } = string.Empty;
        [Parameter] public bool DefaultTextAscii { get; set; } = true;
        [Parameter] public EventCallback EditorInitialized { get; set; }
        [Parameter] public bool ReadOnly { get; set; }
        [Parameter] public int FontSize { get; set; } = 14;
        [Parameter] public int ChangeDebounceMs { get; set; } = 300;
        [Parameter] public EventCallback<string> TextChanged { get; set; }
        [Parameter] public EventCallback<bool> FullScreenChanged { get; set; }
        [Parameter] public EventCallback<bool> MinimizeChanged { get; set; }
        [Parameter] public bool ShowMinimizeButton { get; set; }
        [Parameter] public string Height { get; set; } = "300px";
        [Parameter] public bool StartMinimized { get; set; }
        private bool _minimized;
        private bool _needsLayout;

        private StandaloneCodeEditor editor;
        private ElementReference editorDiv;
        private bool _isDisposed;
        private bool _editorReady = false;
        private CancellationTokenSource _changeCts;
        private bool _lastReadOnly;
        private int _lastFontSize;
        private MonacoLanguageType _lastLanguage;
        public bool IsReady => _editorReady && !_isDisposed;
        #endregion

        #region Initialization
        protected override void OnInitialized()
        {
            W.OnDashboardStateChanged += HandleStateChanged;
            _lastReadOnly = ReadOnly;
            _lastFontSize = FontSize;
            _lastLanguage = DefaultLanguage;
            _minimized = StartMinimized;
        }
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!_needsLayout || !IsReady) return;
            _needsLayout = false;
            await SafeInvoke(async () => { await editor.Layout(); return true; });
        }
        private async Task HandleMinimizedChanged(bool minimized)
        {
            _minimized = minimized;
            _needsLayout = !minimized;
            if (MinimizeChanged.HasDelegate)
            {
                await MinimizeChanged.InvokeAsync(minimized);
            }
        }

        protected override async Task OnParametersSetAsync()
        {
            if (!IsReady) return;

            if (_lastLanguage != DefaultLanguage)
            {
                _lastLanguage = DefaultLanguage;
                await UpdateEditorLanguage(DefaultLanguage);
            }
            if (_lastReadOnly != ReadOnly)
            {
                _lastReadOnly = ReadOnly;
                await SetReadOnly(ReadOnly);
            }
            if (_lastFontSize != FontSize)
            {
                _lastFontSize = FontSize;
                await ChangeTextSize(FontSize);
            }
        }
        private async void HandleStateChanged()
        {
            if (_isDisposed) return;
            try
            {
                await InvokeAsync(StateHasChanged);
            }
            catch (ObjectDisposedException) { }
            catch (JSDisconnectedException) { }
        }
        public void Dispose()
        {
            _isDisposed = true;
            _changeCts?.Cancel();
            _changeCts?.Dispose();
            if (W != null)
            {
                W.OnDashboardStateChanged -= HandleStateChanged;
            }
        }
        #endregion

        #region Monaco Editor
        private StandaloneEditorConstructionOptions EditorOptions(StandaloneCodeEditor editor)
            => MonacoHelpers.EditorOptions(editor, DefaultLanguage, DefaultText, DefaultTextAscii);
        private async Task OnEditorInitialized()
        {
            _editorReady = true;

            if (W.UI.Appearance?.IsMonacoThemeSet == false)
            {
                await ApplyAs400Theme();
            }

            // NEW - honor initial parameters
            if (ReadOnly) await SetReadOnly(true);

            if (EditorInitialized.HasDelegate)
            {
                await EditorInitialized.InvokeAsync();
            }

            await InvokeAsync(StateHasChanged);
        }
        private async Task OnEditorContentChanged(ModelContentChangedEvent e)
        {
            if (_isDisposed || !TextChanged.HasDelegate) return;

            _changeCts?.Cancel();
            _changeCts = new CancellationTokenSource();
            var token = _changeCts.Token;

            try
            {
                await Task.Delay(ChangeDebounceMs, token);
                string text = await GetText();
                if (!token.IsCancellationRequested) await TextChanged.InvokeAsync(text);
            }
            catch (TaskCanceledException) { }
        }
        public async Task UpdateEditorQuery(string query)
        {
            try
            {
                if (!_editorReady) return;
                await editor.SetValue(query);
            }
            catch (TaskCanceledException)
            {
                Debug.WriteLine("// Monaco hit the interop timeout block due to the engine load,  swallow it safely so the thread survives");
            }
        }
        public async Task UpdateEditorLanguage(MonacoLanguageType language)
        {
            try
            {
                if (!_editorReady) return;
                DefaultLanguage = language;
                _lastLanguage = language;

                TextModel model = await editor.GetModel();
                await BlazorMonaco.Editor.Global.SetModelLanguage(JS, model, ToMonacoLanguageId(language));
                await editor.UpdateOptions(new EditorUpdateOptions() { });
            }
            catch (TaskCanceledException)
            {
                Debug.WriteLine("// Monaco hit the interop timeout block due to the engine load,  swallow it safely so the thread survives");
            }
        }
        private static string ToMonacoLanguageId(MonacoLanguageType language) => language.ToString().ToLowerInvariant() switch
        {
            "csharp" => "csharp",
            "javascript" => "javascript",
            "typescript" => "typescript",
            "sql" => "sql",
            "json" => "json",
            "xml" => "xml",
            "html" => "html",
            "css" => "css",
            "markdown" => "markdown",
            "plaintext" or "text" => "plaintext",
            var other => other
        };
        public async Task ApplySqlTheme()
        {
            TextModel model = await editor.GetModel();

            await BlazorMonaco.Editor.Global.SetModelLanguage(JS, model, "sql");

            // Apply options dynamically
            await editor.UpdateOptions(new EditorUpdateOptions
            {
                AutomaticLayout = true,
                Minimap = new EditorMinimapOptions { Enabled = false },
                FontSize = 11,
                FontFamily = "Consolas",
                Scrollbar = new EditorScrollbarOptions
                {
                    Vertical = "visible",
                    Horizontal = "visible"
                },
                Theme = "vs",
                LineNumbers = "on",
                MouseWheelZoom = true,
                CodeLens = true,
                RenderLineHighlight = "all",
                Guides = new GuidesOptions() { Indentation = true },
                ScrollBeyondLastLine = false
            });
        }
        private async Task ApplyAs400Theme()
        {
            var as400Theme = new MonacoThemeData
            {
                Base = "vs-dark",
                Inherit = true,
                Colors = new Dictionary<string, string>
            {
                { "editor.background", "#000000" },
                { "editor.foreground", "#00FF00" },
                { "editorCursor.foreground", "#00FF00" },
                { "editor.lineHighlightBackground", "#000000" }
            },
                Rules = new List<MonacoTokenRule>
            {
                new MonacoTokenRule { Token = "", Foreground = "00FF00" }
            }
            };

            // Define the theme payload in JS and force the switch
            await JS.InvokeVoidAsync("monacoInterop.defineAndSetTheme", "as400", as400Theme);
        }
        private async Task OnThemeChange(SqlEditorTheme sqlEditorTheme)
        {
            if (!W.UI.Appearance.IsSchemaLoaded) { return; }

            if (sqlEditorTheme == SqlEditorTheme.AS400)
            {
                await ApplyAs400Theme();
            }
            else if (sqlEditorTheme == SqlEditorTheme.Light)
            {
                await ApplySqlTheme();
            }
        }
        private async Task ChangeTextSize(int? newSize)
        {
            if (editor == null) return;
            int? _currentFontSize = 14;

            // Capture the exact vertical pixel scroll position
            double savedScrollTop = await editor.GetScrollTop();

            // Apply the updated font size options
            _currentFontSize = newSize;
            await editor.UpdateOptions(new EditorUpdateOptions() { FontSize = _currentFontSize });
        }
        #endregion

        #region Public API
        public async Task<string> GetText()
        {
            if (!IsReady) return string.Empty;
            return await SafeInvoke(() => editor.GetValue()) ?? string.Empty;
        }
        public async Task SetText(string text) => await UpdateEditorQuery(text ?? string.Empty);
        public async Task Clear() => await UpdateEditorQuery(string.Empty);
        public async Task FocusEditor()
        {
            if (!IsReady) return;
            await SafeInvoke(async () => { await editor.Focus(); return true; });
        }
        public async Task SetReadOnly(bool readOnly)
        {
            if (!IsReady) return;
            ReadOnly = readOnly;
            _lastReadOnly = readOnly;
            await SafeInvoke(async () => { await editor.UpdateOptions(new EditorUpdateOptions { ReadOnly = readOnly }); return true; });
        }
        public async Task FormatDocument()
        {
            if (!IsReady) return;
            await SafeInvoke(async () => { await editor.Trigger("jeo3", "editor.action.formatDocument", null); return true; });
        }
        public async Task CopyToClipboard()
        {
            string text = await GetText();
            if (text.Length == 0) return;
            await JS.InvokeVoidAsync("navigator.clipboard.writeText", text);
        }
        // Shared guard for interop calls so the timeout swallow lives in one place
        private async Task<T> SafeInvoke<T>(Func<Task<T>> call)
        {
            try
            {
                return await call();
            }
            catch (TaskCanceledException)
            {
                Debug.WriteLine("// Monaco hit the interop timeout block due to the engine load,  swallow it safely so the thread survives");
                return default;
            }
            catch (JSDisconnectedException)
            {
                return default;
            }
        }
        #endregion

        #region Toggle Full Screen
        private async Task HandleTitlebarFullscreenChanged(bool isFullscreen)
        {
            W.UI.Appearance.IsPaneFullScreenQueryEditor = isFullscreen;

            if (FullScreenChanged.HasDelegate)
                await FullScreenChanged.InvokeAsync(isFullscreen);

            if (IsReady)
                await SafeInvoke(async () =>
                {
                    await editor.Layout();
                    return true;
                });
        }
        #endregion
    }
}