# Primeiros passos — tutorial de abertura

**Registro:** 17/10/2026. Pedido do Claudio: um onboarding inicial no Godot "tal qual" o do IT Specialist Simulator. Complementa [ESCOPO.md](ESCOPO.md), seções 3, 4 e 6.

Situação: **implementado** em código (motor com testes; Godot compilado na nuvem com `dotnet build`), **a validar** na janela do PC do Claudio. Visual em caixas e painéis provisórios, com as cores e fontes de [IDENTIDADE_VISUAL.md](IDENTIDADE_VISUAL.md).

## 1. Como o IT Specialist Simulator começa

Pesquisa na web em 17/10/2026 (página da demo na Steam, prévia da GameGrin, relatos de jogadores). Não joguei o jogo; o que segue é o que essas fontes descrevem.

| Momento | No IT |
|---|---|
| Antes de jogar | Escolha de idioma, criação do mundo e da dificuldade. O modo Fácil é o recomendado para quem não conhece TI e é o único com dicas. |
| Cena de introdução | Tutorial de movimento, interação e teclas de atalho, com texto de instrução no topo da tela (pequeno, segundo a prévia). |
| Primeiro objetivo | O personagem acorda no quarto sem Wi-Fi; a primeira tarefa é conectar à internet. **E** interage com tudo. |
| Ferramentas | Ao conseguir o emprego, recebe um tablet (**T**) com e-mails e tarefas; mapa (**M**) para achar impressoras, computadores e armário. |
| Depois | Tarefas com prioridade (crítica a baixa) e prazo, turno das 14h às 22h, wiki interna com instruções, save ao fim do dia. |
| Críticas | Jogadores relataram que o tutorial obrigava a refazer passos já feitos e que dava para travar o progresso; os desenvolvedores reforçaram a proteção do tutorial em patch. |

Fontes: [demo na Steam](https://store.steampowered.com/app/3388180/IT_Specialist_Simulator_Demo/), [prévia da GameGrin](https://www.gamegrin.com/previews/it-specialist-simulator-preview/), [página na Steam](https://store.steampowered.com/app/3266090/IT_Specialist_Simulator/), [relato no X](https://x.com/josethevrtech/status/1990239237409477071).

## 2. O equivalente em Manguinhos

| IT | Manguinhos |
|---|---|
| Idioma e criação do mundo | Tela inicial com o título (versão "bairro" do guia), a situação do protagonista e dois botões: **Começar** e **Pular tutorial**. |
| Acordar no quarto | Sábado de manhã no quarto em Manguinhos. |
| Texto de instrução no topo | Faixa no topo com "Primeiros passos · n/7", título e instrução em letra grande. A mesma instrução aparece no lugar do objetivo dentro da estação. |
| Sem Wi-Fi | O cabo de rede azul do computador está solto do roteador. O NODO avisa que não há rede e o monitor mostra "SEM REDE". |
| Tablet (T) | Celular (**C**): mensagem da gráfica com as duas respostas de `Narrativa.RespostasGrafica`, e aba de tarefas. |
| Conectar à internet | Diagnosticar com `ip addr` (eth0 NO-CARRIER), levantar, encaixar o cabo no roteador com **E** e comprovar com `ping 192.168.10.1`. |
| Emprego e chamados | Fora deste tutorial. Ao concluir, o episódio do homelab segue como antes; os chamados da gráfica vêm depois (escopo, seção 6). |

Passos, na ordem mostrada:

1. **Acordar:** girar a visão com o mouse (1 radiano no total).
2. **Levantar:** andar 2 m com WASD ou setas.
3. **Mensagem da gráfica:** abrir o celular (C) e responder.
4. **Ligar o computador:** E no computador.
5. **Sem internet?:** `ip addr` no computador enquanto o cabo está solto.
6. **Conferir o cabo:** Esc para levantar, E no roteador.
7. **Comprovar:** `ping` do computador ao roteador ou ao servidor.

## 3. Regras (motor, `PrimeirosPassos.cs`)

- Os fatos valem em qualquer ordem: quem anda antes de olhar, ou religa o cabo antes do `ip addr`, não refaz nada. É a lição tirada da crítica ao IT.
- Falsos sucessos recusados, como no resto do motor: ping ao próprio computador (`127.0.0.1`, `192.168.10.10`) não comprova o cabo; ping a partir do servidor não comprova a rede do computador; mexer no cabo depois do ping invalida a comprovação (geração antiga).
- Sem cabo, o computador não resolve nomes pelo DNS do roteador, `curl`, `ping`, `host` e `dig` falham com "Network is unreachable", e os comandos no roteador e no servidor são recusados (a estação chega a eles pela rede).
- Encaixar ou soltar o cabo é uma ação do mundo (`Acao.Cabo`): avança a geração e, com o episódio concluído, reabre a recuperação.
- Concluído (ou pulado), o tutorial não regride.

## 4. Fica para depois (proposta)

- Save do progresso do tutorial junto com o save local do mundo.
- Fontes OFL embarcadas em `game/fontes/` (a nuvem não conseguiu baixar; hoje `SystemFont` usa Atkinson Hyperlegible, JetBrains Mono e Bebas Neue se instaladas, com DejaVu como alternativa).
- Mapa (M) só fará sentido quando houver mais de um ambiente.
- Dicas por dificuldade, como no modo Fácil do IT.
