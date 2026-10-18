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
