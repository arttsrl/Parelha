# Parelha

Um programa pra Windows que pega até 4 janelas que você já deixou abertas (transmissões no navegador, por exemplo) e monta todas num mosaico em tela cheia, no mesmo monitor.

Ele não é player nem serviço de streaming. Só mostra janelas que você mesmo abriu, e tudo roda no seu PC.

## Antes de usar, leia isto

Tem um problema que pega todo mundo uma vez: se a janela do navegador fica totalmente coberta por outra, o Chrome para de desenhar o vídeo dela. No Parelha isso aparece como imagem borrada, parada ou preta.

O que resolveu aqui (Chrome 135, testando com vídeos do YouTube) foi abrir o Chrome com estas duas opções:

```
--disable-features=CalculateNativeWinOcclusion --disable-backgrounding-occluded-windows
```

Pra você não precisar mexer em nada na mão, o Parelha mostra um aviso quando abre, com uma aba pra cada navegador. Ele aparece toda vez até você marcar "Não mostrar este aviso novamente", e dá pra abrir de novo no botão "Aviso importante".

Na aba do Chrome tem o botão **Ajustar meus atalhos do Chrome**. Ele coloca essas opções nos atalhos que você já usa (Área de Trabalho, Menu Iniciar e barra de tarefas). Antes de mexer ele pede confirmação, e o botão **Desfazer** deixa tudo como estava. Se preferir fazer sozinho: botão direito no atalho do Chrome, Propriedades, e no campo "Destino" coloque um espaço e as opções depois da última aspa.

Duas coisas pra saber:

- Isso só vale quando o Chrome é aberto por um desses atalhos, com o Chrome fechado. Se outro programa abrir o Chrome pra você (clicar num link no Discord, por exemplo) com ele fechado, as opções não entram. Nesse caso, feche o Chrome e abra pelo atalho.
- Deixar a aceleração de hardware do Chrome desligada também ajuda (`chrome://settings/system`, opção "Usar aceleração de hardware quando disponível"). Vários programas de compartilhar tela só funcionam assim.

Edge, Brave e Opera usam o mesmo motor do Chrome, então em teoria aceitam as mesmas opções. O Firefox tem uma preferência parecida (`widget.windows.window_occlusion_tracking.enabled`, em `about:config`). Nenhum desses eu testei. O passo a passo de cada um está no aviso do programa.

Em qualquer navegador: cada transmissão numa janela separada (abas da mesma janela não funcionam, só a aba ativa é desenhada), com as janelas maximizadas. Não minimize.

O Parelha só mexe em alguma coisa no seu computador se você clicar no botão do Chrome, e dá pra desfazer.

Sem garantia: testei só no meu PC, com YouTube. Outro navegador ou outra versão pode se comportar diferente.

## Instalando

Precisa de Windows 10 (1903 ou mais novo) ou Windows 11. Não precisa instalar o .NET, ele já vem junto.

Na página de versões tem duas opções:

- O instalador (`Parelha-Setup-x.y.z.exe`). Instala em `C:\Program Files\Parelha`, pede permissão de administrador, cria os atalhos e uma entrada pra desinstalar. Dá pra escolher outra pasta na instalação.
- O `Parelha.exe` solto, pra colocar onde quiser.

O Windows pode reclamar com um "O Windows protegeu o computador" (SmartScreen). É porque o programa ainda não tem assinatura digital, que é paga. Clique em "Mais informações" e depois em "Executar assim mesmo". O código está todo aqui no repositório se quiser conferir.

## Usando

1. Abra cada transmissão numa janela separada do navegador e maximize.
2. Abra o Parelha, escolha uma janela na lista e clique em **Adicionar fonte**. Dá pra ter até 4.
3. Escolha o layout e arraste as linhas claras da prévia pra ajustar as divisões.
4. Em cada fonte dá pra escolher o encaixe e, se quiser, cortar as bordas.
5. Clique em **Tela cheia**. O ESC volta pra edição.

Atalhos:

- **Ctrl+F** ou **F11**: tela cheia (na janela principal)
- **ESC**: sai da tela cheia
- **D** ou **F3**: liga e desliga o diagnóstico na tela cheia, com o FPS de cada fonte e do conjunto

### Layouts

Tem 2, 3 e 4 fontes empilhadas (em cima/embaixo), 3 com destaque, grade 2×2 e 2 ou 3 lado a lado. Pra vídeo 16:9 os empilhados costumam ficar melhores, porque nos lado a lado cada bloco fica alto e estreito.

### Encaixe e recorte

- **Ajustar**: mostra a imagem inteira, com faixas pretas se a proporção for diferente.
- **Preencher**: enche o bloco cortando o que sobra, sem deformar.
- **Esticar**: ocupa o bloco todo e deforma a imagem. Só use se quiser mesmo.
- **Recorte**: esquerda, topo, direita e base em porcentagem, pra tirar barras e bordas do navegador.

O Parelha lembra o layout, as divisões e, pra cada posição (1ª fonte, 2ª...), o encaixe e o recorte entre uma abertura e outra.

## Quando uma fonte não aparece direito

Cada fonte mostra o estado (Capturando, Sem quadros, Minimizada, Janela fechada ou Erro), o FPS e há quanto tempo chegou o último quadro.

- **Sem quadros ou imagem parada**: a janela pode estar minimizada ou fechada, ou o navegador parou de desenhar ela. Leia o aviso lá em cima.
- **Imagem preta**: pode ser proteção do serviço ou problema de renderização. Teste com a aceleração de hardware do navegador desligada e compare com um vídeo sem proteção, tipo um do YouTube. O Parelha não tenta contornar proteção nenhuma.

## O que foi testado

No Chrome, com a aceleração de hardware desligada, YouTube e Netflix funcionaram. O resto (Prime Video, SKY, outros navegadores) eu não testei, então não prometo nada. Os detalhes estão em [`docs/compatibilidade.md`](docs/compatibilidade.md).

## Privacidade

O Parelha não usa a internet, não tem conta e não coleta nada. A única ligação com a rede é o botão "Verificar atualizações", que abre uma página no seu navegador quando você clica nele.

Ele não grava vídeo, não salva quadro em disco e não retransmite nada. As imagens só existem na memória da placa de vídeo enquanto aparecem na tela.

Só uma coisa fica salva: `%APPDATA%\Parelha\config.json`, com layout, divisões, encaixe, recorte e se o aviso deve aparecer ao abrir. Não tem título de janela nem imagem ali, e você pode apagar o arquivo quando quiser. Cookies também não tem, já que não usa navegador embutido nem rede.

O Windows desenha uma borda amarela nas janelas que estão sendo capturadas, e o Parelha não esconde isso.

## Atualizações

O botão "Verificar atualizações" só abre a [página de versões](https://github.com/arttsrl/Parelha/releases) no seu navegador. Se tiver versão nova, baixe e instale por cima. O Parelha não se atualiza sozinho.

## Sobre marcas

O Parelha não tem relação com Netflix, Google/YouTube, Amazon, SKY, Microsoft nem com nenhuma outra empresa. Os nomes aparecem aqui só pra dizer o que foi testado. Respeite os termos de cada serviço e a lei: o programa só mostra janelas que você mesmo abriu, com a sua própria conta.

## Limitações

- Até 4 fontes, no mesmo monitor. A tela cheia usa o monitor onde a janela do Parelha está.
- Abas da mesma janela do navegador não funcionam (só a aba ativa é desenhada).
- O recorte é por controles deslizantes, ainda não dá pra arrastar em cima da imagem.
- O "último quadro há" não percebe vídeo parado quando a página continua gerando quadros.

## Compilando

Precisa do .NET SDK 10 e do Windows.

```powershell
dotnet build src\Parelha\Parelha.csproj -c Release
```

Pra gerar o executável único, que roda sem ter o .NET instalado:

```powershell
dotnet publish src\Parelha\Parelha.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

## Licença

[MIT](LICENSE). Os avisos dos componentes de terceiros estão em [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
