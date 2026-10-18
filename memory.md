# Memória para quem assume o M5 do zero

Escrito em 17/10/2026, ao fim da sessão que fez o M2b, o M3, o M4, o app Som e a troca do M6. É o que eu gostaria de saber se começasse o M5 sem contexto. Fonte de verdade das decisões: `roadmap.md`, `docs/ESCOPO.md`, `docs/LORE.md` e `CLAUDE.md`. Se este arquivo divergir deles, eles vencem.

## 1. O que é o M5

`roadmap.md`, seção 2: **"M5. Acabamento de demo: menu, opções, tela de carregamento, áudio básico, 60 FPS na RX 580. Pronto quando: uma pessoa de fora joga do início ao fim sem ajuda."**

O critério de pronto é de **playtest**, não de código. Planeje desde o início um teste com alguém que nunca viu o jogo, anotando onde a pessoa trava.

### O que já existe (não refaça)

| Item | Onde | Situação |
|---|---|---|
| Tela inicial | `game/scripts/TelaInicial.cs` | Continuar, Novo jogo, Novo jogo sem tutorial. Sem opções, sem créditos, sem sair |
| Tela de carregamento | `game/scripts/Partida.cs` (`Carregar`, `MontarTelaCarregando`) | Funciona na troca de cena pelo Mapa; não tem dicas como no IT Specialist Simulator |
| Fim da demo | `Partida.MostrarFimDaDemo` | Resumo (chamados, nível, reputação, simulado) e botão Sair, ao dormir na noite da segunda |
| Áudio | `game/scripts/celular/Musica.cs` | **Só** o player do app Som. Não há nenhum efeito sonoro, nem ambiente, nem bus de áudio além do Master |
| Opções | — | **Não existem.** Nem volume, nem sensibilidade do mouse, nem resolução, nem SSAO |
| Save | `game/scripts/SaveJogo.cs` + `src/Manguinhos.Motor/Save.cs` | `user://save.json` (no Linux: `~/.local/share/godot/app_userdata/Manguinhos/save.json`). Formato 1, conteúdo `colegio-1`, migra `grafica-1` e `homelab-1` |
| FPS | — | **Não medido depois do M3 e do M4.** Medição antiga: 100 FPS no Linux e no Wine (M2b) |

### Lacunas que eu já sei (bom material para o M5)

- Barra de progresso do app Som só atualiza ao tocar num botão; não há indicador de música na barra de status do celular.
- Painel do relógio (HUD, `game/scripts/Hud.cs`) ainda usa o verde-fósforo antigo (`Paleta.FosforoApagado`), fora da identidade MouriscoOS/Adwaita.
- Chamados que vencem durante a noite derrubam a reputação; sem jogar, ela chega a 0. Bom para testar o equilíbrio de prazos no playtest.
- Ao pular de horário (dormir, simulado), chamados entregues no salto ganham prazo contado da hora em que ela acorda (`Rotina.Entregar` usa o minuto atual). Comportamento aceito, mas confira se confunde o jogador.
- Lab: projetor, access point, tela de projeção, caixa de ferramentas, kit de crimpagem, caixa de cabo, patch cord e HD de reserva já são as peças do Argon (`game/assets/modelos/ia/laboratorio/chamados/`, 8 de 8 aprovadas). Só o controle do projetor ainda é uma caixa simples em `Laboratorio.CriarEquipamentosDosChamados`. Depois de puxar assets novos, rode `godot --headless --path game --import`, senão as peças não aparecem.

## 2. Regras do projeto (do usuário, valem sempre)

- Tudo em **português brasileiro**: produto, docs, nomes no código (Mundo, Rotina, Acao), commits.
- `src/Manguinhos.Motor` é C# puro: **sem Godot, disco, rede ou relógio real**. Ações produzem um `Mundo` novo; alteração relevante avança a geração.
- **Toda regra nova do motor ganha teste** em `tests/Manguinhos.Motor.Testes` (arquivos `Testes*.cs`, registrados no `Program.cs`). Rode `dotnet run --project tests/Manguinhos.Motor.Testes` antes de cada commit. Hoje: **144/144**.
- **60 FPS em 1080p na RX 580** (PC: Athlon 240GE, RX 580, Linux). Sem SDFGI. SSAO ligado por padrão; `-- --sem-ssao` desliga para medir.
- Commits pequenos, em português, terminando com as linhas de coautoria do agente que você for.
- **Não faça push nem PR sem perguntar.** O usuário autoriza merge e push caso a caso.
- Falsos sucessos devem falhar na verificação. É o diferencial do jogo; não crie atalho que o contorne.
- Instituições reais só como referência: no jogo são Colégio Imperial, Universidade Federal da Guanabara, Guanabara Jr., Fundação Manguinhos e Empresa Pública de Infraestrutura e Sustentação Tecnológica. Distro do jogo: **MouriscoOS** (visual Fedora/GNOME/Adwaita, nome próprio). O nome NODO saiu do jogo. A assistente é a **Cobra**.
- Nada de marca, banda, clube ou pessoa real em asset. Pôsteres e bandeira do quarto são fictícios (Raiz do Jacarezinho Sound, Fusível Queimado, Esporte Clube Amorim: decisão do usuário).
- Música no player: só com licença de uso **comercial** (CC0, CC BY, CC BY-SA ou autorização escrita). NC não serve nem para a demo. Ver `game/assets/musica/LICENCAS.md`. Pendências: Davzera (independente, Bahia, EP "Vale do Silício"; licença das faixas do SoundCloud não conferida) e BNegão (*Enxugando Gelo* é CC BY-NC-SA, precisaria de autorização).

## 3. Mapa do código

| Parte | Arquivo |
|---|---|
| Estado e ações | `src/Manguinhos.Motor/Mundo.cs`, `Homelab.cs` (Acao, Aplicar, HTTP, episódio do sábado) |
| Dia, agenda, chamados | `Rotina.cs`, `AgendaHomelab.cs` (todos os itens da agenda), `Calendario.cs` (horários, dormir, simulado) |
| Gráfica (M2b) | `GraficaBairro.cs`, `TerminalGrafica.cs` |
| Laboratório (M3) | `LaboratorioColegio.cs`, `TerminalLaboratorio.cs` (PC 07, PC 05, PC do professor, switch) |
| Domingo do homelab (M4) | `ServidorCasa.cs` (enable, firewalld, SELinux) e os comandos em `Terminal.cs` |
| Cobra | `Cobra.cs` (dicas observe/interprete/aja, comentário em recusa) |
| Save | `Save.cs` (versões, migração, `PontoSeguro`) |
| Partida (autoload) | `game/scripts/Partida.cs`: dona do Mundo, Dia, Celular, Save; troca de cena; sincroniza falhas dos chamados |
| Cenas | `game/cenas/Quarto.tscn` (+ `MontagemQuarto.cs`, `Tutorial.cs`), `Grafica.tscn`, `Laboratorio.tscn` (montadas por código com `lugares/MontadorSala.cs`) |
| Estação (tela do PC) | `game/scripts/Estacao.cs` (terminal, arquivos, Cobra), tema em `TemaMourisco.cs` |
| Celular | `game/scripts/Celular.cs` + `celular/App*.cs` (Papo, Chamados, Mapa, E-mail, Horário, Som) |

A demo: **sábado** (tutorial, portal no homelab, 4 chamados da gráfica), **domingo** (3 incidentes no servidor de casa às 8h, 11h e 15h), **segunda** (simulado 8h até 8h15 de tolerância; chamados do laboratório às 13h, 14h30 e 15h30 se ela estiver no colégio). Dormir na noite da segunda encerra a demo. Relógio: 1 hora de jogo = 2 minutos reais (`Dia.MinutosPorSegundo`).

## 4. Como testar sem perder tempo

- **Roteiro temporário:** o jeito que funcionou para testar cenas foi um `game/scripts/RoteiroTeste.cs` (Node com `_Process` que restaura um `EstadoJogo`, aplica ações, posiciona uma `Camera3D` e salva PNG do viewport) registrado como autoload temporário em `game/project.godot`, rodando `timeout 60 godot --path game --resolution 1280x720`. **Apague o arquivo e restaure o `project.godot` antes de commitar.**
- **Proteja o save do usuário:** se o teste clicar em Continuar ou criar jogo, faça backup de `~/.local/share/godot/app_userdata/Manguinhos/save.json` antes e devolva depois.
- **FPS:** `godot --path game --print-fps` imprime o FPS a cada segundo. Meça cada cena (Quarto, Gráfica, Laboratório) parado e andando, com e sem `-- --sem-ssao`, em 1920x1080. O alvo é 60 com folga.
- **Importar assets novos:** `godot --headless --path game --import` gera os `.import`; commite os `.import` junto com os GLB.
- **Build e loja:** `ferramentas/publicar_itch.sh` (`--exportar`, `--simular`, `--so-linux`, `--so-windows`, `--publica`). A chave do butler fica em `~/.config/itch/manguinhos_api` e só entra via `BUTLER_API_KEY="$(tr -d '\n\r ' < ~/.config/itch/manguinhos_api)"`; nunca imprima nem commite. Projeto: `ludobezerra/manguinhos`, restrito. `--publica` recusa build com peça "só para prova" (hoje não há nenhuma). Windows testa no Wine 10.

## 5. Armadilhas que já custaram tempo

- O atalho do Godot no menu não carregava o `~/.bashrc` e dava "Unable to load .NET runtime". Corrigido em `~/.local/share/applications/godot-mono.desktop` com `DOTNET_ROOT=/home/eu/.dotnet`. Pelo terminal, `godot` já acha o .NET.
- `pkill -f "godot --path ."` matou o shell do agente uma vez. Mate pelo PID.
- `git commit -am` leva junto edições não planejadas; confira `git status` antes.
- Workers de geração 3D no Colab: a VM L4 pode sumir sem aviso (aconteceu em 17/10). Baixe o resultado por lotes, confira `colab --auth=oauth2 sessions` antes de cada passo, e nunca encadeie o vigia de consumo com outro comando (`vigiar && ...` prende o terminal). Use o painel: `python3 ferramentas/painel_pipeline.py --saldo-inicial SALDO` (alerta de sessão que sumiu e de worker sem produzir). Conferidor de GLB: `python3 ferramentas/ia3d/verificar_prontidao.py PASTA`. Pipeline completo em `pipeline.md`.
- Rótulo com quebra de linha dentro de `CenterContainer` precisa de largura mínima, senão quebra palavra a palavra (aconteceu na tela de fim da demo).

## 6. Pendências fora do código

- Checar o nome **MouriscoOS no INPI** antes da página na Steam (M6).
- Licença de música (Davzera ou outro artista) para o app Som.
- Callboard (`callboard list`) guarda o backlog do projeto; os itens B-omu7 e B-nnmt foram fechados nesta sessão.

## 7. Uma sugestão de ordem para o M5

1. Medir FPS das três cenas e corrigir o que passar do orçamento (meia hora para medir; o conserto depende do que aparecer).
2. Opções mínimas: volume (Master, música, efeitos), sensibilidade do mouse, SSAO liga/desliga, tela cheia. Gravar em `user://opcoes.cfg`, fora do save do jogo.
3. Áudio básico: buses Master/Música/Efeitos, sons de interação (tecla, clique, porta, celular vibrando, aviso de chamado) e ambiente por cena (rua, ventilador, ar-condicionado). Só com licença comercial (CC0 é o mais simples).
4. Menu: Opções, Créditos (incluir as licenças de `assets/**/LICENCAS.md` e da música) e Sair; Esc no jogo abre pausa.
5. Dicas na tela de carregamento.
6. Playtest com uma pessoa de fora, do início ao fim da demo, sem ajuda. Anotar onde travou e ajustar dicas e prazos.

## 8. MouriscoOS e Papo (17/10/2026)

Foi feito um passe visual e funcional no desktop MouriscoOS, além de um ajuste visual simples no celular. O trabalho preservou os arquivos de abertura/transição que estavam sendo editados em outro chat.

- Desktop: preferências próprias em `user://mourisco-desktop.cfg`; temas claro/escuro, papéis de parede, cores de destaque e tamanho do texto. Janelas arrastáveis, redimensionáveis, maximizáveis, minimizáveis e encaixáveis nas laterais; dock com indicadores de apps abertos e não lidos.
- Apps existentes do desktop: Configurações com Aparência/Rede/Som/Sobre; Correio e Chamados ligados à rotina real; Registros consultam histórico existente; Arquivos/Editor preservam rascunhos por máquina e caminho. O editor não executa Python/Flask.
- Assets visuais autorais em `game/assets/mourisco/` (Castelo, bairro, cabos, símbolo e celular), com guia em `LEIAME.md`.
- Celular: removida a película quebrada e ajustada a moldura, bandeja de apps, ícones, navegação e fundo para combinar com MouriscoOS. Mantidas as seis aplicações existentes e os controles de som/vibração.
- Papo: desktop e celular compartilham a mesma implementação de conversas e o estado de leitura; os quatro contatos disponíveis são Cobra, Gráfica do bairro, Professora do laboratório e Mãe. Respostas e mensagens da Cobra aparecem nos dois dispositivos, sem duplicar respostas; janela desktop oculta não marca conversa como lida. A professora continua sem mensagens até haver conteúdo de lore.
- Os testes de interface ficaram em `tests/Manguinhos.Desktop.Testes/` e o roteiro é `verificar.sh`. Na última validação: 90 verificações de interface e 144 testes do motor aprovados. Prévia do Papo: `/tmp/manguinhos-desktop.hjqDFO/papo-contatos.png` (arquivo temporário, pode deixar de existir).
- O jogo já estava aberto com uma build antiga durante a implementação. Para ver as alterações no jogo real, reinicie pelo editor do Godot para compilar/carregar a build nova; o processo aberto foi preservado para não interromper a sessão do usuário.
- Arquivos de implementação incluem `game/scripts/Estacao*.cs`, `game/scripts/Janela.cs`, `game/scripts/mourisco/PreferenciasDesktop.cs`, `game/scripts/celular/AppPapo.cs`, `game/scripts/celular/TemaCelular.cs`, `game/scripts/celular/FundoTela.cs` e `game/scripts/papo/`. Antes de mexer em arquivos compartilhados, confira `git status`: há alterações preexistentes de outro chat, especialmente em aberturas/transições, HUD, tema global e `Celular.cs`.

## 9. Luz por hora, marcas das ações e vestígios nos interiores (18/10/2026)

Pedido do usuário depois do Castelo Mourisco: levar para os interiores da demo o que o castelo ensinou (o mundo mostra o estado). Três frentes, todas **implementadas** nas três cenas; nenhuma foi testada pelo usuário no PC ainda.

| Frente | O que faz | Onde |
|---|---|---|
| Luz por hora | Sol (altura, giro, cor, energia), céu, luz ambiente e névoa seguem `Rotina.Minuto`, interpolando quadros de 0h a 24h. Cada cena mantém o giro do sol do meio-dia que desenhou. Claridade de janela/porta acompanha o sol; à noite a sombra do sol desliga (`Visible = false`) e, no quarto, a lâmpada do teto acende (OmniLight sem sombra + bulbo emissivo) | `game/scripts/LuzDoDia.cs`; ligada em `MontagemQuarto.Montar`, `Grafica.CriarLuz` e `Laboratorio.CriarLuz` |
| Marcas das ações físicas | Gráfica: folha do último teste na bandeja, legível com [E] (regra no motor: `GraficaBairro.Folha`, que avisa quando a folha é de antes da última mudança); ponta de papel presa na frente com papel atolado; folha amassada no chão depois de desatolar; pilha de pedidos prontos no balcão (`Impressos`), com o nome do último. Laboratório: com o HD trocado, o de reserva sai da mesa do professor e o velho fica ao lado do PC 05 com etiqueta "DEFEITO"; depois de crimpar, o kit sai da caixa e vai para a bancada do PC 07 com a ponta cortada | `Grafica.CriarMarcas/AtualizarMarcas`, `Laboratorio.CriarMarcas/AtualizarMarcas` |
| Vestígios de gente | Recados nos monitores enquanto o chamado está pendente ("NÃO USAR — Valdir" no PC 05, "sem internet — 3º A" no PC 07); agradecimentos depois de resolvido (Regina no quadro branco, Valdir perto do rack, dona da gráfica na parede); aviso escrito "SEM INTERNET HOJE" com o roteador travado; garrafa térmica, caneca e diário da professora na mesa a partir das 13h; recado da mãe na porta do quarto na manhã da segunda | os mesmos métodos e `Quarto._Ready` |

Peças de apoio: `MontadorSala.Grupo`, `Bilhete`, `Texto(..., pai, inclinacao: -90)` para etiqueta deitada, `Colocar(..., pai)`, `Papel` devolve a malha. `Partida.Ouvir` ganhou `rotina:` (assina `Dia.Mudou`, que dispara a cada minuto de jogo: o que roda ali precisa ser barato). Motor: 145/145 testes. Desktop (`verificar.sh`): 93 verificações.

### Como foi verificado sem o PC do usuário

- Na nuvem: .NET 8 instalado com `dotnet-install.sh`; Godot 4.7.2 .NET baixado do GitHub; `--headless --import` e cada cena rodada com `--quit-after`, sem erro novo (o aviso de vazamento ao sair já existia antes).
- Capturas: `xvfb-run` + `--rendering-driver opengl3` (llvmpipe, renderizador de compatibilidade, **não** o Forward+ do jogo) com um `RoteiroTeste.cs` temporário como autoload (receita da seção 4), restaurando estados com `Partida.Restaurar` e câmera própria. Para o quarto, esconder os `CanvasLayer`, senão a tela inicial cobre a cena. O roteiro foi apagado e o `project.godot` restaurado antes do commit.

### Pendências

- **Conferir no PC, no Forward+:** a cor do céu à noite (no renderizador de compatibilidade, o vidro da janela do quarto ficou azul num ângulo), a mancha de sol nas horas extremas e os 60 FPS na RX 580. A luz por hora não cria luz com sombra; a única luz nova é a lâmpada do quarto, sem sombra.
- Tamanho e legibilidade dos recados a 1080p.
- A garrafa térmica da professora ficou perto da borda da mesa; ajuste fino se incomodar.
