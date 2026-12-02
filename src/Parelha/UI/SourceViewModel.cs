using System.ComponentModel;
using Parelha.Capture;
using Parelha.Layout;
using Parelha.Resources;
using Parelha.Settings;

namespace Parelha.UI;

/// <summary>Linha da lista de fontes: estado atualizado por timer + ajustes (encaixe e recorte) editáveis.</summary>
public sealed class SourceViewModel : INotifyPropertyChanged
{
    private const double MaxCropTotal = 90;   // soma esquerda+direita (ou topo+base) em %; sobra ≥ 10% da imagem

    private readonly Action _onSettingsChanged;
    private string _stateText = "";
    private string _details = "";
    private int _fitIndex;
    private double _cropLeft, _cropTop, _cropRight, _cropBottom;

    public SourceViewModel(CaptureSource source, Action onSettingsChanged)
    {
        Source = source;
        _onSettingsChanged = onSettingsChanged;
    }

    public CaptureSource Source { get; }
    public string Title => Source.Window.Title;
    public string ProcessName => Source.Window.ProcessName;

    public string StateText
    {
        get => _stateText;
        private set => SetText(ref _stateText, value, nameof(StateText));
    }

    public string Details
    {
        get => _details;
        private set => SetText(ref _details, value, nameof(Details));
    }

    /// <summary>0 = Ajustar, 1 = Preencher, 2 = Esticar (distorce).</summary>
    public int FitIndex
    {
        get => _fitIndex;
        set
        {
            if (_fitIndex == value)
                return;
            _fitIndex = value;
            Changed(nameof(FitIndex));
            ApplySettings();
        }
    }

    public double CropLeft
    {
        get => _cropLeft;
        set => SetCrop(ref _cropLeft, Math.Min(value, MaxCropTotal - _cropRight), nameof(CropLeft));
    }

    public double CropRight
    {
        get => _cropRight;
        set => SetCrop(ref _cropRight, Math.Min(value, MaxCropTotal - _cropLeft), nameof(CropRight));
    }

    public double CropTop
    {
        get => _cropTop;
        set => SetCrop(ref _cropTop, Math.Min(value, MaxCropTotal - _cropBottom), nameof(CropTop));
    }

    public double CropBottom
    {
        get => _cropBottom;
        set => SetCrop(ref _cropBottom, Math.Min(value, MaxCropTotal - _cropTop), nameof(CropBottom));
    }

    public SlotSettings ToSlot() => new()
    {
        FitIndex = _fitIndex,
        CropLeft = _cropLeft,
        CropTop = _cropTop,
        CropRight = _cropRight,
        CropBottom = _cropBottom
    };

    public void Apply(SlotSettings s)
    {
        FitIndex = Math.Clamp(s.FitIndex, 0, 2);
        CropLeft = s.CropLeft;
        CropRight = s.CropRight;
        CropTop = s.CropTop;
        CropBottom = s.CropBottom;
    }

    public void ResetCrop()
    {
        _cropLeft = _cropTop = _cropRight = _cropBottom = 0;
        Changed(nameof(CropLeft));
        Changed(nameof(CropTop));
        Changed(nameof(CropRight));
        Changed(nameof(CropBottom));
        ApplySettings();
    }

    public void Refresh()
    {
        var state = Source.RefreshState();
        StateText = SourceStateText.Of(state, Source.ErrorMessage);

        double since = Source.Fps.SecondsSinceLast;
        string sinceText = double.IsPositiveInfinity(since) ? "—" : $"{since:0.0} s";
        Details = $"{Source.Width}×{Source.Height}  ·  {Source.Fps.Fps:0.0} FPS  ·  último quadro há {sinceText}";
    }

    private void SetCrop(ref double field, double value, string name)
    {
        value = Math.Clamp(value, 0, 45);
        if (Math.Abs(field - value) < 0.0001)
            return;
        field = value;
        Changed(name);
        ApplySettings();
    }

    private void ApplySettings()
    {
        var crop = new NormRect(
            _cropLeft / 100,
            _cropTop / 100,
            1 - (_cropLeft + _cropRight) / 100,
            1 - (_cropTop + _cropBottom) / 100);

        var fit = _fitIndex switch
        {
            1 => FitMode.Fill,
            2 => FitMode.Stretch,
            _ => FitMode.Fit
        };
        Source.Settings = new SourceSettings(fit, crop);
        _onSettingsChanged();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetText(ref string field, string value, string name)
    {
        if (field == value)
            return;
        field = value;
        Changed(name);
    }

    private void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
