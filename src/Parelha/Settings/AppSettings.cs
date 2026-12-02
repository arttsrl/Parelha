using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Parelha.Layout;

namespace Parelha.Settings;

/// <summary>Ajustes de uma "posição" de fonte (1ª, 2ª…): encaixe e recorte em %.</summary>
public sealed class SlotSettings
{
    public int FitIndex { get; set; }          // 0 = Ajustar, 1 = Preencher, 2 = Esticar
    public double CropLeft { get; set; }
    public double CropTop { get; set; }
    public double CropRight { get; set; }
    public double CropBottom { get; set; }
}

/// <summary>
/// O que o Parelha lembra entre uma execução e outra: layout, divisões e ajustes por posição de fonte.
/// Não guarda janelas, títulos nem imagens — as janelas mudam a cada sessão, então os ajustes valem por posição.
/// </summary>
public sealed class AppSettings
{
    public LayoutKind Layout { get; set; } = LayoutKind.TwoStacked;
    public double[]? Splits { get; set; }
    public List<SlotSettings> Slots { get; set; } = new();

    /// <summary>true depois que o usuário marca "Não mostrar este aviso novamente".</summary>
    public bool HideStartupNotice { get; set; }

    /// <summary>Divisões válidas para o layout salvo (ou as padrão, se o arquivo estiver estranho).</summary>
    public double[] ValidSplits()
    {
        var splits = LayoutDefinition.DefaultSplits(Layout);
        if (Splits is null || Splits.Length != splits.Length || Splits.Any(v => double.IsNaN(v) || double.IsInfinity(v)))
            return splits;

        for (int i = 0; i < splits.Length; i++)
            splits[i] = LayoutDefinition.Clamp(Layout, splits, i, Splits[i]);
        return splits;
    }
}

/// <summary>Lê/grava o arquivo de configuração em %APPDATA%\Parelha\config.json.</summary>
public static class SettingsStore
{
    private static readonly string Dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Parelha");

    private static readonly string FilePath = Path.Combine(Dir, "config.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new AppSettings();

            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options) ?? new AppSettings();
            if (!Enum.IsDefined(settings.Layout))
                settings.Layout = LayoutKind.TwoStacked;
            settings.Slots = settings.Slots.Take(SourceLimit).ToList();
            return settings;
        }
        catch
        {
            return new AppSettings();   // arquivo corrompido: começa do padrão, sem derrubar o app
        }
    }

    public static string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

    public static void Save(string json)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, FilePath, overwrite: true);   // troca atômica: nunca fica um arquivo pela metade
        }
        catch
        {
            // Não conseguir salvar (disco cheio, permissão…) nunca pode derrubar o app.
        }
    }

    private const int SourceLimit = 4;
}
