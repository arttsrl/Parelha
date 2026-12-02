namespace Parelha.Resources;

/// <summary>Textos da interface centralizados (facilita traduzir para inglês depois).</summary>
public static class Strings
{
    public const string AppTitle = "Parelha";
    public const string WindowsLabel = "Janelas abertas";
    public const string Refresh = "Atualizar lista";

    public const string SourcesLabel = "Fontes";
    public const string AddSource = "Adicionar fonte";
    public const string Remove = "Remover";
    public const string Replace = "Substituir";
    public const string LimitReached = "Máximo de 4 fontes. Remova uma para adicionar outra.";
    public const string AlreadyAdded = "Essa janela já é uma fonte.";
    public const string SelectWindowFirst = "Selecione uma janela na lista de cima.";
    public const string SelectSourceFirst = "Clique em Substituir na fonte que quer trocar.";

    public const string LayoutLabel = "Layout";
    public const string LayoutTwoSideBySide = "2 lado a lado";
    public const string LayoutTwoStacked = "2 em cima/embaixo";
    public const string LayoutThreeSideBySide = "3 lado a lado";
    public const string LayoutThreeStacked = "3 em cima/embaixo";
    public const string LayoutFourStacked = "4 em cima/embaixo";
    public const string LayoutThreeFeatured = "3 com destaque";
    public const string LayoutGrid2x2 = "4 em grade 2×2";
    public const string LayoutDragHint = "Arraste as linhas claras na prévia para ajustar as divisões.";
    public const string SourcesDontFit = "Há fontes que não cabem neste layout (ficam escondidas).";

    public const string FitLabel = "Encaixe";
    public const string FitFit = "Ajustar";
    public const string FitFill = "Preencher";
    public const string FitStretch = "Esticar";
    public const string FitStretchHint = "Ocupa o bloco inteiro, mas distorce a imagem. Para encher sem deformar, use Preencher.";
    public const string Fullscreen = "Tela cheia (Ctrl+F)";
    public const string FullscreenHint = "ESC sai · D ou F3 mostra o diagnóstico";
    public const string DiagTitle = "Diagnóstico (D ou F3)";
    public const string DiagComposition = "Composição";
    public const string CropHeader = "Recorte";
    public const string CropLeft = "Esquerda";
    public const string CropTop = "Topo";
    public const string CropRight = "Direita";
    public const string CropBottom = "Base";
    public const string CropReset = "Limpar recorte";
    public const string MoveUp = "Subir";
    public const string MoveDown = "Descer";

    // Aviso importante (primeira abertura e botão "Aviso importante")
    public const string NoticeButton = "Aviso importante";
    public const string NoticeBanner = "AVISO IMPORTANTE";
    public const string NoticeSubtitle = "Leia antes de usar — evita vídeo borrado, parado ou preto";
    public const string NoticeProblem =
        "Quando uma janela do navegador fica totalmente coberta por outra, o Chrome pode parar de desenhar o vídeo dela. " +
        "No Parelha, a imagem fica borrada, parada ou preta. Isso acontece porque o Parelha captura as janelas que você já abriu.";
    public const string NoticeStepsTitle = "Como evitar:";
    public const string NoticeStep1 = "1.  Feche TODAS as janelas do Chrome.";
    public const string NoticeStep2 =
        "2.  Clique com o botão direito no atalho do Chrome → Propriedades → no campo \"Destino\", depois da última aspa, " +
        "dê um espaço e cole as opções → OK. Abra o Chrome sempre por esse atalho.";
    public const string NoticeOptions =
        "--disable-features=CalculateNativeWinOcclusion --disable-backgrounding-occluded-windows";
    public const string NoticeCopy = "Copiar opções";
    public const string NoticeCopied = "Copiado!";
    public const string NoticeStep3 =
        "3.  Recomendado: deixe a aceleração de hardware do Chrome DESLIGADA. Em chrome://settings/system, desligue " +
        "\"Usar aceleração de hardware quando disponível\" e reinicie o Chrome. Vários aplicativos de compartilhamento de tela só funcionam assim.";
    public const string NoticeStep4 =
        "4.  Abra cada transmissão em uma janela SEPARADA do Chrome (não em abas da mesma janela) e maximize as janelas. Não minimize.";
    public const string NoticeFooter =
        "O Parelha só altera algo no seu computador se você clicar no botão do Chrome (e dá para desfazer). " +
        "Sem garantia: cada serviço pode se comportar de um jeito. Só YouTube e Netflix foram testados; Prime Video e SKY não.";
    public const string NoticeDontShow = "Não mostrar este aviso novamente (ele continua no botão \"Aviso importante\")";
    public const string NoticeOk = "Entendi";

    // Atualizações: o app NÃO acessa a internet; o botão só abre a página de versões no navegador do usuário
    public const string UpdateButton = "Verificar atualizações";
    public const string UpdateHint = "Abre a página de versões do Parelha no GitHub, no seu navegador. O Parelha em si não acessa a internet.";
    public const string UpdateUrl = "https://github.com/arttsrl/Parelha/releases";
    public const string UpdateOpenFailed = "Não foi possível abrir o navegador. Acesse: ";
    public const string VersionLabel = "Versão";

    // Abas por navegador no aviso
    public const string NoticePickBrowser = "Qual navegador você usa para as transmissões? Escolha a aba:";
    public const string TabChrome = "Chrome";
    public const string TabEdge = "Edge";
    public const string TabBrave = "Brave";
    public const string TabOpera = "Opera";
    public const string TabFirefox = "Firefox";
    public const string NoticeCommon =
        "Em qualquer navegador: abra cada transmissão em uma janela SEPARADA (não em abas da mesma janela) e maximize as janelas. Não minimize.";

    // Aba do Chrome (único navegador testado)
    public const string ChromeIntro =
        "Testado: Chrome 135 com vídeos do YouTube. O botão abaixo ajusta os seus atalhos do Chrome (Área de Trabalho, Menu Iniciar e barra de tarefas) " +
        "para abrirem sempre com as opções. Você pode desfazer a qualquer momento.";
    public const string ChromeApplyButton = "Ajustar meus atalhos do Chrome";
    public const string ChromeUndoButton = "Desfazer (voltar os atalhos ao normal)";
    public const string ChromeLimit =
        "Atenção: vale quando o Chrome é aberto por esses atalhos, com o Chrome fechado. Se outro programa abrir o Chrome " +
        "(por exemplo, ao clicar num link no Discord) com o Chrome fechado, as opções NÃO são usadas. Nesse caso, feche o Chrome e abra-o pelo atalho.";
    public const string ChromeNotFound = "Não encontrei o Google Chrome neste computador. Use o passo a passo manual abaixo.";
    public const string ChromeNoShortcuts = "Não encontrei atalhos do Chrome para ajustar. Use o passo a passo manual abaixo.";
    public const string ChromeStatusApplied = "Os atalhos do Chrome estão ajustados ({0}). Feche TODAS as janelas do Chrome e abra-o por um atalho.";
    public const string ChromeStatusNone = "Os atalhos do Chrome ainda não foram ajustados.";
    public const string ChromeDone = "Pronto: {0} atalho(s) ajustado(s){1}. Feche TODAS as janelas do Chrome (inclusive na bandeja do Windows) e abra-o por um atalho.";
    public const string ChromeUndone = "Pronto: {0} atalho(s) voltaram ao normal{1}.";
    public const string ChromeFailedSuffix = "; {0} não puderam ser alterados (pasta que exige administrador)";
    public const string ConfirmApply =
        "Vou acrescentar as opções recomendadas ao destino destes atalhos do Chrome:\n\n{0}\n\n" +
        "Nada é alterado dentro do Chrome. Você pode desfazer depois, pelo botão \"Desfazer\". Ajustar agora?";
    public const string ConfirmUndo = "Vou remover as opções destes atalhos do Chrome:\n\n{0}\n\nDesfazer agora?";
    public const string NoticeManual = "Prefiro fazer manualmente";

    // Edge / Brave / Opera (Chromium) — NÃO testados pelo Parelha
    public const string ChromiumIntro =
        "Este navegador usa o mesmo motor do Chrome (Chromium), então as mesmas opções devem funcionar, mas o Parelha NÃO foi testado com ele.";
    public const string ChromiumSteps =
        "1.  Feche TODAS as janelas do navegador.\n" +
        "2.  Clique com o botão direito no atalho do navegador → Propriedades → no campo \"Destino\", depois da última aspa, dê um espaço e cole as opções abaixo → OK. " +
        "(Atalho da barra de tarefas: botão direito no ícone, depois botão direito no nome do navegador, depois Propriedades.)\n" +
        "3.  Abra o navegador sempre por esse atalho.";
    public const string EdgeHw = "Aceleração de hardware (recomendado desligar): edge://settings/system → \"Usar aceleração de hardware quando disponível\" → desligar → reiniciar.";
    public const string BraveHw = "Aceleração de hardware (recomendado desligar): brave://settings/system → \"Usar aceleração gráfica quando disponível\" → desligar → reiniciar.";
    public const string OperaHw = "Aceleração de hardware (recomendado desligar): Configurações → Avançado → Navegador → Sistema → \"Usar aceleração de hardware quando disponível\" → desligar → reiniciar.";

    // Firefox — NÃO testado pelo Parelha
    public const string FirefoxIntro =
        "O Firefox usa outro motor. Há relatos (Mozilla e comunidade) de vídeo parado em janela coberta por causa de uma preferência de \"oclusão de janelas\". " +
        "O Parelha NÃO foi testado com o Firefox.";
    public const string FirefoxSteps =
        "1.  Digite about:config na barra de endereço e aceite o aviso.\n" +
        "2.  Pesquise widget.windows.window_occlusion_tracking.enabled e dê dois cliques para mudar o valor para false.\n" +
        "3.  Reinicie o Firefox.\n" +
        "4.  Aceleração de hardware (recomendado desligar): Configurações → Geral → Desempenho → desmarque \"Usar configurações de desempenho recomendadas\" " +
        "e depois \"Usar aceleração de hardware quando disponível\".";
    public const string FirefoxPref = "widget.windows.window_occlusion_tracking.enabled";
    public const string FirefoxCopy = "Copiar nome da preferência";

    public const string StateIdle = "Parado";
    public const string StateCapturing = "Capturando";
    public const string StateNoFrames = "Sem quadros";
    public const string StateMinimized = "Minimizada — restaure a janela";
    public const string StateClosed = "Janela fechada";
    public const string StateError = "Erro";

    public const string SourceFps = "FPS da fonte";
    public const string RenderFps = "FPS da composição";
    public const string Resolution = "Resolução";
    public const string SinceLastFrame = "Último quadro há";
}
