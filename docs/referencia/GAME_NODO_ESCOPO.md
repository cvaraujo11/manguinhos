# Game NODO — novo escopo e contexto para continuidade

**Registro:** 16/10/2026 · **Idioma do produto:** português brasileiro.

**Repositório:** `cvaraujo11/transpetro` · **Branch de trabalho:** `game-nodo`.

**Origem:** branch `main`, commit `90f8433adde0d00bb7413dd863af4aa093786476`.

O nome solicitado foi “Game NODO”; `game-nodo` é sua forma válida para a branch, pois referências Git não aceitam espaços.

Este documento transfere o contexto da conversa para uma LLM que continuará o projeto em outro chat, na cloud. Registra a direção do novo NODO, as escolhas técnicas discutidas e uma proposta de primeiro episódio. A base, as contas, a casca React e o primeiro episódio técnico de homelab foram implementados nas etapas registradas no item 12. A lore tem alinhamentos iniciais em [docs/LORE.md](docs/LORE.md); seu detalhamento e os capítulos seguintes continuam em desenvolvimento.

## 1. Visão do produto

NODO será um jogo de simulação de carreira em infraestrutura de TI, com mundo persistente, narrativa e progressão de responsabilidade. O jogador começa implantando e mantendo um homelab simples, passa a trabalhar em uma startup e chega à operação de infraestrutura crítica de uma empresa pública de grande porte.

O aprendizado acontece ao construir, observar, configurar, diagnosticar, corrigir e manter ambientes que continuam existindo depois de cada atividade. As consequências técnicas e narrativas dão contexto ao conteúdo. A lore será desenvolvida em diálogo com o usuário.

O projeto atual do repositório fornece a referência visual e de experiência. A intenção expressa foi preservar a UI/UX como ponto de partida e construir a nova experiência do zero. O motor, a campanha, a autenticação e a persistência devem ser projetados para esse novo objetivo.

## 2. Decisões, direções e pontos abertos

| Tema | Registro da conversa | Situação |
|---|---|---|
| Identidade | Manter o nome NODO como identidade do jogo. “Game NODO” identifica esta frente de trabalho. | Definido |
| Progressão | Homelab → startup → atuação sênior em infraestrutura pública crítica. | Definido como direção da campanha |
| Narrativa | Cotidiano realista no subúrbio carioca; identidade construída ao longo do ensino médio, graduação/estágio e atuação sênior/doutorado. Detalhes em [docs/LORE.md](docs/LORE.md). | Alinhamentos iniciais definidos; desenvolvimento em diálogo |
| Referência | The Lonely Hacker inspira a experiência de operar ferramentas dentro de um mundo de jogo. O NODO existente fornece a referência de UI/UX. | Definido como referência |
| Cliente | Seguir com React web; a escolha final do usuário foi “Acho que iremos seguir com react mesmo”. | Decisão explícita |
| Base do cliente | React + Vite + TypeScript; motor TypeScript independente da interface. | Direção técnica consolidada |
| Backend | Node + Hono, Better Auth, Prisma e PostgreSQL. | Stack consolidada na conversa |
| Hospedagem | Infraestrutura própria em contêiner ou VM; proposta de Docker Compose dentro de uma VM Linux. | Preferência explícita por hospedagem própria; topologia proposta |
| Android | Capacitor como caminho previsto para gerar o aplicativo e publicar na Google Play. | Direção proposta, a validar com um protótipo |
| Steam | Há interesse em uma versão para Steam. O empacotamento desktop continua por definir. | Destino futuro; sem obrigação de entrega no primeiro episódio |
| Escopo inicial | Um episódio completo de homelab, com conta e progresso salvo. | Proposta de primeiro marco |
| Monetização, orçamento e lançamento | Não foram definidos. | Em aberto |

Unity e React Native foram avaliados durante a conversa. A discussão terminou com a escolha de React. Supabase foi uma recomendação inicial para infraestrutura gerenciada; a direção foi depois ajustada à preferência por Prisma, Better Auth e hospedagem própria. Essas alternativas não compõem a stack de partida deste documento.

O primeiro desenvolvimento pode assumir campanha individual e uma infraestrutura compartilhada de backend para vários jogadores. Cooperação e multiplayer não foram especificados; essa premissa deve permanecer identificada como proposta.

## 3. Relação com o NODO existente e organização da branch

**Atualização de 16/10/2026:** por solicitação do usuário, a branch foi limpa para conter apenas o jogo e suas referências. Foram removidos o acervo de estudos, a triagem, os materiais de concursos, o site de consulta e sua publicação automática. Esses arquivos continuam disponíveis no histórico Git e na branch `main`.

A estrutura atual está descrita no [README.md](README.md). Foram preservados:

- Seis laboratórios didáticos e duas gerações de interface NODO, com testes e configurações de build em `jogos/`.
- NODO v2 em `jogos/src/nodo2/`, com casca, aplicativos, domínios, perfis, casos e temporadas.
- Backend Hono/Prisma com execução local em SQLite e adaptação para Cloudflare D1.
- Implementação de sincronização ao vivo por Worker, Durable Object e WebSocket, incluindo `functions/` e a configuração Cloudflare herdada.
- Pesquisa histórica sobre jogos e stack, documentação do NODO e uma referência pedagógica em `docs/referencias/Didatica.md`.

O backend herdado usa uma senha única de proprietário. Seu modelo `Execucao` identifica o registro por caso e não possui vínculo com um jogador. Portanto, ele não representa o modelo de contas individuais do novo produto.

Os planos e documentos históricos descrevem a preparação para concursos e a infraestrutura anterior. Não se tornam automaticamente requisitos ou backlog desta frente. O código anterior permanece como referência de UI/UX e de problemas de simulação já enfrentados; o novo motor não deve ser importado automaticamente.

### Leituras iniciais orientadas

| Referência | Utilidade |
|---|---|
| [README.md](README.md) | Organização atual, execução local e limites da limpeza. |
| [jogos/contexto-nodo.md](jogos/contexto-nodo.md) | Visão anterior, glossário e separação entre mundo, aplicativos e conteúdo. |
| [jogos/LEIAME.md](jogos/LEIAME.md) | Funcionamento dos jogos existentes e limites das simulações. |
| `jogos/src/nodo2/casca/`, `apps/` e `estilos/` | Inventário da experiência visual a preservar ou adaptar. |
| `jogos/src/nodo2/dominios/` e `nucleo/` | Referência de problemas já enfrentados. |
| [jogos/backend/LEIAME.md](jogos/backend/LEIAME.md) e [schema.prisma](jogos/backend/prisma/schema.prisma) | Contrato e limitações do backend herdado. |
| [docs/referencias/Didatica.md](docs/referencias/Didatica.md) | Referência pedagógica histórica, a consultar quando necessária. |

A base isolada foi criada em `game-nodo/`, com os workspaces `apps/web`, `apps/api`, `packages/motor` e `packages/contratos`. A organização permite extrair o jogo para um repositório próprio, sem dependências do legado. Veja [game-nodo/README.md](game-nodo/README.md). A nova implantação será independente da infraestrutura herdada.

## 4. Campanha: três contextos de responsabilidade

Os itens abaixo desenvolvem a proposta do usuário. São exemplos de conteúdo, não episódios já aprovados nem uma lore fechada.

| Contexto | Papel do personagem | Ambientes e competências | Fonte da complexidade |
|---|---|---|---|
| **1. Homelab** | Pessoa que monta e mantém seu próprio laboratório. | Computador reaproveitado, roteador, pequeno servidor; instalação simulada, endereçamento, DNS/DHCP, SSH, arquivos, permissões, serviço web e backup. | Compreender dependências, observar o efeito das próprias escolhas e aprender a recuperar o ambiente. |
| **2. Startup** | Profissional em uma equipe pequena, com responsabilidades crescentes. | Serviços já existentes, deploy, proxy, certificados, contêineres, monitoramento, automação, custos e restauração. | Usuários, crescimento, documentação incompleta, dívida técnica e prioridades concorrentes. |
| **3. Infraestrutura pública crítica** | Profissional sênior que participa de uma organização com equipes especializadas. | Serviços interdependentes, legados, identidade e acesso, redundância, replicação, continuidade e mudanças coordenadas. | Preservar serviços de grande impacto, coordenar intervenções e justificar decisões com evidências. |

A Dataprev foi citada como referência de porte e responsabilidade. A empresa do jogo deve ser fictícia; não há definição de reproduzir sistemas internos ou topologias reais dessa organização.

### Progressão que deve orientar o desenho

- Conhecimentos reaparecem em situações mais exigentes. Backup começa como recuperação de um arquivo e pode evoluir até um exercício de continuidade com prazo e dependências.
- O ambiente de cada capítulo persiste. Implantar um serviço cria algo que depois exige operação, manutenção e recuperação.
- Senioridade aparece também na capacidade de planejar, comunicar, delegar e coordenar.
- Os três contextos podem conter vários episódios. Não representam apenas três telas nem três missões isoladas.
- A passagem entre capítulos deve ser construída pela história; critérios, ritmo e duração ainda serão definidos.

## 5. Lore a construir em diálogo

Os alinhamentos atuais estão em [docs/LORE.md](docs/LORE.md). O início tem cotidiano realista no subúrbio do Rio de Janeiro: o protagonista conclui o ensino médio, já trabalha informalmente com TI e usa Fedora em um computador montado por conta própria com peças usadas DDR3 ou DDR4. As lacunas no próprio conhecimento motivam o aprendizado. Uma pequena gráfica é cliente recente, com conversa de bairro e confiança em construção.

Na startup, cursa Ciência da Computação e atua como estagiário. Na fase sênior, já passou no concurso e faz doutorado. A construção de identidade acompanha essa trajetória. Nomes, características pessoais, bairro específico, personagens recorrentes, cenas e transições continuam abertos; propostas de abertura estão separadas das decisões no registro de lore.

Uma proposta de lore deve explicar como a história aparece enquanto o jogador opera o ambiente: mensagens, chamados, conversas e consequências observáveis. Deve manter espaço para exploração e para escolhas, com linguagem clara em português brasileiro.

Reputação, dinheiro, orçamento de equipamentos e outras economias de progressão podem ser discutidos depois. Não há sistema econômico aprovado.

## 6. Experiência e princípios pedagógicos

O ciclo principal é observar o ambiente, formular uma hipótese, intervir, verificar o resultado e acompanhar suas consequências. Objetivos e restrições são avaliados pelo estado do mundo e pelas evidências produzidas.

### Espiral de Bruner

| Camada | Experiência pretendida |
|---|---|
| **C1** | Reconhecer componentes e relações, com orientação e ações acessíveis. |
| **C2** | Registrar uma previsão, intervir e comparar o efeito com a previsão. |
| **C3** | Investigar, reunir evidências, corrigir e validar a recuperação. |

As camadas podem aparecer em todos os capítulos. Homelab não equivale exclusivamente a C1, nem o capítulo sênior exclusivamente a C3. Essa aplicação foi proposta a partir da orientação pedagógica já usada pelo usuário.

### Critérios para uma atividade ter valor

- As ferramentas mostram o mesmo mundo. Alterar uma configuração pelo terminal deve refletir nos arquivos, no monitor e no comportamento do serviço.
- A conclusão admite diferentes soluções tecnicamente válidas quando o cenário permitir.
- O verificador distingue uma correção efetiva de um resultado superficial. Exemplo: receber HTTP 200 de um site de manutenção não comprova que o portal correto voltou.
- Uma alteração relevante invalida evidências que ficaram antigas; é necessário retestar.
- Dicas são graduais e explicam onde observar, como interpretar e como agir.
- O retorno após a atividade relaciona ação, efeito e conceito técnico.

Sessões curtas, retomada clara, informações por etapas e controle do ritmo são direções de acessibilidade propostas. Cronômetros e penalidades não foram definidos como regra do produto.

Questões, flashcards e referências de concursos podem ter utilidade complementar. A cobertura de um edital não é o critério de sucesso desta nova campanha.

## 7. UI/UX e relação entre plataformas

Preservar como referência a identidade e a experiência de estação do NODO: inicialização, tela de aplicativos, navegação, terminal, arquivos, mensagens, notas, workspace e observação das máquinas. A adaptação para React exige transformar a implementação atual em componentes; o reaproveitamento visual não significa compatibilidade automática do código.

### Direções de interface

- Introduzir aplicativos e recursos quando fizerem sentido para o episódio.
- Mostrar objetivo atual, evidências e efeitos das ações sem exigir que o jogador memorize instruções longas.
- Oferecer orientação inicial e aprofundamento progressivo.
- Manter coerência entre entrada por comando e ações visuais que representem a mesma operação.
- Garantir legibilidade, navegação por teclado e feedback que não dependa apenas de cor.

No celular, testar toque, alvos, teclado virtual, rolagem e troca entre aplicativos. No computador, testar mouse, teclado, atalhos e aproveitamento da área disponível. A decisão sobre janelas simultâneas no desktop permanece aberta.

O protótipo deve ser exercitado em aparelho real. Empacotar para Android não substitui projetar a experiência para tela pequena.

## 8. Stack e limites entre camadas

| Camada | Direção |
|---|---|
| Cliente | React + Vite + TypeScript. |
| Simulação | Biblioteca TypeScript independente de React, DOM, rede e banco. |
| API | Node em versão LTS compatível com as dependências, usando Hono. |
| Autenticação | Better Auth com adaptador Prisma. |
| Banco | PostgreSQL, acessado pela API com Prisma. |
| Persistência local web | IndexedDB com Dexie, por meio de um adaptador de armazenamento. |
| Backend em produção | Docker Compose em VM Linux como proposta inicial. |
| Entrada HTTP | Caddy como proposta para arquivos estáticos, proxy e HTTPS. |
| Android | Capacitor como caminho previsto, a validar. |
| Desktop/Steam | Empacotamento e integração ainda por definir. |

xterm.js e React Flow foram sugeridos para terminal e topologia. São candidatos, não dependências obrigatórias: validar edição de texto, acessibilidade, toque e custo de integração antes de adotá-los. Biblioteca de estado, biblioteca de componentes e organização de estilos também permanecem abertas.

Na consulta técnica desta conversa, o guia do adaptador Better Auth usava Prisma 7. Validar compatibilidade antes da instalação e fixar versões no lockfile; não atualizar versões principais apenas por existir um `latest`.

### Motor e conteúdo

- Representar máquinas, serviços, arquivos e redes como estado de simulação.
- O terminal interpreta comandos sobre esse estado. Os comandos não chegam ao shell ou à rede real do dispositivo.
- Relógio simulado, eventos e aleatoriedade, quando usados, devem permitir resultados reprodutíveis.
- Missões definem situação inicial, objetivos, restrições, evidências e dicas.
- Lore e definições dos episódios devem ser versionadas junto ao código; cada save identifica a versão de conteúdo e de formato necessária para retomá-lo.
- Ações frequentes precisam de resposta local imediata. A persistência remota ocorre em pontos de salvamento ou em lotes, não a cada quadro da interface.

Snapshots periódicos e um histórico limitado de ações são uma proposta para conciliar retomada, diagnóstico e validação. Evitar crescimento ilimitado do histórico ou replay completo em toda gravação.

## 9. Contas, autorização e modelo de persistência

O jogador tem uma conta real do produto. Usuários e privilégios dentro das máquinas simuladas pertencem ao mundo do jogo. Acessar `root` no homelab não concede qualquer privilégio administrativo na aplicação.

Better Auth cuida da identidade e da sessão. A API do jogo é responsável por autorizar o acesso a campanhas e saves. Prisma é o ORM; PostgreSQL é o banco. Essa configuração não herda automaticamente as políticas RLS de uma aplicação Supabase.

### Modelo inicial proposto

| Entidade | Responsabilidade |
|---|---|
| Usuários, contas, sessões e verificações | Tabelas requeridas pela configuração e pelos plugins adotados do Better Auth. |
| Perfil do jogador | Nome de exibição, preferências e acessibilidade. |
| Personagem/campanha | Relação com o proprietário, contexto atual, escolhas e versão de conteúdo. |
| Save | Snapshot do mundo, revisão, versão do formato e data de atualização. JSONB é candidato para o estado variável. |
| Histórico de ações | Registros necessários à retomada, diagnóstico e validação, com política de tamanho. |
| Progresso/conquistas | Objetivos comprovados e desbloqueios concedidos pelas regras do servidor. |

O modelo definitivo deve justificar a separação entre personagem, campanha e partida. Não criar tabelas para toda possibilidade futura sem uso no primeiro episódio.

### Contrato de propriedade e sincronização

- Obter a identidade da sessão validada pelo servidor. Verificar o proprietário em cada operação sobre um registro.
- Atualizar saves com revisão esperada e operação atômica; detectar gravações concorrentes.
- Manter o último estado confirmado e as alterações pendentes no armazenamento local.
- Em conflito entre dispositivos, preservar as versões envolvidas. A estratégia de resolução deve ser explícita; não mesclar automaticamente dois mundos incompatíveis.
- Validar formato, limites e versão dos dados recebidos.
- Verificar objetivos e transições relevantes no servidor antes de conceder conquistas e desbloqueios persistentes. Autenticar um usuário não torna seu snapshot uma prova de conclusão.

A sincronização com PostgreSQL será funcionalidade do projeto. Dexie, sozinho, não a fornece. Reabertura completamente offline da aplicação depende também da entrega e do cache dos arquivos do cliente; uma PWA completa é uma decisão posterior.

No Android empacotado, validar durabilidade do armazenamento e, se necessário, adotar um adaptador nativo. Para Better Auth, testar especificamente origem do aplicativo, sessão, cookies e eventuais retornos de autenticação. O funcionamento no navegador não comprova o fluxo no Capacitor.

## 10. Implantação em VM e contêineres

Topologia inicial proposta:

| Serviço | Papel |
|---|---|
| `web` | Caddy entrega o build React e encaminha `/api` ao backend. |
| `api` | Node/Hono executa Better Auth, autorização e persistência com Prisma. |
| `db` | PostgreSQL, acessível pela rede interna dos serviços e com volume persistente. |

Na web, preferir interface e API no mesmo domínio. As adaptações de origem do aplicativo Android devem ser configuradas e verificadas separadamente.

Prever migrations versionadas no deploy, segredos fora do Git, verificações de saúde e logs suficientes para diagnosticar falhas de salvamento. O envio de confirmação de conta e recuperação de senha requer integração de e-mail.

O banco precisa de backup fora da VM e procedimento de restauração exercitado. Um volume Docker mantém dados entre recriações do contêiner; o backup atende à recuperação após perda do host ou dos dados.

Tamanho da VM, concorrência suportada e custo mensal ainda dependem de medições. Não há promessa de capacidade registrada nesta conversa.

## 11. Primeiro marco: um episódio completo de homelab

**Proposta de recorte:** um cliente, um roteador e um pequeno servidor Linux simulados, com um serviço acessível pela rede local. O personagem implanta/configura o serviço, investiga uma falha e comprova a recuperação.

| Entrega | Evidência de funcionamento |
|---|---|
| Conta individual | Dois jogadores possuem sessões e campanhas distintas. |
| Criação de campanha | Um mundo inicial versionado é criado e pode ser retomado. |
| Estação básica | Terminal, arquivos, mensagens e uma visão do ambiente mostram estado coerente. |
| Configuração inicial | O jogador modifica o ambiente e observa o serviço responder conforme as regras. |
| Incidente curto | Existe uma causa investigável e ao menos um caminho tecnicamente válido de recuperação. |
| Verificação | O objetivo exige o serviço correto e evidências atuais; uma solução superficial conhecida falha. |
| Salvamento | Fechar e reabrir retoma o estado; outro dispositivo pode carregar o último save sincronizado. |
| Conflitos | Uma revisão antiga é detectada sem destruir a versão confirmada. |
| Segurança de acesso | Um jogador não lê nem sobrescreve a campanha de outro. |
| Dois contextos de entrada | O episódio é utilizável com toque/teclado virtual e com mouse/teclado. |

A topologia, a causa do incidente e o texto narrativo são propostas a detalhar. Este marco não exige implementar toda a startup, infraestrutura pública crítica ou integração Steam. Validação Android deve entrar cedo como um teste pequeno do mesmo episódio.

## 12. Sequência de trabalho proposta para a LLM na cloud

1. **Inventariar e registrar o ponto de partida.** Conferir branch, instruções aplicáveis, arquivos visuais e backend. Distinguir o que existe, o que é proposta e o que foi executado com sucesso.
2. **Preparar a nova base isolada.** Definir organização mínima para cliente, API, motor e contratos. Registrar como o desenvolvimento local será iniciado.
3. **Construir autenticação e persistência mínima.** Better Auth, PostgreSQL, migrations Prisma, propriedade por usuário e uma operação de save versionado.
4. **Portar a casca visual para React.** Preservar os elementos escolhidos da UI/UX e validar uma navegação coerente nos dois tamanhos de tela.
5. **Implementar o episódio de homelab.** Conectar mundo, ferramentas, mensagens, objetivos e retorno pedagógico.
6. **Validar a retomada e as plataformas.** Testar navegador, dispositivo móvel e um build Android inicial, documentando limitações encontradas.
7. **Expandir com a experiência já comprovada.** Desenvolver a lore com o usuário e planejar os próximos episódios antes de ampliar os capítulos.

Testes devem verificar comportamentos relevantes: coerência do mundo, falsos sucessos, isolamento de contas, revisão concorrente, retomada e fluxo principal. Vitest e testes de interface com Playwright são propostas compatíveis com a base web. Registrar os comandos realmente executados e os resultados; contagens de testes em documentos antigos não são validação da nova aplicação.

### Registro de execução — 16/10/2026

O **item 12.1 foi executado**, com estado da branch, instruções, inventário de UI/UX, motor e backend e resultados das verificações em [docs/INVENTARIO_PONTO_DE_PARTIDA.md](docs/INVENTARIO_PONTO_DE_PARTIDA.md). O registro distingue o código anterior das decisões e propostas do novo produto e inclui capturas do NODO v2. A falha de preparação do SQLite nos testes do backend está registrada como pendência; a validação do backend não é integral. O ponto de partida permanece como registro anterior à criação da nova base.

O **item 12.2 foi executado** com a nova base em `game-nodo/`. Organização, execução local e limites estão em [game-nodo/README.md](game-nodo/README.md); verificações e resultados em [docs/BASE_ISOLADA.md](docs/BASE_ISOLADA.md). Na entrega daquela etapa, o motor tinha apenas a entrada reservada, sem regras implementadas. As etapas seguintes registram autenticação, persistência e episódio.

O **item 12.3 foi executado** com Better Auth, PostgreSQL/Prisma, migration inicial, formulário de conta e rotas de saves por proprietário com revisão otimista. Contrato, execução e limites em [docs/CONTAS_E_SAVES.md](docs/CONTAS_E_SAVES.md). Foram aprovados 12 testes de integração com PostgreSQL real e o fluxo de contas no navegador. A interface de saves, a validação de objetivos e a integração de e-mail permanecem pendentes das próximas etapas.

O **item 12.4 foi executado** com inicialização, estação React, oito aplicativos, navegação Início/Recentes/Voltar, conta em Configurações e notas temporárias. Foram preservados a identidade visual verde, os ícones próprios e os padrões de grade/janela do NODO anterior. Navegação, conta real e layouts desktop/móvel foram conferidos no Chromium. Capturas, resultados e limites em [docs/CASCA_REACT.md](docs/CASCA_REACT.md). Naquela entrega, as ferramentas ainda eram telas de preparação e o Workspace era uma prévia visual; a etapa seguinte registra sua ligação ao mundo.

O **item 12.5 foi executado** com o episódio técnico “Um serviço para chamar de seu”: portal no servidor simulado, incidente de resolução de nome, recuperação e comprovação de identidade/conteúdo com evidência atual pelo computador. Motor TypeScript puro, ferramentas React conectadas, save por ação validada no servidor, notas persistidas e cópias/ações pendentes por conta em Dexie/IndexedDB. Foram aprovados **11 testes do motor e 19 de integração da API**, além do episódio completo no navegador, conflitos, falha de rede, retomada e layouts desktop/móvel. Recorte, passo a passo, contrato e limites em [docs/EPISODIO_HOMELAB.md](docs/EPISODIO_HOMELAB.md). Os textos orientam o laboratório sem fechar a lore. O próximo ponto é **12.6: validar retomada e plataformas**, incluindo aparelho real e um build Android inicial.

O **item 12.6 foi executado parcialmente**: retomada entre dois perfis Chromium independentes, reabertura de processo com sessão/snapshot/ação pendente, detecção de revisão externa e isolamento foram verificados. Projeto Capacitor e APK Android de debug compilados, com assinatura e metadados conferidos. A suíte atual passou com 32 testes de motor/API e oito verificações de UI. A execução completa no Android e o teste em aparelho físico continuam pendentes; build e contrato HTTP não comprovam sessão/cookies, IME ou durabilidade no dispositivo. Instruções, evidências e limites em [docs/RETOMADA_E_ANDROID.md](docs/RETOMADA_E_ANDROID.md). A lore do item 12.7 continua para diálogo com o usuário.

O desenvolvimento da lore do **item 12.7 foi iniciado** em diálogo, com decisões e propostas em [docs/LORE.md](docs/LORE.md). A primeira integração no homelab inclui contexto do personagem, Fedora, conversa com a gráfica e escolhas de resposta/reflexão persistidas. Foram aprovados 39 testes de motor/API, checagem de tipos, build e 12 verificações no navegador, incluindo compatibilidade com saves antigos e retomada das escolhas. Implementação, capturas e limites em [docs/LORE_NO_HOMELAB.md](docs/LORE_NO_HOMELAB.md). O atendimento da gráfica e os capítulos seguintes continuam por desenvolver.

## 13. Questões para as próximas conversas

- Como detalhar o protagonista e transformar sua motivação pelas lacunas de conhecimento na abertura do homelab?
- Como desenvolver o cotidiano realista no subúrbio carioca e a relação com a gráfica, conforme [docs/LORE.md](docs/LORE.md)?
- Qual será a primeira situação jogável e que sensação deve deixar?
- Como representar a passagem de tempo e de responsabilidade entre organizações?
- Qual a prioridade de lançamento entre navegador, Google Play e Steam?
- Qual o equilíbrio entre comandos, ações visuais e apoio ao iniciante?
- Haverá mais de uma campanha por conta? Como o jogador administra seus saves?
- Como tratar economia, reputação, monetização e conteúdo adicional, caso sejam desejados?

Esses pontos não bloqueiam o inventário e a preparação técnica. As respostas que alterarem a experiência devem ser registradas, com data, sem transformar propostas anteriores em decisões do usuário.

## 14. Texto de partida para o próximo chat

> Vamos continuar o Game NODO em `cvaraujo11/transpetro`, branch `game-nodo`. Leia `GAME_NODO_ESCOPO.md` antes de planejar ou implementar. A decisão de cliente é React web + Vite + TypeScript, com motor TypeScript separado da interface. A direção do backend é Node/Hono + Better Auth + Prisma + PostgreSQL, hospedado em contêineres numa VM. Capacitor é o caminho previsto para Android; o empacotamento para Steam continua em aberto.
>
> Quero construir um jogo com lore e progressão por homelab, startup e infraestrutura pública crítica. Vamos desenvolver a narrativa em diálogo. Use a UI/UX do NODO atual como referência e trate os outros documentos como contexto histórico, observando as instruções aplicáveis do repositório. Comece conferindo o estado real e os pontos de reaproveitamento visual, e organize o trabalho em torno de um primeiro episódio completo, com conta individual, configuração de um serviço, incidente, recuperação e progresso salvo. Diferencie sempre decisão, proposta, implementação e verificação.

## 15. Referências técnicas consultadas na conversa

Links para revalidar compatibilidade no momento da implementação; não substituem testes do projeto.

- [The Lonely Hacker — página do desenvolvedor](https://the-lonely-developer.itch.io/the-lonely-hacker).
- [React — aplicação a partir de um build tool](https://react.dev/learn/build-a-react-app-from-scratch).
- [Better Auth — adaptador Prisma](https://better-auth.com/docs/adapters/prisma).
- [Better Auth — integração Hono](https://better-auth.com/docs/integrations/hono).
- [Better Auth — e-mail e senha](https://better-auth.com/docs/authentication/email-password).
- [Prisma 7 — Docker](https://www.prisma.io/docs/guides/v7/deployment/docker).
- [Dexie — documentação](https://dexie.org/docs).
- [Capacitor — documentação](https://capacitorjs.com/docs).
- [Capacitor — publicação na Google Play](https://capacitorjs.com/docs/android/deploying-to-google-play).
- [Caddy — HTTPS automático](https://caddyserver.com/docs/automatic-https).
- [Steamworks — distribuição de builds](https://partner.steamgames.com/doc/sdk/uploading).

