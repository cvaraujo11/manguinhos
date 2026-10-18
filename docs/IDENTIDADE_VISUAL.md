# Manguinhos — identidade visual

## Abertura e deslocamentos — implementado em 17/10/2026

Direção **Quarto vivo**, aprovada pelo usuário: câmera fixa sobre o quarto real, letreiro e menu à esquerda, com o ventilador e o cenário funcionando ao fundo. O menu mostra uma frase curta; novo jogo inclui uma escolha de primeiros passos, e continuar apresenta o lugar e o horário do save. Opções, créditos e saída continuam disponíveis. O HUD e a mira aparecem ao iniciar a partida.

O letreiro próprio está em `game/assets/identidade/manguinhos.svg`, desenhado em traços vetoriais e independente das fontes instaladas. Usa amarelo comércio e um traço terracota. A licença CC0 da obra própria está ao lado do arquivo. Os textos dos menus usam as fontes Adwaita já embarcadas; a interface do MouriscoOS mantém seu tema próprio.

Ao mudar de lugar, a cena escurece em 0,2 s e é revelada em 0,3 s. Não há espera mínima extra nem vinheta de trajeto. Se o carregamento real durar mais de 0,45 s, aparece o cartão com o destino em destaque, região, data e origem; a barra representa o progresso real do carregamento. Dicas só aparecem após 2,5 s.

Na chegada, um cartão no canto inferior esquerdo identifica o lugar, a região e o horário real por aproximadamente 3 s, sem bloquear o movimento. Ele sai ao abrir outra interface. A faixa usa terracota em casa, amarelo na gráfica e cobre oxidado no colégio. O som da porta acompanha a troca efetiva da cena, e o ambiente entra gradualmente em 0,45 s.

**Registro:** 17/10/2026. Complementa [ESCOPO.md](ESCOPO.md), seção 7 ("Estilo visual do 3D e origem dos assets").

Como no escopo, cada item é marcado como **decisão** (dita pelo usuário), **proposta** (a validar no PC do Claudio) ou **implementado** (já está no código em `game/`). Nada aqui altera cenas ou scripts; este guia orienta as próximas entregas.

## 1. Decisões e restrições que este guia segue

| Tema | Situação |
|---|---|
| Manguinhos é o bairro onde a protagonista mora | **Decisão** (17/10/2026). `Narrativa.Local` já diz "Manguinhos, Rio de Janeiro". |
| Estilo 3D low-poly/estilizado, sem SDFGI, luz baked só quando necessário | **Substituída** em 17/10/2026. Interiores primeiro, no padrão de densidade e qualidade do IT Specialist Simulator; cenas externas realistas com IA numa fase posterior. Ver [LORE.md](LORE.md), seção 5. Sem SDFGI continua valendo. |
| Assets CC0 (kenney.nl, polyhaven, ambientcg) ou feitos para o jogo | **Decisão.** |
| Manguinhos é um bairro real: cotidiano retratado com cuidado, sem caricatura e sem estereótipo de violência | **Decisão.** |
| A empresa pública do arco final é fictícia | **Decisão.** As demais instituições também usam nomes fictícios ([LORE.md](LORE.md), seção 3). |
| Estação do MouriscoOS em verde sobre verde quase preto | **Implementado** (`Estacao.cs`, `Quarto.cs`). |
| A tela do PC segue fielmente o visual do Fedora (GNOME com Adwaita: painel superior, janelas, ícones, fontes, claro e escuro), com nome e logo próprios do MouriscoOS | **Decisão** (17/10/2026). Substitui o verde sobre verde da estação quando for implementada. Ver seção 3.1 e [roadmap.md](../roadmap.md). |

## 2. Ideia central

> **Infraestrutura que a gente vê.** Manguinhos é atravessado por infraestrutura: trilhos, avenidas, canais, fiação nos postes, caixas d'água nas lajes, e o campus da Fiocruz ao lado. O jogo é sobre aprender a cuidar de infraestrutura. A identidade visual liga as duas coisas: o que a protagonista configura na tela tem um equivalente físico que o jogador enxerga no bairro.

Consequências práticas (proposta):

- **Cotidiano antes de paisagem.** O bairro aparece em objetos de uso: o portão de ferro pintado, o varal, a lan house que virou gráfica, o ventilador de coluna, a extensão com benjamim. Nada de skyline de cartão-postal.
- **Calor e luz forte.** O Rio de dia é luz dura e quente, sombra curta, céu claro. A noite é sódio laranja da rua contra o verde frio da estação.
- **Feito à mão, ainda não terminado.** Paredes de tijolo sem reboco ao lado de paredes pintadas, a laje com ferro de espera, o PC de peças usadas com o gabinete aberto. "Em obra" é o estado da protagonista também.
- **Cuidado, não exotismo.** Pessoas trabalhando, estudando, conversando na porta. A tensão do jogo vem de incidentes técnicos, nunca de violência ou da polícia.

## 3. Paleta

Todas as cores são **proposta**, exceto as marcadas como implementadas. Os nomes servem para conversar sobre a cena e para virar constantes no código depois.

### 3.1 Estação do MouriscoOS (tela do PC)

> **Substituída por decisão de 17/10/2026:** a tela do PC passa a ser fiel ao Fedora (GNOME/Adwaita), rodando o MouriscoOS. A paleta abaixo continua no código até a troca e pode sobreviver só no terminal ou na inicialização.

**Licenças verificadas em 17/10/2026** nos repositórios oficiais do GNOME (fonte primária: arquivo de licença de cada repositório):

| Recurso | Licença | Serve para embarcar num jogo comercial? | Obrigações |
|---|---|---|---|
| Adwaita Sans (variação da Inter) | SIL Open Font License 1.1, sem *Reserved Font Name* ([LICENSE](https://gitlab.gnome.org/GNOME/adwaita-fonts/-/blob/main/LICENSE), [README](https://gitlab.gnome.org/GNOME/adwaita-fonts/-/blob/main/README.md); versão 51.0) | **Sim.** A OFL permite embarcar a fonte em software vendido; só proíbe vender a fonte sozinha. | Distribuir o texto da licença e os avisos de copyright (Inter Project Authors, Renzhi Li, Jamie Gravendeel, Florian Müllner) junto com os `.ttf` em `game/fontes/`. Fonte modificada continua OFL. |
| Adwaita Mono (Iosevka ajustada à Inter) | A mesma OFL 1.1 do repositório `adwaita-fonts` | **Sim**, nas mesmas condições. | As mesmas. |
| Ícones Adwaita (`adwaita-icon-theme`) | À escolha de quem usa: GNU LGPL v3 **ou** CC BY-SA 3.0 Estados Unidos ([COPYING](https://gitlab.gnome.org/GNOME/adwaita-icon-theme/-/blob/master/COPYING)) | **Sim, com atribuição**, escolhendo a CC BY-SA 3.0. | Creditar "GNOME Project" com link para gnome.org (o próprio COPYING diz que basta). Ícone que for alterado (recolorido, redesenhado) também sai em CC BY-SA 3.0; o jogo em si não. A LGPL é pensada para código e fica pior para arte; não usar essa opção. |
| Ícones simbólicos do *icon-development-kit* do GNOME | CC0 1.0 ([COPYING.md](https://gitlab.gnome.org/Teams/Design/icon-development-kit/-/blob/main/COPYING.md), [README](https://gitlab.gnome.org/Teams/Design/icon-development-kit/-/blob/main/README.md): "liberally licensed (CC0) [...] including proprietary") | **Sim**, sem obrigação. | Nenhuma. |

**Implementado (M1a, Thread B):** Adwaita Sans e Adwaita Mono 51.0 embarcadas em `game/fontes/` com `LICENSE.txt`; ícones simbólicos CC0 do *icon-development-kit* em `game/icones/`; cores claro/escuro da libadwaita em `game/scripts/TemaMourisco.cs`. O papel de parede do MouriscoOS é próprio, com o creme e a terracota do Castelo (3.2). O terminal fica escuro nos dois temas.

**Proposta:** Adwaita Sans na interface e Adwaita Mono no terminal, embarcadas com a licença. Para ícones, preferir os simbólicos CC0 do *icon-development-kit*, que têm o mesmo traço do GNOME, e recorrer aos ícones coloridos da `adwaita-icon-theme` (pastas, apps) só com o crédito "GNOME Project" nos créditos do jogo. Nenhuma das licenças exige substituta. Não usar o pé do GNOME nem logos de Fedora ou Red Hat: são marcas, e as licenças acima não cobrem marcas. Se as Adwaita forem adotadas, a tabela da seção 6 continua valendo só para o mundo 3D (placas, cartazes).

| Nome | Hex | Uso | Situação |
|---|---|---|---|
| Fósforo | `#8CF2A6` | Texto principal, título, prompt | **Implementado** (`Color(0.55, 0.95, 0.65)`) |
| Fundo da estação | `#0A1410` | Fundo do painel e da tela no monitor | **Implementado** (`Color(0.04, 0.08, 0.06)`) |
| Fósforo apagado | `#4F8A63` | Texto secundário, placeholder, saída antiga | Proposta |
| Âmbar de alerta | `#F2C14E` | Aviso, incidente em andamento | Proposta |
| Vermelho tijolo | `#E0674A` | Erro, verificação recusada (falso sucesso) | Proposta |
| Azul caixa d'água | `#5AB4E6` | Links, nomes de máquina, endereço de rede | Proposta |

Regras (proposta): o verde continua a cor da "voz" da estação; âmbar e vermelho só aparecem quando o mundo do motor está num estado que justifica (incidente, verificação recusada). O vermelho da estação é o mesmo tijolo do bairro, para que o erro na tela "pertença" ao lugar.

### 3.2 Bairro e interiores

| Nome | Hex | Referência | Base | Uso |
|---|---|---|---|---|
| Tijolo cru | `#B5653F` | Bloco cerâmico aparente das casas autoconstruídas | Inferência | Fachadas, muros, o quarto antes de pintar |
| Reboco gasto | `#D9CBB0` | Parede rebocada e desbotada pelo sol | Inferência | Paredes internas e externas |
| Azul caixa d'água | `#3E8FCB` | Caixas d'água de polietileno nas lajes | Inferência | Destaque recorrente na silhueta das lajes |
| Verde portão | `#2F7D5B` | Portões e grades pintados | Inferência | Esquadrias, portas de aço |
| Amarelo comércio | `#F2C230` | Letreiros pintados à mão ou em lona, toldos | Inferência | Gráfica, comércio de rua |
| Terracota castelo | `#C2694A` | Fachada neomourisca do Castelo Mourisco da Fiocruz | Fonte | Marco no horizonte, fase de infraestrutura pública |
| Creme castelo | `#E8D9B8` | Frisos e arcos do Castelo | Fonte | Detalhes do Castelo |
| Cobre oxidado | `#6FA58C` | Cúpulas do Castelo | Fonte | Topo das cúpulas; o verde mais "nobre" do bairro |
| Cinza concreto | `#8C8C88` | Via férrea elevada, prédios do PAC, calçada | Fonte | Infraestrutura urbana |
| Água do canal | `#5E6B4F` | Rios Faria-Timbó e Jacaré, Canal do Cunha | Fonte | Água turva e assoreada, sem exagero de sujeira |
| Fio preto | `#1E1E22` | Fiação dos postes, cabos | Inferência | Cabos no mundo e no quarto |
| Céu do meio-dia | `#9FD3F0` | | | Fundo diurno |
| Sódio | `#F29A3A` | Luz de poste à noite | | Luz noturna da rua |

"Fonte" quer dizer que o elemento existe segundo o levantamento da seção 7; o tom exato ainda precisa ser conferido em foto. "Inferência" quer dizer que nem o elemento foi confirmado para Manguinhos: vem do padrão geral do subúrbio carioca e deve ser conferido com fotos (Commons, Street View na Leopoldo Bulhões) antes de virar regra.

### 3.3 Equilíbrio de cor (proposta)

- Superfícies grandes ficam dessaturadas (reboco, concreto, piso); a cor saturada vai em objetos pequenos e repetidos (caixa d'água, portão, placa, cabo de rede azul).
- O monitor com a estação é sempre o ponto mais saturado e mais frio da cena interna. O olho do jogador volta para ele sem marcador de interface.

## 4. Estilo dos modelos

**Proposta.**

| Aspecto | Direção |
|---|---|
| Geometria | Low-poly com chanfros grandes; formas lidas pela silhueta. Móveis 200–1.500 triângulos; casa inteira do bairro até ~5.000. |
| Textura | Cor chapada por material (como já está em `Quarto.cs`) e, quando precisar, uma textura pequena de 256–512 px (tijolo, reboco, azulejo) do ambientcg ou polyhaven reduzida. Sem mapas normais nos objetos pequenos. |
| Kits de partida | **Substituído** em 17/10/2026: os interiores usam peças geradas no pipeline de IA (`pipeline.md`) e peças próprias feitas no Blender; o quarto e a sede da Guanabara Jr. não usam mais o Kenney. Texto original: Kenney "Furniture Kit", "City Kit (Suburban/Roads)", "Building Kit" como base, recoloridos com a paleta. Itens próprios para o que é específico do lugar: caixa d'água, laje com ferro de espera, poste com fiação, portão de ferro, gabinete de PC aberto. |
| Proporção | Realista (escala 1 unidade = 1 m, como em `Quarto.cs`), sem exagero cartunesco nas pessoas. |
| Pessoas | Quando aparecerem, low-poly sem rosto detalhado, roupas do cotidiano (bermuda, chinelo, uniforme escolar, camisa de time sem marca real). Diversidade de cor de pele coerente com o bairro. |
| O que evitar | Fuzil, viatura, barricada, muro pichado como "ambiente perigoso", lixo como marca do lugar. Pichação e grafite só como arte de rua com autoria (grafite comunitário), se houver referência para isso. |

Cada asset externo entra com origem e licença registradas (proposta: `game/assets/CREDITOS.md`).

## 5. Iluminação e pós-processamento

**Proposta**, partindo do que está **implementado** em `Quarto.cs`: fundo por cor, luz ambiente por cor, tonemap Filmic, uma `OmniLight3D` quente com sombra, MSAA 2×.

| Momento | Direção |
|---|---|
| Dia (padrão do quarto) | Uma `DirectionalLight3D` quente (`#FFE9C7`, energia ~1,4) entrando pela janela, com sombra; ambiente azulado fraco (`#9FD3F0` a 0,3). Lê como sol forte lá fora e quarto mais escuro dentro. |
| Noite (incidente, estudo até tarde) | Sem sol; poste de sódio (`#F29A3A`) pela janela, luminária de mesa quente fraca, e o monitor como fonte principal (emissão do material da tela). |
| Gráfica | Lâmpada fluorescente/LED fria no teto (`#E8F0F0`), mais clara e plana que o quarto. Contraste com o quarto marca "trabalho para cliente". |

Limites (decisão do CLAUDE.md, detalhados aqui como proposta):

- Sem SDFGI, sem SSR, sem volumetria. SSAO só se o FPS na RX 580 em 1080p continuar acima de 60.
- No máximo 1 luz com sombra por cena e 2–4 luzes sem sombra.
- `LightmapGI` baked só se o quarto ficar plano demais sem ele; testar primeiro com luz ambiente bem ajustada.
- Glow leve (limiar alto) só para o monitor e a luz do poste.
- Tonemap: manter Filmic. AgX é alternativa a testar se o laranja do sódio estourar.

## 6. Tipografia

| Contexto | Fonte | Situação |
|---|---|---|
| Terminal e saídas | `DejaVu Sans Mono` / `Liberation Mono` via `SystemFont` | **Implementado** |
| Terminal (proposta de troca) | **JetBrains Mono** ou **IBM Plex Mono** (OFL), embarcada em `game/fontes/` | Proposta: não depender das fontes do sistema do jogador. |
| Interface da estação (botões, títulos, objetivos) | **Atkinson Hyperlegible** (OFL) | Proposta: legibilidade no monitor em 1080p, que é pendência aberta. |
| Mundo (placas, cartazes) | Letreiro pintado à mão: textura com texto desenhado, não `Label3D`. Para protótipo, **Bebas Neue** (OFL) em `Label3D`. | Proposta |
| Título "Manguinhos" | Ver seção 8. | Proposta |

Tamanhos mínimos (proposta): 17 px no terminal (já usado), 20 px no título da estação. A tela do monitor em `Quarto.cs` (640×400 em `SubViewport`) precisa ser conferida com o texto real antes de fixar tamanhos.

## 7. Referências do bairro

Levantamento completo, com links: `/mnt/project-files/NODO/identidade-visual/REFERENCIAS_MANGUINHOS.md` (pesquisa só na web, 17/10/2026; sem visita nem Street View navegado). Resumo do que importa para o visual:

**Confirmado por fonte**

- **Via férrea elevada com parque linear embaixo.** O PAC (obras desde 2008) elevou a linha do ramal Saracuruna da SuperVia, que dividia a comunidade, e criou embaixo uma "rambla" com caminhos, ciclovia, quadras, bancos e quiosques (projeto de Jorge Mario Jáuregui). Estação Manguinhos modernizada na mesma obra.
- **Avenida Leopoldo Bulhões** como via principal: tráfego intenso, três linhas de ônibus, só dois semáforos no trecho (em frente à Fiocruz e à entrada do Samora Machel), comércio em lojas térreas e barracas.
- **Equipamentos públicos** agrupados numa praça: Biblioteca-Parque (fechada por falta de verba em 2016; situação atual em aberto), Clínica da Família, UPA, cinema, Casa da Mulher, Centro da Juventude, três escolas na Leopoldo Bulhões.
- **Moradia de épocas diferentes:** comunidades desde ~1901 até os conjuntos do PAC (prédios baixos de padrão repetido).
- **Água:** rios Faria-Timbó e Jacaré e Canal do Cunha, assoreados e com esgoto, que transbordam (enchentes de 2013 e 2018). O nome vem do antigo mangue da enseada de Inhaúma.
- **Fiocruz:** Castelo Mourisco (neomourisco inspirado na Alhambra, 1905–1918), tombado pelo Iphan; Museu da Vida; portarias na Av. Brasil e na Leopoldo Bulhões.
- **Refinaria de Manguinhos:** tanques e torres à beira da Av. Brasil, o maior volume industrial do bairro.
- **Cultura e cotidiano:** feira, GRES Unidos de Manguinhos, Cine Manguinhos, projeto de balé.
- **Transporte:** trem, ônibus, BRT Transbrasil (estação Fiocruz), Avenida Brasil e Linha Amarela.

**Inferência, a conferir com fotos**

- Casas de bloco cerâmico aparente, laje usada como terraço, caixa d'água azul, vergalhão de espera, grades pintadas, fiação aérea densa, comércio no térreo.
- Portas de enrolar, letreiros pintados ou em lona, toldos, cadeiras de plástico na calçada, motos.
- Gráficas, lan houses e assistências técnicas no bairro (não encontradas em fonte; a gráfica do jogo é fictícia, o que não destoa).

**Consequências para este guia**

- A via elevada com o parque linear é o principal cenário de rua: real, recente e longe do estereótipo. É o caminho até a gráfica.
- A gráfica fica numa loja térrea fictícia no eixo da Leopoldo Bulhões.
- O Castelo aparece no horizonte com poucas peças low-poly (terracota, creme, cúpulas de cobre). A refinaria entra só como silhueta de tanques, sem nome; a empresa do jogo continua fictícia.
- A enchente pode virar evento de jogo (queda de energia, equipamento molhado, roteador no chão), tratado como problema real de infraestrutura e não como clima sombrio.
- Casas autoconstruídas e prédios do PAC permitem reaproveitar peças modulares, o que ajuda o PC modesto.
- O noticiário policial domina as buscas sobre o bairro; o levantamento confirma o repertório alternativo (escola, biblioteca, clínica, feira, samba, trem, rio, Fiocruz, trabalho) e é dele que o jogo tira o cenário.

## 8. Título e logo "Manguinhos"

**Proposta.**

- **Forma:** palavra "MANGUINHOS" em letras de letreiro pintado à mão (sem serifa, condensada, contorno), como placa de comércio do bairro. Abaixo, em monoespaçada pequena e verde fósforo: `mouriscoos · rio de janeiro` (decisão de 17/10/2026: a tela do PC é só o MouriscoOS).
- **Símbolo:** um nó de rede (ponto com três ligações) desenhado como o encontro de fios num poste. Liga a fiação do bairro ao tema do jogo.
- **Cores:** amarelo comércio sobre tijolo cru (versão bairro) e fósforo sobre fundo da estação (versão tela). A versão tela é a da inicialização da estação; a versão bairro é a da capa e do menu.
- **Tela de título:** a janela do quarto à noite, vista de dentro, com a via elevada e as luzes de sódio lá fora e o monitor aceso em primeiro plano. Usa a mesma cena do quarto, sem arte separada.
- Primeiro rascunho do logo em SVG, feito a partir de fonte OFL e convertido em curvas, para não depender de fonte com licença restrita.

## 9. Aplicação por cenário

### 9.1 Quarto da protagonista (primeiro marco)

**Implementado** (17/10/2026, `game/scripts/MontagemQuarto.cs`, a validar no PC do Claudio): itens 1 a 6 abaixo feitos com primitivas do Godot e a paleta (`game/scripts/Paleta.cs`), sem kit externo. Parede do fundo em bloco aparente e piso de cerâmica por shader (`game/shaders/blocos.gdshader`); janela com grade verde portão e vista da laje vizinha (caixa d'água, ferro de espera, varal, poste com fiação, Castelo ao longe); mesa de tábua sobre cavaletes, cadeira de plástico, gabinete bege aberto com a tampa no chão, roteador na prateleira, notebook servidor sobre estante, cama, ventilador girando, mochila, uniforme, caderno, cartaz, horário de aulas, extensão com benjamim. Luz de dia: sol com sombra pela janela, duas luzes sem sombra (rebatida e monitor), sem GI. O cabo de rede azul fica com o tutorial (`CaboRede.cs`).

**Proposta**, em ordem de impacto:

1. Paredes: uma de tijolo cru (a que ainda não foi rebocada), as outras de reboco gasto. Piso de cerâmica simples ou cimento queimado.
2. Janela com grade de ferro (verde portão) e vista da laje vizinha com caixa d'água azul e fiação. Pode ser um plano com textura no início.
3. Mesa improvisada (tábua sobre cavaletes ou mesa de cozinha antiga), cadeira de plástico ou de escritório gasta.
4. PC de peças usadas com a tampa lateral aberta; roteador da operadora; o "servidor" como um notebook velho ou mini PC sobre uma caixa. Cabos visíveis e um cabo de rede azul que pode virar interação (escopo, seção 3).
5. Objetos de vida: ventilador de coluna, mochila e uniforme escolar, cartaz de show/escola, extensão com benjamim, caneca, caderno de anotações (eco do app Notas).
6. Luz conforme a seção 5, dia como padrão.

### 9.2 Gráfica do bairro (chamados curtos)

**Proposta.**

- Loja térrea fictícia no eixo da Leopoldo Bulhões, porta de aço de enrolar, letreiro pintado à mão em amarelo comércio (porta e letreiro são inferência a conferir).
- Balcão com vidro e cartazes de serviços (xerox, impressão, plastificação, currículo, foto 3x4).
- Dois ou três PCs de idades diferentes, uma impressora multifuncional em rede, um roteador com etiqueta escrita à mão, fios presos com abraçadeira. Cada chamado deve ter um objeto físico correspondente.
- Luz fria e plana; cores de papel, cartaz e plástico.

### 9.3 Depois do primeiro marco (só direção)

- **Bairro entre cenas:** recorte da rua da protagonista até a gráfica, passando pelo parque linear sob a via férrea elevada e chegando à Leopoldo Bulhões (decisão aberta no escopo sobre andar livre ou trocar de cena).
- **Startup:** escritório pequeno alugado; mesma paleta com menos tijolo e mais branco de parede de escritório.
- **Infraestrutura pública:** sala de operação de empresa fictícia; o Castelo Mourisco da Fiocruz pode aparecer como vizinho e referência de ciência pública, sem que o jogo atribua à Fiocruz sistemas ou incidentes.

## 10. Próximos passos sugeridos

| Passo | Onde valida |
|---|---|
| Conferir as inferências da paleta e dos objetos com fotos (Commons, acervo da Casa de Oswaldo Cruz, Street View) | Nuvem + Claudio |
| Centralizar as cores em uma classe `Paleta` em `game/scripts/` e usar no quarto e na estação | Nuvem (código) + PC do Claudio |
| Embarcar fonte OFL do terminal e da interface e testar legibilidade em 1080p | PC do Claudio |
| Quarto, passos 1–6 da seção 9.1, com kit Kenney recolorido | PC do Claudio (FPS na RX 580) |
| Teste de luz dia/noite e medição de FPS | PC do Claudio |
| Rascunho do logo em SVG | Nuvem, revisão do Claudio |
| `game/assets/CREDITOS.md` com origem e licença de cada asset | Nuvem |

## Portais institucionais — aplicação de 18/10/2026

A primeira aplicação das identidades do Colégio Imperial, da UFGB e da Fundação Manguinhos está em [Identidades institucionais](IDENTIDADES_INSTITUCIONAIS.md): símbolos vetoriais próprios, paletas editoriais e composições distintas dentro do navegador Adwaita. Implementada para avaliação visual no PC; não implica aprovação das marcas pelo usuário.
