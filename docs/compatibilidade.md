# Compatibilidade — matriz de testes

Registro do que foi **observado em teste real**. Nada aqui é promessa de compatibilidade.
Legenda: ✅ observado funcionando · ❌ observado falhando · ⏳ não testado.

## Teste de oclusão (Fase 2)

**Pergunta:** quando uma janela do Chrome fica totalmente coberta por outra, ela continua entregando quadros ao Parelha, ou o Chrome reduz/pausa a renderização?

**Procedimento**
1. Abrir 2 janelas separadas do Chrome (não abas), cada uma com um vídeo do YouTube tocando. Maximizar as duas (empilhadas).
2. No Parelha, adicionar as duas como fontes e confirmar que ambas mostram FPS > 0.
3. Cobrir as duas com uma terceira janela maximizada (ex.: Bloco de Notas ou o próprio explorador de arquivos) por 1–2 minutos. Não minimizar nenhuma.
4. Voltar ao Parelha (ou olhar o painel de fontes por cima, em outro monitor) e anotar, para cada fonte: FPS, "último quadro há" e se a imagem seguiu atualizando.

**Como interpretar**
- FPS > 0 e imagem em movimento → a fonte continua atualizando coberta.
- FPS caindo a 0 / "último quadro há" crescendo, com o vídeo ainda tocando → o Chrome parou de desenhar a janela coberta (oclusão).
- Atenção: uma janela **estática** (vídeo pausado) também entrega 0 quadro, porque o WGC só envia quando o conteúdo muda. Confirme que o vídeo está realmente tocando.

**Se congelar** (é ajuste de desempenho, não de DRM): abrir o Chrome com `--disable-features=CalculateNativeWinOcclusion --disable-backgrounding-occluded-windows`. A flag equivalente em `chrome://flags` não existe no Chrome 135.

| Data | Navegador/versão | Cenário | Resultado | Observações |
|---|---|---|---|---|
| 2026-12-02 | Chrome (padrão) | 2 janelas YouTube visíveis, lado a lado | ✅ | os 2 vídeos rodaram lisos no Parelha (visto pelo usuário) |
| 2026-12-02 | Chrome (padrão) | 2 janelas YouTube cobertas por outra janela maximizada | ❌ parcial | com o Chrome coberto o áudio seguiu tocando, mas a área do vídeo apareceu borrada/parada no Parelha (o restante da página, como a lista lateral, apareceu). "Último quadro há" ficou em ~0 s porque a página ainda gera quadros: **esse indicador não detecta vídeo parado**. Uma janela chegou a mostrar 25 s e subindo (causa não confirmada). Causa provável: oclusão do Chrome; **não confirmada** |
| 2026-12-02 | Chrome 135 aberto com `--disable-features=CalculateNativeWinOcclusion --disable-backgrounding-occluded-windows` | 2 janelas YouTube cobertas por Bloco de Notas maximizado, ~2 min | ✅ | os 2 vídeos continuaram atualizando (cenas diferentes entre dois prints com 2 min de intervalo, ~220–230 FPS cada, "último quadro há" ≈ 0 s); validado pelo usuário por print. **Limitações:** teste de ~2 min, 1 máquina, não se isolou qual das duas opções resolve (só as duas juntas foram testadas); a flag `chrome://flags` equivalente não existe no Chrome 135 |

### Ocorrências não explicadas (a investigar)

| Data | Cenário | O que se viu | Hipóteses (não confirmadas) |
|---|---|---|---|
| 2026-12-02 | 2 janelas YouTube cobertas, Chrome aberto sem oclusão nativa; apareceu anúncio nas duas e o usuário pulou os dois | Uma fonte parou de receber quadros (estado "Sem quadros", "último quadro há 58,3 s", 0 FPS) mostrando a tela do anúncio congelada; a outra seguiu normal (~239 FPS). O indicador de estado detectou corretamente | (a) Chrome parou de pintar essa janela (outro caminho de oclusão/backgrounding); (b) falha do Parelha ao recriar o frame pool quando o tamanho do conteúdo muda (a fonte aparece como 1920×1080, a outra 1858×1080); (c) mudança de modo da página (anúncio/tela cheia). Próximo passo: registrar em log os eventos de `Recreate` e testar se focar a janela do Chrome volta a entregar quadros |

## Serviços (Fase 5)

| Serviço | Aceleração de hardware do navegador | Resultado | Observações |
|---|---|---|---|
| YouTube (não protegido) | ligada | ✅ (Fase 1, 1 janela, visto pelo usuário) | — |
| Prime Video | — | ⏳ | — |
| SKY | — | ⏳ | — |
| Netflix | **desligada** (informado pelo usuário) | ✅ imagem apareceu no Parelha (relato do usuário + print de 2026-12-02: bloco com cena escura e legenda, não preta) | Navegador/versão e tipo de conteúdo **não foram registrados**. **Não testado com a aceleração ligada**, então não se sabe se ela mudaria o resultado. Não generalizar para outros navegadores, contas ou conteúdos |
