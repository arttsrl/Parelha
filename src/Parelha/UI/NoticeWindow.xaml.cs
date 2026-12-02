using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Parelha.Resources;
using Parelha.Tools;

namespace Parelha.UI;

/// <summary>
/// "Aviso importante": como evitar vídeo borrado/parado/preto quando a janela do navegador é coberta.
/// Uma aba por navegador. Só o Chrome foi testado; para ele há um botão que ajusta os atalhos
/// (com confirmação e Desfazer). Para os demais, só tutorial — o Parelha não mexe neles.
/// </summary>
public partial class NoticeWindow : Window
{
    private TextBlock? _chromeStatus;
    private Button? _undoButton;

    public NoticeWindow(bool dontShowAgain)
    {
        InitializeComponent();
        DontShowCheck.IsChecked = dontShowAgain;

        Tabs.Items.Add(Tab(Strings.TabChrome, BuildChromeTab()));
        Tabs.Items.Add(Tab(Strings.TabEdge, BuildChromiumTab(Strings.EdgeHw)));
        Tabs.Items.Add(Tab(Strings.TabBrave, BuildChromiumTab(Strings.BraveHw)));
        Tabs.Items.Add(Tab(Strings.TabOpera, BuildChromiumTab(Strings.OperaHw)));
        Tabs.Items.Add(Tab(Strings.TabFirefox, BuildFirefoxTab()));
        RefreshChromeStatus();
    }

    /// <summary>Valor da caixa "não mostrar novamente" ao fechar.</summary>
    public bool DontShowAgain => DontShowCheck.IsChecked == true;

    // ---------- montagem das abas ----------

    private static TabItem Tab(string header, UIElement content) => new()
    {
        Header = header,
        FontSize = 14,
        Padding = new Thickness(12, 5, 12, 5),
        Content = content
    };

    private static TextBlock Para(string text, double size = 14, string color = "#FF222222", double top = 8) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = (Brush)new BrushConverter().ConvertFromString(color)!,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, top, 0, 0)
    };

    private UIElement OptionsBox()
    {
        var copy = new Button { Content = Strings.NoticeCopy, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        copy.Click += (_, _) => CopyOptions(copy);

        var text = new TextBox
        {
            Text = Strings.NoticeOptions,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            Background = Brushes.Transparent,
            Foreground = (Brush)new BrushConverter().ConvertFromString("#FF9CFF9C")!,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 14,
            BorderThickness = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center
        };

        var dock = new DockPanel();
        DockPanel.SetDock(copy, Dock.Right);
        dock.Children.Add(copy);
        dock.Children.Add(text);

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x11, 0x11, 0x11)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 8, 0, 0),
            Child = dock
        };
    }

    private UIElement BuildChromeTab()
    {
        var apply = new Button { Content = Strings.ChromeApplyButton, Padding = new Thickness(14, 9, 14, 9), FontSize = 15, FontWeight = FontWeights.SemiBold, HorizontalContentAlignment = HorizontalAlignment.Left };
        apply.Click += (_, _) => ChromeShortcutsAction(apply: true);

        _undoButton = new Button { Content = Strings.ChromeUndoButton, Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 8, 0, 0), HorizontalContentAlignment = HorizontalAlignment.Left };
        _undoButton.Click += (_, _) => ChromeShortcutsAction(apply: false);

        _chromeStatus = Para("", 14, "#FF1B5E20", 10);

        var manual = new Expander
        {
            Header = Strings.NoticeManual,
            Margin = new Thickness(0, 14, 0, 0),
            Content = new StackPanel
            {
                Margin = new Thickness(0, 6, 0, 0),
                Children = { Para(Strings.NoticeStep2, 13, "#FF333333", 0), OptionsBox() }
            }
        };

        return new StackPanel
        {
            Children =
            {
                Para(Strings.ChromeIntro, 14, "#FF222222", 0),
                Para(Strings.NoticeStep1, 14),
                new Border { Margin = new Thickness(0, 10, 0, 0), Child = apply },
                _undoButton,
                _chromeStatus,
                Para(Strings.ChromeLimit, 12, "#FF555555", 10),
                Para(Strings.NoticeStep3, 14, "#FF222222", 12),
                manual
            }
        };
    }

    private UIElement BuildChromiumTab(string hardwareAccelText) => new StackPanel
    {
        Children =
        {
            Para(Strings.ChromiumIntro, 14, "#FF222222", 0),
            Para(Strings.ChromiumSteps, 14, "#FF222222", 10),
            OptionsBox(),
            Para(hardwareAccelText, 14, "#FF222222", 12)
        }
    };

    private UIElement BuildFirefoxTab()
    {
        var copy = new Button { Content = Strings.FirefoxCopy, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        copy.Click += (_, _) => CopyText(copy, Strings.FirefoxPref);

        return new StackPanel
        {
            Children =
            {
                Para(Strings.FirefoxIntro, 14, "#FF222222", 0),
                Para(Strings.FirefoxSteps, 14, "#FF222222", 10),
                copy
            }
        };
    }

    // ---------- Chrome: ajustar / desfazer atalhos ----------

    private void RefreshChromeStatus()
    {
        if (_chromeStatus is null)
            return;

        var applied = ChromeLauncher.FindShortcuts().Count(s => s.HasOptions);
        _chromeStatus.Text = applied > 0
            ? string.Format(Strings.ChromeStatusApplied, applied)
            : Strings.ChromeStatusNone;
        if (_undoButton is not null)
            _undoButton.IsEnabled = applied > 0;
    }

    private static string ListShortcuts(IEnumerable<ChromeShortcut> shortcuts) =>
        string.Join("\n", shortcuts.Take(8).Select(s =>
            $"•  {s.DisplayName}  ({new DirectoryInfo(Path.GetDirectoryName(s.Path)!).Name})")) +
        (shortcuts.Count() > 8 ? $"\n…e mais {shortcuts.Count() - 8}" : "");

    private void ChromeShortcutsAction(bool apply)
    {
        if (ChromeLauncher.FindChromePath() is null)
        {
            _chromeStatus!.Text = Strings.ChromeNotFound;
            return;
        }

        var all = ChromeLauncher.FindShortcuts();
        var targets = all.Where(s => s.HasOptions != apply).ToList();   // aplicar: os sem opções; desfazer: os com opções
        if (apply && all.Count == 0)
        {
            _chromeStatus!.Text = Strings.ChromeNoShortcuts;
            return;
        }

        if (targets.Count == 0)
        {
            RefreshChromeStatus();
            return;
        }

        string message = string.Format(apply ? Strings.ConfirmApply : Strings.ConfirmUndo, ListShortcuts(targets));
        if (MessageBox.Show(this, message, Strings.NoticeBanner, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        var result = apply ? ChromeLauncher.Apply(targets) : ChromeLauncher.Undo(targets);
        string failed = result.Failed > 0 ? string.Format(Strings.ChromeFailedSuffix, result.Failed) : "";
        string done = string.Format(apply ? Strings.ChromeDone : Strings.ChromeUndone, result.Changed, failed);

        RefreshChromeStatus();
        _chromeStatus!.Text = done + "\n" + _chromeStatus.Text;
    }

    // ---------- copiar texto / fechar ----------

    private void CopyOptions(Button button) => CopyText(button, Strings.NoticeOptions);

    private static void CopyText(Button button, string text)
    {
        try
        {
            Clipboard.SetText(text);
            button.Content = Strings.NoticeCopied;
        }
        catch
        {
            // Área de transferência ocupada por outro programa: o usuário ainda pode selecionar e copiar o texto.
        }
    }

    private void OkButton_Click(object sender, RoutedEventArgs e) => Close();
}
