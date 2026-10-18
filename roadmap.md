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

## 5. Oportunidades de reproduzir (propostas)

Dois padrões já deram ganho visível e podem ser repetidos. Tudo nesta seção é **proposta**, sem compromisso de marco.

**Padrão do Castelo Mourisco** (`game/scripts/lugares/CasteloMourisco.cs`, `NAHM.md` seção 8): referência analisada numa tabela de elementos, limites técnicos previstos, geometria por código numa malha só (`MalhaColorida`), silhueta em vez de detalhe.

| Onde | O que fazer |
|---|---|
| Janela da Guanabara Jr. (Fase C) | Pão de Açúcar e Urca com a mesma análise de silhueta; o POC (`poc/SalaGuanabaraJr.cs`) já tem o morro, falta a pesquisa de referência |
| Janela do Colégio Imperial | Um ou dois marcos reconhecíveis do Centro (fachada eclética, sobrado com azulejo) no casario genérico de `Laboratorio.CriarCasario` |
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
