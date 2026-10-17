# Verificação do desktop

Execute `tests/Manguinhos.Desktop.Testes/verificar.sh` na raiz do repositório.
Requer .NET, `godot-mono` (ou `GODOT_CMD`), `rsync`, `rg`, `timeout` e `xvfb-run` no Linux.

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
