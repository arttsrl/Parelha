using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Parelha.Capture;
using Parelha.Diagnostics;
using Parelha.Layout;
using Parelha.Rendering;
using Parelha.Resources;
using Parelha.Settings;

namespace Parelha.UI;

public partial class MainWindow : Window
{
    private sealed record LayoutOption(LayoutKind Kind, string Name)
    {
        public override string ToString() => Name;
    }

    // Ordem da lista: os que funcionam melhor para vídeo 16:9 primeiro (blocos largos);
    // os lado a lado ficam por último (blocos altos e estreitos achatam/deformam o vídeo).
    private static readonly LayoutOption[] LayoutOptions =
    {
        new(LayoutKind.TwoStacked, Strings.LayoutTwoStacked),
        new(LayoutKind.ThreeStacked, Strings.LayoutThreeStacked),
        new(LayoutKind.FourStacked, Strings.LayoutFourStacked),
        new(LayoutKind.ThreeFeatured, Strings.LayoutThreeFeatured),
        new(LayoutKind.Grid2x2, Strings.LayoutGrid2x2),
        new(LayoutKind.TwoSideBySide, Strings.LayoutTwoSideBySide),
        new(LayoutKind.ThreeSideBySide, Strings.LayoutThreeSideBySide)
    };

    private readonly CompositionState _composition = new();
    private readonly ObservableCollection<SourceViewModel> _rows = new();
    private readonly DispatcherTimer _statusTimer;
    private readonly DispatcherTimer _saveTimer;
    private readonly AppSettings _settings;
    private List<SlotSettings> _slotMemory;
    private string _lastSaved = "";
    private bool _hideNotice;
    private GraphicsDevice? _gfx;
    private SourceManager? _manager;
    private PreviewRenderer? _renderer;
    private string _notice = "";

    public MainWindow()
    {
        InitializeComponent();

        Title = Strings.AppTitle;
        WindowsLabel.Text = Strings.WindowsLabel;
        RefreshButton.Content = Strings.Refresh;
        AddButton.Content = Strings.AddSource;
        LayoutLabel.Text = Strings.LayoutLabel;
        SourcesLabel.Text = Strings.SourcesLabel;
        FullscreenButton.Content = Strings.Fullscreen;
        NoticeButton.Content = Strings.NoticeButton;
        UpdateButton.Content = Strings.UpdateButton;
        UpdateButton.ToolTip = Strings.UpdateHint;
        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        VersionText.Text = $"{Strings.VersionLabel} {version?.Major}.{version?.Minor}.{version?.Build}";
        SourceList.ItemsSource = _rows;

        // Restaura o que foi salvo: layout, divisões e (por posição) encaixe/recorte das fontes.
        _settings = SettingsStore.Load();
        _slotMemory = _settings.Slots.ToList();
        _hideNotice = _settings.HideStartupNotice;

        LayoutCombo.ItemsSource = LayoutOptions;
        var saved = LayoutOptions.FirstOrDefault(o => o.Kind == _settings.Layout) ?? LayoutOptions[0];
        LayoutCombo.SelectedItem = saved;                               // aplica as divisões padrão do layout…
        _composition.Restore(saved.Kind, _settings.ValidSplits());      // …e depois as salvas
        _lastSaved = SettingsStore.Serialize(Snapshot());

        Preview.Editor = new LayoutEditor(_composition, () => _renderer?.RequestRender());

        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _statusTimer.Tick += (_, _) => UpdateStatus();
        _statusTimer.Start();

        // Salva sozinho (a cada 3 s, só se algo mudou), para não perder ajustes se o app fechar de repente.
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _saveTimer.Tick += (_, _) => SaveIfChanged();
        _saveTimer.Start();

        Preview.HandleReady += OnPreviewHandleReady;
        RefreshWindowList();
    }

    private void OnPreviewHandleReady(IntPtr hwnd)
    {
        try
        {
            _gfx = GraphicsDevice.Create();
            _manager = new SourceManager(_gfx);
            _renderer = new PreviewRenderer(_gfx, _manager, _composition, hwnd);
        }
        catch (Exception ex)
        {
            _notice = $"{Strings.StateError}: {ex.Message}";
        }
    }

    private void RefreshWindowList()
    {
        var selected = (WindowList.SelectedItem as WindowInfo)?.Handle;
        var windows = WindowEnumerator.GetCapturableWindows();
        WindowList.ItemsSource = windows;
        if (selected is not null)
            WindowList.SelectedItem = windows.FirstOrDefault(w => w.Handle == selected);
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => RefreshWindowList();

    private void LayoutCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LayoutCombo.SelectedItem is LayoutOption option)
        {
            _composition.SetKind(option.Kind);
            _renderer?.RequestRender();
        }
    }

    private SourceViewModel NewRow(CaptureSource source) =>
        new(source, () => _renderer?.RequestRender());

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (_manager is null)
            return;

        if (WindowList.SelectedItem is not WindowInfo window)
        {
            _notice = Strings.SelectWindowFirst;
            return;
        }

        switch (_manager.Add(window, out var source))
        {
            case AddResult.Added:
                var row = NewRow(source!);
                _rows.Add(row);
                int slot = _rows.Count - 1;
                if (slot < _slotMemory.Count)
                    row.Apply(_slotMemory[slot]);   // ajustes salvos para esta posição
                _notice = "";
                EnsureLayoutFits();
                break;
            case AddResult.LimitReached:
                _notice = Strings.LimitReached;
                break;
            case AddResult.AlreadyAdded:
                _notice = Strings.AlreadyAdded;
                break;
        }
    }

    /// <summary>Se há mais fontes que blocos no layout atual, troca para um layout adequado à quantidade.</summary>
    private void EnsureLayoutFits()
    {
        int count = _rows.Count;
        if (LayoutDefinition.BlockCount(_composition.Layout.Kind) >= count)
            return;

        var wanted = count switch
        {
            <= 2 => LayoutKind.TwoStacked,
            3 => LayoutKind.ThreeFeatured,
            _ => LayoutKind.Grid2x2
        };
        LayoutCombo.SelectedItem = LayoutOptions.First(o => o.Kind == wanted);
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_manager is null || RowOf(sender) is not { } row)
            return;

        DebugTrace.Log($"Remover: {row.Title}");
        _manager.Remove(row.Source);
        _rows.Remove(row);
        _renderer?.RequestRender();
    }

    private void ReplaceButton_Click(object sender, RoutedEventArgs e)
    {
        if (_manager is null || RowOf(sender) is not { } row)
            return;

        if (WindowList.SelectedItem is not WindowInfo window)
        {
            _notice = Strings.SelectWindowFirst;
            return;
        }

        var result = _manager.Replace(row.Source, window, out var replacement);
        if (result == AddResult.Added)
        {
            var newRow = NewRow(replacement!);
            newRow.Apply(row.ToSlot());   // trocar a janela mantém o encaixe e o recorte daquela posição
            _rows[_rows.IndexOf(row)] = newRow;
            _notice = "";
        }
        else if (result == AddResult.AlreadyAdded)
        {
            _notice = Strings.AlreadyAdded;
        }
    }

    private void MoveUpButton_Click(object sender, RoutedEventArgs e) => MoveRow(sender, -1);

    private void MoveDownButton_Click(object sender, RoutedEventArgs e) => MoveRow(sender, +1);

    private void MoveRow(object sender, int delta)
    {
        if (_manager is null || RowOf(sender) is not { } row)
            return;

        int index = _rows.IndexOf(row);
        if (_manager.Move(row.Source, delta))
        {
            _rows.Move(index, index + delta);
            _renderer?.RequestRender();
        }
    }

    private FullscreenWindow? _fullscreen;

    private void FullscreenButton_Click(object sender, RoutedEventArgs e) => EnterFullscreen();

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        bool ctrlF = e.Key == System.Windows.Input.Key.F
                     && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control;
        if (e.Key == System.Windows.Input.Key.F11 || ctrlF)
        {
            EnterFullscreen();
            e.Handled = true;
        }
    }

    /// <summary>Abre o mosaico em tela cheia no monitor onde a janela principal está.</summary>
    private void EnterFullscreen()
    {
        if (_fullscreen is not null || _gfx is null || _manager is null || _renderer is null)
            return;

        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var info = new Interop.NativeMethods.MONITORINFO { Size = System.Runtime.InteropServices.Marshal.SizeOf<Interop.NativeMethods.MONITORINFO>() };
        var monitor = Interop.NativeMethods.MonitorFromWindow(hwnd, Interop.NativeMethods.MONITOR_DEFAULTTONEAREST);
        if (!Interop.NativeMethods.GetMonitorInfoW(monitor, ref info))
            return;

        _composition.ShowDividers = false;   // divisórias só no modo edição
        _renderer.Paused = true;             // a janela principal fica por baixo; não precisa desenhar

        _fullscreen = new FullscreenWindow(_gfx, _manager, _composition, info.Monitor);
        _fullscreen.Closed += (_, _) =>
        {
            _fullscreen = null;
            _composition.ShowDividers = true;
            if (_renderer is not null)
                _renderer.Paused = false;
            _renderer?.RequestRender();
            Activate();
        };
        _fullscreen.Show();
        _fullscreen.Activate();
    }

    private void ResetCropButton_Click(object sender, RoutedEventArgs e) => RowOf(sender)?.ResetCrop();

    private static SourceViewModel? RowOf(object sender) =>
        (sender as FrameworkElement)?.DataContext as SourceViewModel;

    private void UpdateStatus()
    {
        foreach (var row in _rows)
            row.Refresh();

        var lines = new List<string>();
        if (_notice != "")
            lines.Add(_notice);

        int blocks = LayoutDefinition.BlockCount(_composition.Layout.Kind);
        if (_rows.Count > blocks)
            lines.Add(Strings.SourcesDontFit);

        if (_renderer is not null)
        {
            lines.Add($"{Strings.RenderFps}: {_renderer.RenderFps.Fps:0.0}");
            if (_renderer.ErrorMessage is { } err)
                lines.Add($"Render: {err}");
        }

        lines.Add(Strings.LayoutDragHint);
        StatusText.Text = string.Join("\n", lines);
    }

    /// <summary>Estado atual a guardar. Posições sem fonte ativa mantêm o que já estava salvo.</summary>
    private AppSettings Snapshot()
    {
        var slots = _rows.Select(r => r.ToSlot()).ToList();
        for (int i = slots.Count; i < _slotMemory.Count; i++)
            slots.Add(_slotMemory[i]);
        _slotMemory = slots;

        var layout = _composition.Layout;
        return new AppSettings
        {
            Layout = layout.Kind,
            Splits = layout.Splits,
            Slots = slots,
            HideStartupNotice = _hideNotice
        };
    }

    /// <summary>Mostra o aviso importante (oclusão do Chrome). Aparece em toda abertura até o usuário marcar "não mostrar".</summary>
    private void ShowNotice()
    {
        var notice = new NoticeWindow(_hideNotice) { Owner = this };
        notice.ShowDialog();
        _hideNotice = notice.DontShowAgain;
        SaveIfChanged();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (!_hideNotice)
            ShowNotice();
    }

    private void NoticeButton_Click(object sender, RoutedEventArgs e) => ShowNotice();

    /// <summary>Abre a página de versões no navegador padrão. O próprio Parelha não faz nenhum acesso à internet.</summary>
    private void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Strings.UpdateUrl) { UseShellExecute = true });
        }
        catch
        {
            _notice = Strings.UpdateOpenFailed + Strings.UpdateUrl;
        }
    }

    private void SaveIfChanged()
    {
        string json = SettingsStore.Serialize(Snapshot());
        if (json == _lastSaved)
            return;

        SettingsStore.Save(json);
        _lastSaved = json;
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        SaveIfChanged();
        _saveTimer.Stop();
        _statusTimer.Stop();
        _fullscreen?.Close();
        _renderer?.Dispose();
        _manager?.Dispose();
        _gfx?.Dispose();
    }
}
