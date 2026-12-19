# Computadores e web simulada

Implementação de 18/10/2026. O estado é do motor C# e do save; cenas e janelas do Godot apresentam esse estado.

## Identidade e escopos

`Computadores.Perfis` associa cada `MaquinaId` a um local, uma rede e uma instituição. O identificador é persistente e independente da instância de um nó Godot ou de seu endereço IP. Redes diferentes podem repetir endereços privados.

`Mundo.Estacoes` guarda um `EstadoEstacao` por equipamento: aparência, escala independente do MouriscoOS, usuário conectado, aplicativos em execução, atalhos e posições da grade, alvos do terminal e do explorador, arquivo selecionado, rascunhos do editor e do Papo, geometria/visibilidade das janelas e histórico do navegador. Os arquivos continuam em `Mundo.Arquivos`, identificados por máquina e caminho. As conversas e os chamados da protagonista continuam compartilhados com o celular, disponíveis no desktop após entrar na conta.

`Estacao.ComputadorInicial` vincula a interface ao equipamento físico. `Abrir(MaquinaId)` guarda o desktop anterior e restaura o equipamento escolhido. A interface do laboratório pode ser reutilizada por vários computadores sem compartilhar seus estados locais. Comandos e edições enviados pelo desktop carregam também a origem física; selecionar um alvo remoto não muda essa origem. O histórico identifica separadamente estação e alvo, com limite por estação.

## Serviços e navegador

`WebSimulada` atende endereços fictícios sem abrir sockets, executar processos ou consultar a internet real. O navegador e `curl` leem os mesmos serviços e as mesmas condições de rede. A consulta distingue rede de origem, resolução local de nomes, disponibilidade HTTP e autorização institucional.

| Endereço | Conteúdo implementado |
|---|---|
| `http://portal.lab` | Serviço existente do homelab, com configuração, DNS, firewall, SELinux, evidência técnica e diagnóstico de origem no navegador |
| `http://colegio.sistemas` | Portal do Colégio Imperial (avisos, simulado e cooperação); `/extensao` (Edital CI/EXT nº 04/2026, leitura pública e consulta da inscrição após autenticação); `/extensao/revisao` (revisão autenticada antes do envio); `/laboratorio` (topologia `192.168.10.0/24` e imagem `lab-2026`); `/gestao` (monitoramento local do `LAB-INFO-CI` e inscrições) |
| `http://universidade.sistemas` | Portal da UFGB (Campus Urca, Ciência da Computação e Guanabara Jr.); `/pesquisa` (Edital PIBIC/UFGB nº 11/2026, exige vínculo universitário); `/cursos` (currículo e laboratórios); `/gestao` (coordenação de pesquisa) |
| `http://telecentro.sistemas` | Portal do Telecentro da Fundação Manguinhos (integração com Colégio e UFGB); `/oficinas` (agenda comunitária); `/rede` (segmentação `10.42.10.0/24` e `10.42.20.0/24`); `/gestao` (inventário e vínculos) |

Os endereços e IPs dos serviços são internos à simulação. Nesta implementação, o protocolo aceito é HTTP na porta 80. As páginas entregam resumo, subtítulo, atalhos de rota (`AtalhoWeb`) e cartões estruturados (`SecaoWeb`) para os controles Godot do navegador — além do corpo textual completo para `curl` —, sem execução de HTML, JavaScript ou programas externos. Os três serviços institucionais exibem o crédito da Empresa Pública pelo desenvolvimento e sustentação.

`Mundo.Web` mantém disponibilidade e revisão dos serviços, inscrições por pessoa/processo e vínculos institucionais da protagonista. O vínculo inicial é com o colégio. A campanha pode acrescentar `InstituicaoWeb.Universidade` a `Mundo.Web.Vinculos` quando ocorrer o ingresso; a interface não permite antecipar esse vínculo. Uma inscrição registra participação no processo, sem conceder aprovação ou bolsa. Cada `InscricaoWeb` guarda seu `Protocolo`, apresentado na confirmação e no comprovante; reenvios e consultas em outras estações mantêm o protocolo e a estação de registro, independentemente da revisão do serviço.

`Acao.Navegar` e `Acao.HistoricoNavegador` alteram a navegação do computador de origem. `Acao.Inscrever` valida conta, vínculo, conectividade e disponibilidade, escrevendo no serviço institucional. Repetir a inscrição não duplica o registro. Outra máquina autorizada consulta o mesmo dado. A rota `/gestao` exige conta, vínculo e acesso pela rede da instituição.

As páginas usam as [identidades institucionais](IDENTIDADES_INSTITUCIONAIS.md) do Colégio, da UFGB e da Fundação Manguinhos: assinatura, símbolo, superfícies e composição próprios; a moldura do navegador mantém o Adwaita.

## Orientação e usabilidade nas estações

O próximo recorte da inscrição está especificado em [Jornada de inscrição na extensão](JORNADA_EXTENSAO.md), com telas, estados de falha, comprovante e critérios de aceite. A leitura pública do edital e a revisão antes do envio estão implementadas: “Preparar inscrição” abre `/extensao/revisao` sem gravar candidatura; “Confirmar inscrição” revalida conta, vínculo e conectividade e retorna à consulta após o envio aceito. O comprovante tem protocolo próprio persistente. A divulgação do edital chega ao meio-dia da segunda-feira e o registro aceito gera uma confirmação única no correio, com protocolo e link para consulta. Os links abrem o navegador da estação atual; a leitura é compartilhada com o celular, que também mostra o endereço.

O desktop mantém visíveis a estação física, a instituição, a sessão e a rede local.
Terminal e Arquivos identificam separadamente seu alvo como local ou remoto, com o
alcance observado a partir da estação. Alterar esse alvo não troca a origem dos comandos,
a conta nem o computador usado pelo navegador. Os seletores acompanham a troca de posto.

`Ctrl+K` abre o menu de aplicativos e a pesquisa unificada. O catálogo agrupa os aplicativos
por categoria e a pesquisa aceita texto parcial sem distinguir capitalização ou acentos.
Setas e Enter abrem o resultado. Arquivos só aparecem quando pertencem ao alvo atual e
são acessíveis a partir da estação; a busca não consulta outras máquinas nem antecipa
conteúdo protegido. O dash diferencia aplicativo fechado, ativo, aberto e minimizado por
símbolo e texto, além de preservar a ordem de uso recente.

Os controles de todas as janelas seguem a mesma ordem e o mesmo afastamento na barra de
título: minimizar (`−`), maximizar/restaurar (`□`/`▣`) e fechar (`×`), com dicas de teclado.
Minimizar oculta a janela sem encerrar o aplicativo; o dash e seu menu contextual a
restauram. Fechar remove o aplicativo do conjunto em execução. Rascunhos do editor e do
Papo permanecem no estado da estação e reaparecem ao reabrir, sem perda silenciosa de
alterações. Um clique na barra mantém a disposição atual. Um duplo clique maximiza uma
janela livre ou encaixada e restaura uma janela maximizada. O botão central indica a
próxima ação na dica de teclado.

O arraste começa com um deslocamento de 6 pixels na área de trabalho. Ao soltar uma janela
do encaixe ou da maximização, ela recupera o tamanho livre anterior. O cursor mantém a
mesma altura e a posição horizontal proporcional na barra até atingir os limites da área útil.
Somente janelas livres exibem as quatro bordas e os quatro cantos de redimensionamento.

Arraste até o topo para maximizar ou até uma lateral para encaixar. A prévia translúcida
mostra o destino. Para organizar duas janelas visíveis, use `Ctrl+Shift+L` ou clique com o
botão direito na barra de título e escolha **Organizar duas janelas lado a lado**.
Quando faltar largura, as janelas ficam uma acima da outra. Se também faltar altura,
o comando de organização preserva a disposição atual. O menu também oferece minimizar,
maximizar ou restaurar, encaixar à esquerda ou à direita e fechar.

Ao reabrir o desktop ou carregar um save, a janela ativa é retomada com foco na própria
ferramenta; um Terminal aberto ao fundo não recebe a digitação. Durante o uso, cada janela
retoma seu último controle focado quando ele ainda existe. Minimizar ou fechar a janela
ativa transfere o foco para a janela usada mais recentemente, ou para o dash quando não há
outra. Ocultar uma janela não ativa preserva o foco atual.

`Ctrl+Tab` e `Alt+Tab` alternam janelas em ordem de uso recente (`Shift` inverte), `Tab`
percorre os controles da região focada e `F6` alterna painel superior, dash e janela ativa
(`Shift` inverte), permitindo sair do editor, onde Tab continua inserindo tabulação.
`Alt+F9` minimiza, `Alt+F10` maximiza, `Alt+←/→` encaixa e `Ctrl+W` fecha a janela simulada.
No navegador, `Ctrl+L` seleciona o endereço e `F5` atualiza. `Esc` cancela primeiro o
arraste de um atalho e depois fecha menu contextual, pesquisa, aviso ou detalhes de rede;
sem essas sobreposições, levanta da estação.

Posição, dimensões livres, modo de encaixe, visibilidade e janela ativa são gravados por
computador no estado da estação, sem migrar a geometria de um posto para outro. Em
resoluções menores, como 1024x600, os controles permanecem dentro da área visível e as
janelas encaixadas continuam cabendo na tela.

Saves antigos recebem Terminal, Arquivos e Navegador como atalhos. Duplo clique, Enter ou
Espaço abrem; clique simples seleciona; arraste após 6 pixels lógicos move para a célula
livre mais próxima. Esc ou perda de foco cancela o movimento. O botão direito abre menus
na área, nos ícones e no dash, delimitados pela viewport e fecháveis por Esc ou clique
externo. Configurações → **Área de trabalho** adiciona, remove, reordena e organiza os
atalhos e restaura o padrão. IDs e posições são persistidos por computador; uma lista nula
migra o padrão legado, enquanto uma lista vazia preserva a escolha de não ter atalhos.

A escala do MouriscoOS pode ser 80%, 100%, 125% ou 150%, independentemente da escala geral
do jogo. A raiz usa coordenadas lógicas e uma envolvente rolável: em telas pequenas com
escala alta, a rolagem mantém os controles acessíveis sem cortá-los. Os gestos das janelas
e dos ícones convertem deltas pela transformação da área. Temas claro e escuro usam foco,
seleção e estado também por contornos, símbolos e espessura de borda, não somente por cor.

O conteúdo das janelas oferece rolagem quando necessário e acompanha o foco de teclado.
Favoritos, rotas e ações dos arquivos quebram em linhas com espaço reduzido ou texto maior;
o explorador permite ajustar a divisão entre árvore e editor. Configurações move suas
categorias para o topo em janelas estreitas. Essas preferências e interações não produzem
evidência técnica nem concedem vínculos institucionais.

## Ciclo de vida e save

`Partida` conserva o mundo durante o descarregamento das cenas. Criar uma cena monta as vistas e restaura seus computadores; não repõe o estado inicial dos equipamentos. `JogoRestaurado` restaura as interfaces também ao carregar um save na mesma cena.

O conteúdo do save é `correio-extensao-1`, compatível por migração com `inscricoes-1`, `telecentro-1`, `estacoes-1`, `colegio-1`, `grafica-1` e `homelab-1`. Inscrições antigas sem protocolo recebem identificadores determinísticos; a migração preserva o restante do estado e acrescenta a divulgação à agenda. As confirmações ausentes são entregues uma única vez quando a partida observa o registro. IDs de entrega, mensagens, links e leitura são persistidos com o mundo. Saves anteriores recebem também os estados locais e arquivos ausentes preservando configurações, falhas, evidências e progresso. A migração a partir de `estacoes-1` mantém as preferências já incorporadas ao save; a importação do antigo `mourisco-desktop.cfg` fica restrita aos conteúdos anteriores e ao computador pessoal. Som, vídeo e controles do jogador continuam em `opcoes.cfg`.

## Telecentro

`RedeTelecentro` cadastra P01–P10 (acesso público), E01/E02 (extensão e pesquisa) e A01 (recepção). A cena física associa o código de cada monitor à sua `MaquinaId`; os treze postos abrem a mesma implementação do MouriscoOS com estado próprio. Os modelos e suas coordenadas vêm da planta JSON; o estado técnico pertence ao `Mundo`.

A rede pública usa `10.42.10.0/24` e o perfil `telecentro-publico`. Equipe e recepção usam `10.42.20.0/24` e o perfil `telecentro`. Terminais de segmentos diferentes não acessam os arquivos uns dos outros. O roteador de casa e as falhas da gráfica não alteram a conectividade da sede. As máquinas oferecem diagnóstico básico, arquivos locais e navegador; os chamados próprios de rede/manutenção são uma etapa de conteúdo posterior.

As três páginas institucionais compartilham o símbolo próprio da Empresa Pública e seu crédito de sustentação. A presença física numa estação da equipe não concede vínculo institucional: `/gestao` continua exigindo conta e vínculo, e a inscrição universitária depende do ingresso previsto na campanha.

Mudanças nos desktops e nos serviços são pontos seguros de gravação. Preferências, sessões e inscrições não avançam as gerações técnicas dos chamados. Uma consulta ao portal existente pode produzir evidência; a comprovação continua exigindo origem, conteúdo e geração corretos.

## Validação

`dotnet run --project tests/Manguinhos.Motor.Testes` valida isolamento, alcance, migração, persistência, histórico e inscrições. `bash tests/Manguinhos.Desktop.Testes/verificar.sh` executa o Godot numa cópia temporária com perfis de dados isolados, incluindo troca real entre colégio/quarto e restauração em outro processo. Não utiliza o save do jogador.

## Terminal do MouriscoOS (M5.2.3)

- **Histórico persistido por computador**: armazenado em `EstadoEstacao.HistoricoTerminal` (campo opcional/anulável para compatibilidade com saves antigos), limite de 200 entradas, ignorando comandos vazios e duplicatas consecutivas.
- **Autocompletar seguro (`Tab`)**: completa comandos da máquina alvo, argumentos comuns e caminhos acessíveis. Verifica `Computadores.Acessivel` antes de listar caminhos, impedindo vazamento de arquivos ou credenciais de máquinas inacessíveis.
- **Pesquisa reversa (`Ctrl+R`)**: busca incremental case-insensitive no histórico do computador atual; `Ctrl+R` repete para ocorrências anteriores, `Enter` executa, `Tab`/`→` aceita para edição e `Esc`/`Ctrl+G`/`Ctrl+C` cancela restaurando a linha anterior sem fechar a janela nem sair da estação.
- **Atalhos contextuais**: `Ctrl+L` limpa a tela; `Ctrl+C` cancela a linha/busca atual; `Ctrl+Shift+C` copia seleção; `Ctrl+Shift+V`/`Ctrl+V` cola sanitizando quebras de linha; `Ctrl+A`/`Ctrl+E` movem o cursor ao início/fim; `Ctrl+U`/`Ctrl+K`/`Ctrl+W` apagam até o início, até o fim ou a palavra anterior (com linha vazia, `Ctrl+W` fecha a aba ou janela); `Ctrl+Shift+T`/`Ctrl+Shift+W` abrem e fecham abas; `Ctrl+PageUp`/`PageDown` (e `Ctrl+Tab`/`Shift+Tab` com múltiplas abas) alternam abas; `PageUp`/`PageDown` rolam a saída.
- **Abas e sessões**: até 6 abas por janela, com máquina alvo, diretório (`cd`/`pwd`), rascunho, cursor, buffer (limite de 400 blocos) e rolagem independentes. Minimizar preserva todas as abas; fechar a última aba encerra a janela.
- **Limitações conhecidas**: `Ctrl+K` apaga até o fim da linha quando o campo de entrada do terminal tem foco; fora dele continua abrindo a pesquisa unificada. `Ctrl+C` sempre cancela a linha/busca (cópia dedicada em `Ctrl+Shift+C` e menu de contexto).
