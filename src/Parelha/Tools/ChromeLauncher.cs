using System.IO;
using Microsoft.Win32;
using Parelha.Resources;

namespace Parelha.Tools;

/// <summary>Um atalho do Chrome encontrado no computador.</summary>
public sealed record ChromeShortcut(string Path, string Arguments)
{
    public string DisplayName => System.IO.Path.GetFileNameWithoutExtension(Path);
    public bool HasOptions => Arguments.Contains(Strings.NoticeOptions, StringComparison.OrdinalIgnoreCase);
}

public sealed record ApplyResult(int Changed, int Failed);

/// <summary>
/// Faz o Chrome abrir com as opções que evitam o "vídeo borrado quando a janela é coberta",
/// ajustando os ATALHOS existentes do Chrome (Área de Trabalho, Menu Iniciar, barra de tarefas).
/// Só roda por clique do usuário, depois de confirmação; não mexe em configurações internas do Chrome
/// nem no registro. É totalmente reversível (Desfazer remove exatamente o texto adicionado).
/// Limite: vale só para o Chrome aberto por esses atalhos, com o Chrome fechado — se outro programa
/// abrir o Chrome (por exemplo, ao clicar num link), as opções não são usadas.
/// </summary>
public static class ChromeLauncher
{
    public static string? FindChromePath()
    {
        foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
        {
            try
            {
                using var key = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe");
                if (key?.GetValue(null) is string path && File.Exists(path))
                    return path;
            }
            catch
            {
                // chave inacessível: tenta o próximo local
            }
        }

        foreach (var env in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData })
        {
            string candidate = System.IO.Path.Combine(Environment.GetFolderPath(env), @"Google\Chrome\Application\chrome.exe");
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    /// <summary>Pastas onde ficam os atalhos que o usuário realmente usa para abrir o Chrome.</summary>
    private static IEnumerable<string> ShortcutFolders()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms);
        yield return System.IO.Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
        yield return System.IO.Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\StartMenu");
    }

    /// <summary>Atalhos (.lnk) cujo destino é um chrome.exe. Aceita pastas extras (usado nos testes).</summary>
    public static List<ChromeShortcut> FindShortcuts(IEnumerable<string>? folders = null)
    {
        var result = new List<ChromeShortcut>();
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
            return result;

        dynamic shell = Activator.CreateInstance(shellType)!;
        try
        {
            foreach (var folder in folders ?? ShortcutFolders())
            {
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                    continue;

                IEnumerable<string> files;
                try
                {
                    files = Directory.EnumerateFiles(folder, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 2, IgnoreInaccessible = true });
                }
                catch
                {
                    continue;
                }

                foreach (var file in files)
                {
                    try
                    {
                        dynamic link = shell.CreateShortcut(file);
                        string target = link.TargetPath ?? "";
                        if (target.EndsWith("chrome.exe", StringComparison.OrdinalIgnoreCase)
                            && !target.Contains("chrome_proxy", StringComparison.OrdinalIgnoreCase))
                            result.Add(new ChromeShortcut(file, (string)(link.Arguments ?? "")));
                    }
                    catch
                    {
                        // atalho ilegível: ignora
                    }
                }
            }
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
        }

        return result;
    }

    /// <summary>Acrescenta as opções aos atalhos que ainda não as têm. Falhas (sem permissão) são contadas, não derrubam.</summary>
    public static ApplyResult Apply(IEnumerable<ChromeShortcut> shortcuts) => Rewrite(shortcuts, add: true);

    /// <summary>Remove exatamente o texto das opções dos atalhos, voltando ao que era antes.</summary>
    public static ApplyResult Undo(IEnumerable<ChromeShortcut> shortcuts) => Rewrite(shortcuts, add: false);

    private static ApplyResult Rewrite(IEnumerable<ChromeShortcut> shortcuts, bool add)
    {
        int changed = 0, failed = 0;
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
            return new ApplyResult(0, shortcuts.Count());

        dynamic shell = Activator.CreateInstance(shellType)!;
        try
        {
            foreach (var s in shortcuts)
            {
                try
                {
                    dynamic link = shell.CreateShortcut(s.Path);
                    string args = (string)(link.Arguments ?? "");
                    bool has = args.Contains(Strings.NoticeOptions, StringComparison.OrdinalIgnoreCase);

                    if (add && !has)
                        link.Arguments = (args + " " + Strings.NoticeOptions).Trim();
                    else if (!add && has)
                        link.Arguments = args.Replace(Strings.NoticeOptions, "", StringComparison.OrdinalIgnoreCase).Trim();
                    else
                        continue;   // nada a fazer neste atalho

                    link.Save();
                    changed++;
                }
                catch
                {
                    failed++;   // normalmente: atalho em pasta que exige administrador
                }
            }
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
        }

        return new ApplyResult(changed, failed);
    }
}
