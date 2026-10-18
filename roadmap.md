# Manguinhos: roadmap

Rascunho em construção com o usuário, a partir de 17/10/2026. Cada item é **decisão** (dita pelo usuário), **proposta** (a validar) ou **aberto**. Fontes: `docs/ESCOPO.md`, `docs/LORE.md`, `docs/MARCO_LEGAL.md`, `pipeline.md`.

## 0. Onde estamos (17/10/2026)

| Área | Feito |
|---|---|
| Motor | Homelab em C# puro; rotina do dia (relógio, caixa de entrada, chamados); edição remota recusada sem cabo; Cobra com histórico único no PC e no celular. |
| Estação | MouriscoOS com visual GNOME/Adwaita (claro e escuro) no monitor do quarto. |
| Quarto | Cena jogável com tutorial de abertura (acordar, celular, cabo no roteador, ping), sem modelos do Kenney. |
| Celular | 5 apps (Papo, Chamados, Mapa, E-mail, Horário), aviso na borda da tela. |
| Guanabara Jr. | Sala de prova (POC) com densidade do IT, em cena separada. |
| Assets | Pipeline de IA no Colab: 41 peças em 4 levas, 7,65 CU. |
| Interiores | Luz que segue a hora do jogo, marcas das ações físicas e recados dos chamados no quarto, na gráfica e no laboratório (18/10/2026, `memory.md` seção 9). Falta testar no PC. |

## 1. Fases

Ordem da campanha (**decisão**, `docs/LORE.md` seção 2). Marcos, prazos e conteúdo de cada fase: **aberto**.

| Fase | Ambientes | Situação |
|---|---|---|
| A. Escola e homelab | Quarto, gráfica do bairro, Colégio Imperial | em andamento |
| B. Vestibular | transição | aberto |
| C. Universidade e Guanabara Jr. | sede da Guanabara Jr., infraestrutura da Fundação Manguinhos | prova visual feita |
| D. Concurso | Empresa Pública de Infraestrutura e Sustentação Tecnológica | futuro |
| Externas | rua, trajeto, bairro | fase posterior (**decisão**) |

## 2. Primeiro alvo público: demo da Fase A

**Decisão** (17/10/2026): o primeiro alvo público é uma demo jogável da Fase A.

**Decisão** (17/10/2026): o Colégio Imperial entra completo na demo, com chamados. Duração estimada: de 1,5 a 2 horas (**proposta**).

Marcos da demo, na ordem de execução (**decisão**, 17/10/2026):

| Marco | Entrega | Pronto quando |
|---|---|---|
| M1a. Base da interface (**feito**: main `176872c`, testado e aprovado no PC em 17/10/2026) | Tela do PC com o visual do Fedora (GNOME/Adwaita) rodando o MouriscoOS; celular novo e o Cobra (seção 4); o nome NODO sai do código | A tela do PC é reconhecível como GNOME por quem usa Fedora; o celular abre nos 5 apps; o Cobra conversa no Papo e na janela do PC com o mesmo histórico |
| M1b. Homelab completo (**feito**: main `79728bc`, save testado no PC em 17/10/2026; pendente de UX: esconder a reflexão do Papo até a primeira resposta à gráfica) | Episódio "Um serviço para chamar de seu" portado, com save | Implantar, sofrer o incidente e recuperar com evidência atual; o HTTP 200 da página de manutenção é recusado; fechar e reabrir retoma o mundo |
| M2a. Mapa e troca de cena (**feito**: main, PRs 16 e 17, testado no PC em 17/10/2026; conferir a orientação da entrada no laboratório; painel do relógio ainda verde-fósforo) | App Mapa no celular leva entre os lugares com tela de carregamento (**decisão**: na demo, sem vinheta de trajeto) | Ir do quarto a outra cena e voltar sem perder o estado do mundo |
| M2b. A gráfica (**feito**: main `bf05390`, PRs 19, 20 e 21; build de teste restrita no itch.io em ludobezerra/manguinhos, Linux e Windows testados no PC e no Wine em 17/10/2026) | Cena da gráfica do bairro e 3 a 5 chamados curtos, um deles presencial | Cada chamado só fecha com evidência; ao menos um exige ir até lá. **Build de teste no itch.io**, sem divulgação |
| M3. O Colégio Imperial (**feito**: motor, cena e as 8 peças dos chamados do Argon na main `7db8f15`) | Laboratório de informática do colégio, com a densidade do IT e o casario do Centro na janela; os chamados vêm da professora ou do técnico do laboratório (**decisão**) | Mesma regra da gráfica: cada chamado só fecha com evidência |
| M4. Um dia de jogo (**feito**: sábado, domingo do homelab e segunda do colégio com simulado, fim da demo; domingo testado pelo usuário em 17/10/2026) | Rotina ligando quarto, colégio, celular e gráfica | Do despertar ao fim do dia sem atalho de desenvolvedor |
| M5. Acabamento de demo | Menu, opções, tela de carregamento, áudio básico, 60 FPS na RX 580 | Uma pessoa de fora joga do início ao fim sem ajuda |
| M6. Publicação | Build Windows e Linux, página na Steam com a demo no Next Fest e página no itch.io, trailer curto. Peças "só para prova" trocadas por fictícias (Raiz do Jacarezinho Sound, Fusível Queimado e Esporte Clube Amorim, **decisão** de 17/10/2026) e `publicar_itch.sh --publica` recusa build com peça de prova (**feito**). **Falta:** checar no INPI as marcas MouriscoOS e "Manguinhos"; classificação indicativa para o Brasil (ClassInd), conforme a Lei 14.852/2024 (**proposta**, `docs/MARCO_LEGAL.md`); opcional: cadastro no Game Brasil quando a plataforma funcionar (**proposta**) | Demo baixável publicamente nas duas lojas, com classificação indicativa definida |

**Lembrete cumprido (17/10/2026):** a `samambaia_vaso` foi refeita no PR 18 (Codex), com frondes recortadas, e substituiu a do laboratório. As peças da gráfica para o M2b também entraram no PR 18. Fica pendente só reforçar o desenho do `quadro_branco`.

**Em paralelo desde o M1a:** gerar no pipeline do Colab (`pipeline.md`) os interiores da gráfica e do laboratório do colégio, para que as cenas estejam prontas quando o código chegar ao M2b e ao M3.

## 3. Questões abertas

- Prazo de cada marco.
- Se os nomes MouriscoOS e "Manguinhos" estão livres no INPI (checar antes da página da loja, M6). "Manguinhos" é nome de bairro, e nome geográfico pode impedir o registro de marca (`docs/MARCO_LEGAL.md` §5).
- Vínculo da Guanabara Jr. com a Fundação Manguinhos (`docs/LORE.md` seção 2.1); afeta a Fase C, não a demo.
- Marco Legal dos Jogos (Lei 14.852/2024), propostas em `docs/MARCO_LEGAL.md`:
  - Decidir que o jogo não terá microtransações, loot box nem prêmio aleatório pago. Isso simplifica a classificação e mantém o acesso ao fomento.
  - Buscar fomento (Rouanet, Ancine/FSA) para a Fase C, depois da demo publicada. Antes, definir a forma jurídica com contador.
  - Inventário de licenças por asset, exigido para fomento público.
  - Opções de acessibilidade no M5: tamanho do texto no monitor, alto contraste, remapeamento de teclas e legendas.

## 4. Decisões de produto

- **Sistema das máquinas: MouriscoOS** (**decisão**, 17/10/2026). Distro fictícia que simula o Fedora o mais fielmente possível (`dnf`, `systemctl`, `journalctl`, SELinux, `firewall-cmd`, visual no estilo GNOME), com nome e logo próprios. Motivo: Fedora® e o logo são marcas da Red Hat, e as diretrizes proíbem uso que sugira endosso; o logo exige permissão. Feito no jogo em 17/10/2026 (commit `09c0130`). Pendência: checar se o nome MouriscoOS está livre no INPI antes da página da loja.
- **Visual da tela do PC fiel ao Fedora** (**decisão**, 17/10/2026): GNOME com Adwaita (painel superior, janelas, ícones, fontes, temas claro e escuro), com nome e logo do MouriscoOS. Substitui o verde sobre verde atual. Detalhes e licenças a verificar em `docs/IDENTIDADE_VISUAL.md`, seção 3.1.
- **O nome NODO sai do jogo** (**decisão**, 17/10/2026). A tela do PC é só o MouriscoOS. Feito no código no M1a; menções históricas ao Game NODO ficam só na documentação.
- **O assistente do jogo se chama Cobra** (**decisão**, 17/10/2026). Aparece como janela de app no MouriscoOS e como personagem no celular (**decisão**). Proposta de papel: dá as dicas graduais e confere a evidência.
- **Celular novo** (**decisão**, 17/10/2026; entra no M1, estimativa de 1 a 2 dias):
  1. Barra de status com hora do jogo, bateria e sinal de Wi-Fi ligado ao roteador do motor (roteador caído, celular sem sinal).
  2. Tela inicial com um app por função: **Papo** (conversas em balões, "digitando…", respostas rápidas; contatos Cobra, Gráfica, professora do laboratório e mãe), **Chamados** (novos, com você, resolvidos; detalhe de cada um; "Comprovar" abre o Cobra), **Mapa** (destinos da demo), **E-mail** (caixa de entrada atual) e **Horário** (aulas do Colégio Imperial e prazos do dia).
  3. Notificação na borda da tela com o celular guardado; [C] abre direto no app do aviso.
  4. Cobra é um personagem só: a conversa no Papo e a janela no MouriscoOS compartilham o histórico. No PC confere a evidência; no celular comenta e dá a dica.
  5. Visual Android genérico com tema próprio, película trincada no canto e fundo de tela da protagonista. O verde-fósforo sai do celular, como saiu do PC.
- **Publicação da demo na Steam e no itch.io** (**decisão**, 17/10/2026). Proposta: página na Steam com a demo no Next Fest; builds de teste no itch.io antes, sem divulgação.

### 4.1. Navegador e sistemas institucionais

**Decisões** (18/10/2026):

- **Navegador do MouriscoOS:** desenvolver as funcionalidades de navegador no sistema, incluindo o acesso aos sistemas internos das instituições.
- **Sistemas internos:** desenvolver os sistemas do **Colégio Imperial**, da **universidade** em que a personagem ingressará e do **telecentro da Fundação Manguinhos**.
- **Identificação da Empresa Pública:** os três sistemas devem exibir a **logo da Empresa Pública de Infraestrutura e Sustentação Tecnológica**, identificada como desenvolvedora e responsável pela sustentação dos sistemas. É a mesma empresa para a qual a personagem prestará concurso.

As inscrições fazem parte da trajetória jogável da personagem (**decisão**, 18/10/2026):

| Sistema | Vínculo e fluxo da personagem |
|---|---|
| Colégio Imperial | No último ano do técnico em Redes de Computadores, a personagem se inscreve no processo seletivo do projeto de extensão para atuar como bolsista no telecentro. |
| Universidade | Durante a graduação em Ciência da Computação, a personagem se inscreve no processo seletivo de iniciação científica para atuar como pesquisadora no telecentro. |
| Telecentro | Sistema interno próprio do espaço, com a mesma identificação da Empresa Pública como desenvolvedora e responsável pela sustentação. |

O detalhamento das funcionalidades do navegador e dos sistemas, bem como os marcos de implementação, permanece **aberto**. A seção 4.2 registra uma proposta de amadurecimento dessa experiência.

### 4.2. Amadurecimento da experiência no computador

**Proposta** (18/10/2026), contextualizada pela [lore](docs/LORE.md). As referências de outro jogo documentadas nos README de [OS](docs/referencia/OS/readme.md), [navegador](docs/referencia/navegador/README.md), [servidor](docs/referencia/server/README.md) e [impressora](docs/referencia/impressora/README.md) orientam padrões de interação e profundidade funcional. A identidade do computador continua sendo MouriscoOS, com visual GNOME/Adwaita e ferramentas coerentes com o Fedora, conforme as decisões da seção 4.

A experiência deve tornar perceptível como educação pública, bolsa, infraestrutura, orientação e trabalho comunitário sustentam a trajetória da protagonista. Mensagens, materiais de estudo, inscrições e serviços recuperados conectam as instituições à vida de quem utiliza o telecentro, incluindo seus limites e conflitos cotidianos.

**Base existente:** estado e histórico por computador, conta e vínculos institucionais, correio e chamados, Papo, registros, portais e inscrições. O plano amplia essa base, descrita em [Computadores e web simulada](docs/COMPUTADORES_E_WEB.md).

**Identidade dos portais — implementada e validada tecnicamente** (18/10/2026), a partir das referências de [navegador](docs/referencia/navegador/README.md):

| Instituição | Entrega no navegador |
|---|---|
| Colégio Imperial | Escudo vetorial próprio, assinatura institucional, verde profundo e papel creme; navegação horizontal e página inicial em duas colunas, com régua superior nas seções |
| Universidade Federal da Guanabara (UFGB) | Monograma próprio, assinatura por extenso, azul e ciano; navegação lateral em janela larga e conteúdo acadêmico em sequência vertical, com régua lateral |
| Fundação Manguinhos / Telecentro | Símbolo próprio de conexão, assinatura da Fundação com identificação do telecentro, terracota e ocre; navegação horizontal e conteúdo em grade, com régua inferior |

A moldura do navegador mantém GNOME/Adwaita; as páginas conservam suas paletas institucionais nos temas claro e escuro. As grades passam a uma coluna e a navegação lateral volta ao topo em janelas estreitas ou com texto ampliado. Editais mantêm leitura contínua. O cabeçalho foi compactado, a identificação de HTTP e sessão passou para a moldura e as páginas iniciais priorizam as seções de conteúdo, com a ação do processo seletivo depois delas. A marca da Empresa Pública permanece no crédito de desenvolvimento e sustentação dos três sistemas.

**Validação concluída:** compilação sem erros, suíte completa de desktop com Xvfb e inspeção das capturas reais dos três portais em 1280×720. Foram verificados mouse, teclado, texto ampliado em meia janela, rolagem, troca de estação e restauração do save entre processos. Direção visual e licenças em [Identidades institucionais](docs/IDENTIDADES_INSTITUCIONAIS.md); execução em [Verificação do desktop](tests/Manguinhos.Desktop.Testes/README.md). A avaliação das marcas pelo usuário continua aberta; essa entrega não conclui a jornada de inscrição nem a integração de materiais às atividades.

Ordem proposta de amadurecimento:

1. **Consolidar a experiência nas estações.** Revisar a identificação da máquina, instituição, conta, rede e alvo remoto nas ferramentas existentes, além de foco, teclado, redimensionamento, rolagem e legibilidade com texto ampliado. **Critério de conclusão:** o jogador distingue a estação local do alvo remoto e consegue retomar o trabalho após trocar de computador ou carregar o save, preservando o contexto próprio de cada estação.

   **Implementado** (18/10/2026): identificação permanente da estação, instituição, sessão e rede; alvos locais/remotos independentes no Terminal e em Arquivos; retomada da janela ativa com foco na ferramenta correta; transferência de foco ao minimizar ou fechar; navegação por teclado entre painel superior, dash e janelas. O conteúdo oferece rolagem, favoritos e rotas quebram em linhas, o explorador tem divisão ajustável e Configurações coloca as categorias no topo em janelas estreitas. A validação cobre texto grande em meia janela, entrada de mouse/teclado, troca de postos e restauração na mesma cena e em outro processo. Comportamento e atalhos em [Computadores e web simulada](docs/COMPUTADORES_E_WEB.md#orientação-e-usabilidade-nas-estações); execução em [Verificação do desktop](tests/Manguinhos.Desktop.Testes/README.md).

2. **Completar a jornada da extensão do Colégio Imperial — implementado** (18/10/2026). Divulgação pelo correio, leitura pública do edital, requisitos, revisão antes do envio, inscrição e consulta de comprovante persistente. A interface distingue inscrição, seleção e concessão da bolsa; a aprovação depende da campanha.

   A divulgação chega ao meio-dia da segunda-feira, no término previsto do simulado, mesmo se a protagonista perder a prova. “Ler edital” abre o navegador da estação atual. O edital permanece acessível sem login; a revisão exige conta e vínculo. “Voltar ao edital” não envia candidatura; “Confirmar inscrição” revalida conta, vínculo, rede e disponibilidade do serviço.

   O registro aceito gera uma confirmação única no correio, com protocolo e link “Consultar comprovante”. Reenvios mantêm o mesmo protocolo e a estação de origem. Mensagens, links, leitura e IDs de entrega são salvos junto à inscrição e compartilhados entre PC e celular; no celular, o endereço vem com orientação para consulta numa estação. O conteúdo do save passa a `correio-extensao-1`, lendo `inscricoes-1` e as versões anteriores: a migração preserva os registros e acrescenta a divulgação à agenda; inscrições antigas sem confirmação recebem uma única mensagem ao serem observadas pela partida.

   **Validação:** 172 testes do motor aprovados, incluindo falhas antes do envio, reenvio sem duplicação, divulgação com ou sem simulado, protocolo estável, migração e leitura persistente. Suíte completa de desktop com Xvfb aprovada: correio → edital → revisão → confirmação → correio → comprovante, consulta em outra estação e restauração em outro processo; link acionado pelo teclado e captura da confirmação inspecionada em 1280×720. Detalhes em [Jornada de inscrição na extensão](docs/JORNADA_EXTENSAO.md).

3. **Transformar o navegador em ferramenta de estudo e trabalho.** Dar estruturas próprias às páginas: requisitos e prazos no edital, agenda e materiais nas oficinas, instruções na documentação técnica. Integrar materiais ao fluxo navegador → arquivo local → leitura ou editor → atividade. Downloads simulados exigem estado persistente e integração aos arquivos; leitores de PDF e instaladores não são pressupostos desta etapa. **Critério de conclusão:** o jogador encontra e utiliza um material numa atividade da campanha, sem internet real nem resolução automática do problema.

   **Avanço parcial implementado** (18/10/2026): identidades e composições institucionais descritas acima, com distinção entre páginas iniciais, editais e navegação acadêmica. **Pendente:** materiais utilizáveis, downloads persistentes integrados aos arquivos e uso desses materiais numa atividade da campanha. A etapa permanece em andamento.

4. **Ligar painéis digitais, equipamentos e benefício comunitário.** Desenvolver um incidente do telecentro por vez, articulando painel do equipamento ou dos serviços, diagnóstico, intervenção física ou digital e comprovação. Exemplo proposto: uma falha de impressão impede preparar material de uma oficina; a página de teste e a impressão da tarefa demonstram a recuperação, cujo efeito aparece no funcionamento da atividade. Esta etapa se integra ao trabalho de infraestrutura do telecentro registrado no Callboard. **Critério de conclusão:** equipamento, interface e evidência representam o mesmo estado do mundo, e o serviço recuperado produz uma consequência observável para seus usuários.

5. **Dar continuidade na universidade, na pesquisa e na Empresa Pública.** Reaproveitar documentação, práticas e necessidades observadas na extensão em atividades de iniciação científica ligadas ao território. Manter a identificação da Empresa Pública como desenvolvedora e responsável pela sustentação dos sistemas desde a escola. **Critério de conclusão:** ingresso, resultados e vínculos são concedidos pela campanha, com continuidade do trabalho e dos materiais entre as fases. Esta expansão é posterior; o vínculo da Guanabara Jr. e as mecânicas do vestibular e do concurso continuam **abertos**, conforme a lore.

**Regras transversais:** o motor continua sendo a fonte do estado; navegador e `curl` consultam os mesmos serviços simulados; estar numa máquina da equipe não concede vínculo ou autorização administrativa. A comprovação técnica exige origem, conteúdo e geração corretos: uma mensagem de sucesso ou resposta HTTP 200 isolada não comprova a recuperação.

**Jornada da extensão implementada** (18/10/2026): leitura pública do edital, revisão antes do envio, comprovante com protocolo persistente, migração dos registros e divulgação/confirmação no correio, conforme [Jornada de inscrição na extensão](docs/JORNADA_EXTENSAO.md). Próximo recorte: integrar um material de estudo ao fluxo navegador → arquivo local → leitura ou editor → atividade, na etapa 3. As etapas ainda propostas não se tornam implementadas por constarem nesta seção, e os marcos da demo permanecem os já definidos.

## 5. Oportunidades de reproduzir (propostas)

Dois padrões já deram ganho visível e podem ser repetidos. Tudo nesta seção é **proposta**, sem compromisso de marco.

**Padrão do Castelo Mourisco** (`game/scripts/lugares/CasteloMourisco.cs`, `NAHM.md` seção 8): referência analisada numa tabela de elementos, limites técnicos previstos, geometria por código numa malha só (`MalhaColorida`), silhueta em vez de detalhe.

| Onde | O que fazer |
|---|---|
| Janela da Guanabara Jr. (Fase C) | (**feito**: `game/scripts/lugares/VistaUrca.cs` ligado em `poc/SalaGuanabaraJr.cs`) Pão de Açúcar (396 m, domo assimétrico de gnaisse), Morro da Urca (220 m), estações e cabos do bondinho com cabines, Praia Vermelha, mureta e casario baixo da Urca numa `MalhaColorida` única |
| Janela do Colégio Imperial | (**feito**: `Laboratorio.SobradoAzulejado` e `Laboratorio.FachadaEcleticaCentro`) Dois marcos reconhecíveis do Centro (sobrado oitocentista com azulejos portugueses azuis e brancos e edifício eclético da Rua Larga com marquise de ferro, relógio no frontão e cúpula de cobre oxidado) em frente às três janelas de `Laboratorio.CriarCasario` |
| Fora do quarto | Passar o exterior (casas, poste, varal, bloco do PAC) para uma malha colorida única, como na gráfica e no laboratório |
| Fundação Manguinhos (Fase C) | Pavilhão do Relógio e Cavalariça (`NAHM.md` 8.1); de perto, o `MalhaColorida` precisa de cilindro e perfil girado, e o estuque de textura assada |
| Empresa pública (Fase D) | Fachada e datacenter: arquitetura moderna e repetitiva |
| Cenas externas (fase posterior) | Uma malha por quadra, com neblina ao fundo |

**Padrão dos interiores** (`memory.md` seção 9): a luz segue a hora do jogo, ação física deixa marca na sala e chamado deixa vestígio de gente (recado enquanto está pendente, agradecimento quando resolvido).

| Onde | O que fazer |
|---|---|
| Toda cena nova (Guanabara Jr., Fundação Manguinhos, empresa pública) | Ligar `LuzDoDia` desde o início; cada chamado presencial com uma marca física e um vestígio, derivados do `Mundo` e da `Rotina` |
| Quarto | Marcas do homelab: o servidor com etiqueta nova depois do domingo, cabo trocado, bilhete da gráfica agradecendo o portal |
| Gráfica | Fila de pedidos aguardando visível (`Fila`), cliente esperando representado por pedido na cadeira |
| Laboratório | Tela de projeção com a aula depois do projetor resolvido (já existe) somada a alunos "presentes" por mochilas e cadeiras que mudam com o horário das turmas |
| Evidência no mundo | Outras evidências do motor que podem virar objeto legível, como a folha da bandeja (`GraficaBairro.Folha`): etiqueta do HD novo com a série, testador de cabo com os 8 LEDs |
