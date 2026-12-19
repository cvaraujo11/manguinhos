# Manguinhos — pivot do Game NODO para PC em Godot 4

**Registro:** 17/10/2026, horário de Brasília. Complementa e, onde indicado, substitui [GAME_NODO_ESCOPO.md](referencia/GAME_NODO_ESCOPO.md).

**Atualização (17/10/2026, madrugada):** a campanha passou a ser escola → universidade e Empresa Júnior → concurso, e a Empresa Júnior substitui a startup. Manguinhos é o bairro da protagonista, que é mulher. Detalhes e decisões em [LORE.md](LORE.md).

Este documento separa **decisão** (dita pelo usuário), **proposta** (sugestão a validar) e **herança** (o que já existe no `game-nodo/`).

## 1. Decisões do usuário (17/10/2026)

| Tema | Decisão |
|---|---|
| Plataforma | PC. O caminho mobile (Capacitor/Google Play) deixa de ser prioridade. |
| Perspectiva | Mesma perspectiva do IT Specialist Simulator: o jogador está num cenário construído e usa o computador dentro dele. |
| Engine | Godot 4, escolhida em 17/10/2026. |
| Repositório | Repositório próprio, separado do `transpetro` (17/10/2026). |
| Nome | **Manguinhos** (17/10/2026). O nome NODO sai do jogo; as máquinas rodam o MouriscoOS e o assistente se chama Cobra (decisões de 17/10/2026, ver [roadmap.md](../roadmap.md)). |
| Referências | IT Specialist Simulator (Pixel Team RED, Acesso Antecipado na Steam desde 20/11/2025) para perspectiva, cenário e ciclo de chamados; The Lonely Hacker e a UI do NODO continuam como referência da estação. |

Continuam valendo do escopo anterior a lore em [LORE_NO_HOMELAB.md](referencia/LORE_NO_HOMELAB.md), princípios pedagógicos da seção 6 e os critérios de verificação (ferramentas mostram o mesmo mundo, evidência atual, falso sucesso recusado, dicas graduais).

## 2. O que muda em relação ao escopo anterior

| Item anterior | Situação após o pivot |
|---|---|
| React + Vite como cliente | Substituído por Godot 4. A UI React vira referência visual da tela do PC no jogo. |
| Motor TypeScript puro | Proposta: portar para C# no Godot, mantendo o motor sem dependência de cena (classe pura, testável). Os testes atuais servem como especificação. |
| Better Auth, Hono, Prisma, PostgreSQL | Proposta: fora do primeiro marco. Jogo single-player usa save local; Steam Cloud quando houver build na Steam. |
| Dexie/IndexedDB, conflitos entre dispositivos, Capacitor | Fora do escopo. |
| Item 12.6 (Android) | Encerrado pelo pivot. |
| Steam | Passa a ser o destino principal provável (prioridade entre Steam e outras lojas ainda em aberto). |

O código em `game-nodo/` permanece como referência e não é apagado.

## 3. Perspectiva e cenário (proposta)

O jogador se move em primeira pessoa por ambientes que mudam com a campanha. O computador é um objeto do cenário: ao interagir, a câmera foca o monitor e a estação NODO ocupa a tela.

| Contexto | Cenário inicial proposto |
|---|---|
| Homelab | Quarto no subúrbio carioca: PC montado com peças usadas rodando MouriscoOS (a distro fictícia que simula o Fedora), roteador, pequeno servidor. |
| Clientes do bairro | Gráfica: balcão, computadores, impressora em rede. Visitas presenciais para atender chamados. |
| Escola | Colégio federal (referência: Colégio Pedro II), poucas cenas. Ver [LORE.md](LORE.md). |
| Universidade e Empresa Júnior | Sede da Empresa Júnior e visitas ao setor de infraestrutura da instituição de pesquisa em saúde (referência: Fiocruz). |
| Infraestrutura pública | Sala de operação e datacenter de uma empresa pública fictícia (referência: Dataprev). |

Hardware físico (cabos, roteador, peças do PC) pode ter interação no mundo quando servir ao episódio. Exemplo: o cabo desconectado aparece no cenário e também no `ip addr`.

## 4. Ciclo de jogo (proposta)

- **Episódios** longos, como o homelab atual: implantar, operar, sofrer incidente, conter, recuperar e comprovar.
- **Chamados curtos** entre episódios, no estilo do IT: a gráfica e outros clientes pedem ajuda por mensagem; o jogador vai ao local ou acessa remotamente, diagnostica, aplica controles e comprova a solução.
- **Rastreabilidade de Segurança da Informação (proposta de 19/12/2026):** cada episódio e chamado referencia um ou mais IDs `Txx` do `ACERVO_SI` (`T01`–`T54`, priorizando **Tier 1** — ≥ 75% de recorrência em editais públicos 2022–2026). Normas e leis (`T13`, `T16`, `T17`, `T18`) orientam o contexto e as decisões da Cobra; controles técnicos (`T21`–`T23`, `T31`, `T32`, `T35`, `T38`, `T39`, `T44`, `T45`, `T48`, `T52`, `T53`) são praticados no terminal e no cenário. Ver mapeamento completo em [catalogo_chamados.html](../catalogo_chamados.html).
- **Progressão** pela confiança dos clientes e pelos marcos da história. Economia e reputação detalhadas continuam em aberto.

Não trazer do IT: volume de 150+ tarefas no primeiro marco, curso de programação dentro do jogo e foco em Windows/Active Directory. Linux segue como identidade: as máquinas rodam o MouriscoOS, que simula o Fedora com nome e logo próprios (decisão de 17/10/2026, ver [roadmap.md](../roadmap.md)).

## 5. Arquitetura no Godot (proposta)

| Camada | Direção |
|---|---|
| Motor | C# puro (sem `Node` do Godot): máquinas, arquivos, serviços, rede, evidências, gerações. Determinístico e testável com xUnit/NUnit fora do editor. |
| Conteúdo | Episódios, chamados e lore em arquivos de dados versionados (JSON ou recursos `.tres`). |
| Estação | UI da tela do PC em Control nodes do Godot, renderizada num `SubViewport` aplicado ao monitor. Terminal, Arquivos, Rede, Correio, Objetivos, Notas. |
| Mundo 3D | Cenas por ambiente; interação em primeira pessoa com objetos (PC, roteador, impressora, porta). |
| Save | Arquivo local com versão de formato e de conteúdo (como `versaoFormato`/`versaoConteudo` atuais). Steam Cloud depois. |
| Steam | GodotSteam ou Steamworks.NET, a validar quando houver build. |

Validar no protótipo: versão estável do Godot 4 com suporte a C# no Linux, legibilidade do texto no monitor em 1080p, entrada do terminal com teclado e alternância suave entre andar e usar o PC.

## 6. Primeiro marco proposto

**Homelab jogável em 3D**: o quarto da protagonista, o PC com a estação NODO e o episódio "Um serviço para chamar de seu" portado.

| Entrega | Evidência | Referência `ACERVO_SI` (proposta) |
|---|---|---|
| Cena do quarto | Andar, olhar e interagir com PC, roteador e servidor. | `T53` (camada física / ambiente) |
| Estação no monitor | Terminal e Arquivos funcionando sobre o motor portado. | `T31` (TCP/IP, DNS) |
| Motor portado | Testes equivalentes aos 16 do motor TS passando em C#. | Base determinística (evidência atual) |
| Episódio | Implantar portal, incidente em `portal.lab`, recuperação com evidência atual; HTTP 200 da manutenção recusado. | `T21`/`T22`/`T23` (TLS/hash), `T39` (spoofing/hosts hijack), `T32` (firewalld), `T48` (SELinux) |
| Narrativa | Conversa com a gráfica e reflexão final, como hoje. | `T13` (LGPD / dados de clientes) |
| Save | Fechar e reabrir retoma o mundo. | `T52` (continuidade / integridade de estado) |

**Implementado (17/10/2026):** tutorial de abertura no quarto, inspirado no início do IT (acordar, andar, celular, computador sem rede, cabo no roteador, ping). Detalhes em [PRIMEIROS_PASSOS.md](PRIMEIROS_PASSOS.md).

**Proposta (19/12/2026):** os 13 chamados da demo em [catalogo_chamados.html](../catalogo_chamados.html) passam a exibir rastreabilidade `Txx` (Tier 1–3) e o plano de migração de suporte de TI para Segurança da Informação / Blue Team. O motor C# atual ainda reflete o comportamento original; a portagem dos novos fluxos fica para a etapa 5.

Depois: 3 a 5 chamados curtos da gráfica, incluindo uma visita ao local.

## 7. Questões abertas

- Família de assets base dos interiores ([LORE.md](LORE.md), seção 5).
- Vínculo da Guanabara Jr. com a Fundação Manguinhos (proposta em [LORE.md](LORE.md), seção 2.1).
- ~~Mover-se pelo bairro ou trocar de cena por mapa~~: decidido em 17/10/2026, na demo a troca é pelo mapa no celular ([roadmap.md](../roadmap.md), M2a).
- ~~Lançamento~~: decidido em 17/10/2026, demo da Fase A na Steam (Next Fest) e no itch.io ([roadmap.md](../roadmap.md), seção 2).
- Itens ligados ao Marco Legal dos Jogos (classificação indicativa, INPI, fomento): propostas em [MARCO_LEGAL.md](MARCO_LEGAL.md).
