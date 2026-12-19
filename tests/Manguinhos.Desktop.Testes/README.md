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
