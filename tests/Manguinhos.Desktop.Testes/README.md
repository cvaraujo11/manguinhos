# Verificação do desktop

Execute `tests/Manguinhos.Desktop.Testes/verificar.sh` na raiz do repositório.
Requer .NET, `godot-mono` (ou `GODOT_CMD`), `rsync`, `timeout` e `xvfb-run` no Linux.

O script copia o projeto para uma pasta temporária e usa perfis próprios de dados.
Não abre a janela no display da pessoa, não altera seu save e não recompila o checkout compartilhado.
A execução leva cerca de 1 a 2 minutos, incluindo a importação dos recursos na cópia.

Verifica preferências e sua restauração em outro processo, entrada de mouse/teclado,
limites e encaixe das janelas, preservação de rascunhos e conflitos no editor,
leitura e chamados compartilhados com o celular, recusa sem evidência e estado de rede.
Também verifica preferências inválidas, a remoção da película e a abertura dos seis apps existentes do celular.
No Papo, verifica os quatro contatos, mensagens nos dois sentidos, resposta da gráfica,
leitura compartilhada, rascunhos e ausência de duplicação ou leitura por uma janela escondida.
Grava capturas de Aparência, editor, chamados, Registros e celular.

Também percorre as cenas reais de colégio e quarto: confere isolamento entre PC 07 e PC 05,
restauração de desktop/arquivos/rascunhos/sessão, navegador, inscrição compartilhada pelo serviço,
saída da conta e recuperação em outro processo. A aparência agora faz parte do save por computador;
o antigo `mourisco-desktop.cfg` é usado apenas na migração da estação pessoal.

No telecentro, verifica cem modelos da planta, sete percursos com a cápsula real do jogador,
posição livre e alcance do raycast nos treze monitores, abertura dos desktops, saída/retorno pelo mapa
e restauração dos arquivos, conta, aparência e navegador em outro processo. Portas permanecem abertas.
O executor faz a coleta de recursos substituídos e aguarda quadros antes de encerrar o runtime C#.

Na experiência das estações, verifica identificação da origem física e do alvo remoto,
seletores locais ao trocar de computador e retomada da janela ativa com foco correto,
inclusive ao carregar um save na mesma cena e em outro processo. Exercita Tab, Ctrl+Tab,
Ctrl+W, Ctrl+L, Enter, Alt+F9, F6 e Esc com eventos de teclado; confere rotas e favoritos em
meia janela com texto grande, acesso ao conteúdo por rolagem e categorias de Configurações
no topo em janelas estreitas. As capturas incluem alvo remoto, navegador/arquivos com
texto grande e Configurações em janela pequena.

Os portais institucionais verificam também o carregamento das três assinaturas e símbolos próprios.
As capturas `portal-colegio`, `portal-universidade` e `portal-telecentro` permitem comparar suas composições.

A inscrição na extensão passa por revisão antes do envio. A suíte verifica abertura e retorno
pelo teclado sem registrar candidatura, foco inicial no cabeçalho da revisão, confirmação
explícita pelo navegador e retirada dos dados pessoais ao sair da conta, preservando o edital
público. As capturas incluem `extensao-revisao` e `extensao-confirmacao`.

O comprovante também é verificado após consulta em outra estação e restauração em outro
processo: o protocolo exibido deve corresponder ao registro persistido e conservar a estação
original. A confirmação por teclado e a captura `extensao-comprovante` mostram o mesmo protocolo.

A jornada da extensão começa pelo e-mail de divulgação: seu link abre o navegador no PC 07,
sem escrever no histórico do computador pessoal. Após a inscrição, a confirmação contém o
protocolo e abre o comprovante pelo correio, inclusive no computador de casa. Entrega e leitura
retornam sem duplicação após troca de cena e restauração em outro processo. O link da confirmação
também é acionado pelo teclado; a captura é `correio-extensao-confirmacao`.

O gerenciamento de janelas cobre os controles padronizados, minimizar/restaurar pelo dash,
maximizar/restaurar, redimensionamento pelas quatro bordas e canto, prévia e encaixe por
arraste nas duas laterais e no topo, retorno ao tamanho livre ao arrastar uma janela maximizada,
organização lado a lado por `Ctrl+Shift+L` e pelo menu da barra (clique direito), alternância
em ordem de uso recente com `Ctrl+Tab`/`Ctrl+Shift+Tab`, devolução de foco ao minimizar, fechar
ou ocultar janelas e acessibilidade dos controles em 1024x600. As capturas incluem
`janelas-lado-a-lado` e `janelas-1024x600`. A integração entre computadores verifica que
posição, dimensões livres, modo e janela ativa persistem por estação sem vazar para o PC 05.

### M5.2.1.1 — Regressões da barra de título

Em `TesteDesktopJanelas.cs`, os eventos de mouse exercitam clique, duplo clique e
arraste nos modos livre, maximizado e encaixado nas duas laterais. Os testes conferem
a posição do cursor em relação à barra, o tamanho restaurado, as dicas e as alças.
O movimento de 5 pixels mantém a janela parada e o de 6 pixels inicia o arraste.
Um deslocamento maior verifica o limite inferior. O teste de organização varia a área
útil entre 640 × 540, 640 × 420 e o tamanho original para verificar a divisão vertical,
a preservação da disposição quando falta espaço e o retorno à divisão horizontal.


### M5.2.2 — Área de trabalho e navegação

A referência atual é de **463 verificações do desktop**. `TesteDesktopAplicativos.cs` cobre
o catálogo, o painel, o ciclo de vida Fechado/Ativo/Aberto/Minimizado, fechar versus
minimizar, rascunhos, foco, ordem recente, menu categorizado e pesquisa unificada. A busca
é exercitada com resultados, ausência de resultados, capitalização, acentos, teclado e
restrições de acesso a arquivos.

`TesteDesktopAreaTrabalho.cs` envia eventos reais para clique, duplo clique, Enter, arraste
e menus contextuais. Confere o limiar de 6 pixels, encaixe sem colisão, cancelamento por
Esc e perda de foco, restauração de aparência, ações indisponíveis, limites da viewport e
devolução de foco. Também adiciona, remove, reordena e restaura atalhos pela interface,
inclusive a lista vazia explícita e a configuração nula de saves antigos.

A escala independente é testada com janelas abertas, arraste e redimensionamento em
coordenadas lógicas, rolagem em 1024 × 600 e retorno a 100%. A suíte percorre 1024 × 600,
1280 × 720, 1366 × 768, 1600 × 900 e 1920 × 1080, combinando escala, texto e tema.
`TesteComputadores.cs` verifica escala, ordem e posições após troca de cena, carga de save
e restauração em outro processo, sem contaminação entre PC 07 e PC 05.

As capturas incluem `desktop-claro-atalhos`, `aparencia-escura`, `menu-aplicativos`,
`pesquisa-unificada`, `menu-contexto-icone`, `apps-ativo-aberto-minimizado`,
`desktop-1024x600-escala150`, `desktop-1920x1080-escala80`, `janelas-1024x600` e
`janelas-lado-a-lado`. A inspeção visual detectou e corrigiu a ordem de desenho dos
atalhos e o truncamento de “Navegador”; a nova regressão exige ícones visíveis acima do
papel de parede e dentro da área útil.

No terminal (M5.2.3), verifica distinção visual nos temas claro e escuro (`[OK]`, `[ERRO]`),
navegação no histórico com Cima/Baixo, preservação de rascunho, deduplicação consecutiva e
isolamento por computador. Exercita `Tab` (sugestões, prefixo comum e correspondência única
sem perder foco), pesquisa reversa com `Ctrl+R` (incremental, `Enter` e cancelamento com `Esc`
sem levantar da estação), atalhos tradicionais (`Ctrl+A`, `Ctrl+E`, `Ctrl+W`, `Ctrl+K`, `Ctrl+U`,
`Ctrl+C`, `Ctrl+L`), colagem sanitizada (`Ctrl+Shift+V`), menu de contexto, múltiplas abas com
identificação remota na pílula, na aba e no prompt, minimização preservando abas, `Ctrl+Shift+W`,
rolagem de saída extensa com preservação de posição e botão `↓` para voltar ao final, organização
lado a lado, escala independente de 125% e resolução 1024×600. Capturas: `terminal-tema-claro`,
`terminal-tema-escuro`, `terminal-autocomplete`, `terminal-busca-reversa`, `terminal-menu-contexto`,
`terminal-multiplas-abas`, `terminal-rolagem-longa`, `terminal-lado-a-lado`, `terminal-escala-alta`
e `terminal-1024x600`.

## Fundação visual da M5.2.3.1

O modo `design` de `TesteDesktop` roda com perfil isolado e redução de movimento. Verifica a separação do HUD, ícones e indicadores, dimensões do painel e das janelas, abas e seletor compacto, persistência do rascunho, contraste do fundo do terminal, posição das sobreposições e foco da busca. O log `design.log` registra as medidas em pixels lógicos.

A suíte grava 36 capturas com prefixo `fundacao-`. Em cada combinação da seção 9 do [Design System](../../docs/mourisco-design-system.md), compare o terminal remoto, a sessão local compacta, o popover de sistema, as janelas encaixadas, o menu contextual e a pesquisa. Os alertas de erro técnico nessa matriz são disparados pelo teste para conferir a posição e a cor semântica. Em escala ampliada, as capturas mostram trechos diferentes do desktop rolável.

## Gerenciador de arquivos e editor da M5.2.4

O modo `arquivos` de `TesteDesktop` (`TesteDesktopArquivos.cs`) roda em perfil isolado e grava 50 capturas com prefixo `m524-`, distribuídas pelas seis combinações obrigatórias da seção 9 do Design System (`1024×600@150%`, `1920×1080@80%` e `1920×1080@100%`, claro e escuro). O log `arquivos.log` registra as medidas lógicas de cabeçalho, faixa, altura útil e modo compacto.

Na suíte principal, `VerificarArquivosM524` exercita navegação hierárquica, sidebar, histórico (`Alt+←`/`Alt+→`/`Alt+↑`), barra de caminho editável (`Ctrl+L`), pesquisa incremental (`Ctrl+F`), lista e ícones, propriedades e permissões (`Alt+Enter`), copiar/colar/conflito, renomear (`F2`), excluir (`Delete`) com proteção de somente leitura e alerta de rascunho pendente, múltiplas abas com desambiguação de nomes iguais, Undo/Redo independentes, confirmação ao fechar aba modificada (`Ctrl+W`), `Ctrl+Tab` entre documentos e sincronia imediata com o `cat` do Terminal.

## Integração entre aplicativos da M5.2.5

O modo `integracao` de `TesteDesktop` (`TesteDesktopIntegracao.cs`) roda em perfil isolado e grava 28 capturas com prefixo `m525-`, distribuídas pelas seis combinações obrigatórias da seção 9 do Design System (`1024×600@150%`, `1920×1080@80%` e `1920×1080@100%`, claro e escuro), cobrindo Terminal e Arquivos integrados lado a lado, Correio e Cobra, modal de compartilhamento de diagnóstico, menus contextuais, Registros, link institucional no Navegador e modo compacto. O log `integracao.log` registra as medidas lógicas (`painel=32`, cabeçalhos `40px` e `util=82.9%` no compacto).

Na suíte principal, `VerificarIntegracaoM525` exercita os fluxos ponta a ponta de área de transferência compartilhada, associação de arquivos (`Abrir com...`), links interativos, integração bidirecional Terminal ↔ Arquivos, compartilhamento explícito e cancelamento de diagnósticos com a Cobra sem forjar evidência verificada, abertura de destinos pela `CentralAvisos`, sincronização de chamados entre computador e celular, preservação de contexto e retorno de foco, e recusa segura de referência remota sem rede.

## Experiência no celular da M5.2.6

O modo `celular` de `TesteDesktop` (`TesteDesktopCelular.cs`) roda em perfil isolado com Xvfb `1920×1080`, executa **97 verificações** cobrindo os dez requisitos da M5.2.6 e grava **32 capturas** com prefixo `m526-` em `1024×600` e `1920×1080`. Exercita tela inicial, ordem e foco de teclado dos seis apps, distinção textual e visual entre não lidas e novos chamados, navegação padronizada (`Voltar`, `Início`, `Recentes`, guardar, `Esc` sem pausa, atalhos remapeáveis e bloqueio), `Recentes` vazio/preenchido, recuperação de destinos inválidos, cancelamento de leitura adiada ao sair no mesmo quadro, roteamento da `Central` para e-mails, integração Mapa/Horário/objetivos com retorno de origem, ações rápidas do chamado ativo sem alterar `Geracao`, restauração de sessão e rolagem, as quatro combinações de som/vibração com persistência em `user://opcoes.cfg` e independência da escala do MouriscoOS (`80%`, `100%`, `150%`).

## Mentoria contextual da Cobra da M5.2.7

O modo `mentoria` de `TesteDesktop` (`TesteDesktopMentoria.cs`) roda em perfil isolado, executa **29 verificações** e grava 8 capturas (`m527-1024x600-celular-cobra.png`, `m527-1920x1080-celular-cobra.png` e as 6 combinações obrigatórias da seção 9 para o `Papo` no MouriscoOS). Verifica o cabeçalho `ContextoMentoriaCobra` dentro da conversa (sem vazar dicas para a `CentralAvisos`), status offline, detecção de erro recorrente após recusas repetidas, equipamento atual, botões dos quatro níveis, sincronia entre celular e PC e preservação de `Geracao`.

### M5.3.3 — Equipamentos e assinatura sonora

O roteiro `equipamentos` de `TesteComputadores` usa o perfil temporário `perfil-equipamentos`. A suíte monta as quatro cenas da campanha e verifica os reprodutores do Godot no canal de efeitos. Exercita a primeira abertura e a retomada do MouriscoOS, digitação, clique, cabos, resultados de ações, impressão imediata e retida, atolamento, restauração, troca do disco e descarregamento das fontes. O teste de motor em `TestesGrafica.cs` confere a contagem transitória de folhas, inclusive páginas de teste liberadas posteriormente. Para reproduzir, execute `bash tests/Manguinhos.Desktop.Testes/verificar.sh` com o projeto já importado. O driver Dummy permite verificar a reprodução sem saída física.
