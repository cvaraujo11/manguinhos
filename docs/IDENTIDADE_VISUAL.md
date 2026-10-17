# Manguinhos — identidade visual

**Registro:** 17/10/2026. Complementa [ESCOPO.md](ESCOPO.md), seção 7 ("Estilo visual do 3D e origem dos assets").

Como no escopo, cada item é marcado como **decisão** (dita pelo usuário), **proposta** (a validar no PC do Claudio) ou **implementado** (já está no código em `game/`). Nada aqui altera cenas ou scripts; este guia orienta as próximas entregas.

## 1. Decisões e restrições que este guia segue

| Tema | Situação |
|---|---|
| Manguinhos é o bairro onde o protagonista mora | **Decisão** (17/10/2026). `Narrativa.Local` já diz "Manguinhos, Rio de Janeiro". |
| Estilo 3D low-poly/estilizado, sem SDFGI, luz baked só quando necessário | **Decisão** (CLAUDE.md), pelo PC de desenvolvimento (Athlon 240GE, RX 580). |
| Assets CC0 (kenney.nl, polyhaven, ambientcg) ou feitos para o jogo | **Decisão.** |
| Manguinhos é um bairro real: cotidiano retratado com cuidado, sem caricatura e sem estereótipo de violência | **Decisão.** |
| A empresa pública do arco final é fictícia | **Decisão.** |
| Estação NODO em verde sobre verde quase preto | **Implementado** (`Estacao.cs`, `Quarto.cs`). |

## 2. Ideia central

> **Infraestrutura que a gente vê.** Manguinhos é atravessado por infraestrutura: trilhos, avenidas, canais, fiação nos postes, caixas d'água nas lajes, e o campus da Fiocruz ao lado. O jogo é sobre aprender a cuidar de infraestrutura. A identidade visual liga as duas coisas: o que o protagonista configura na tela tem um equivalente físico que o jogador enxerga no bairro.

Consequências práticas (proposta):

- **Cotidiano antes de paisagem.** O bairro aparece em objetos de uso: o portão de ferro pintado, o varal, a lan house que virou gráfica, o ventilador de coluna, a extensão com benjamim. Nada de skyline de cartão-postal.
- **Calor e luz forte.** O Rio de dia é luz dura e quente, sombra curta, céu claro. A noite é sódio laranja da rua contra o verde frio da estação.
- **Feito à mão, ainda não terminado.** Paredes de tijolo sem reboco ao lado de paredes pintadas, a laje com ferro de espera, o PC de peças usadas com o gabinete aberto. "Em obra" é o estado do protagonista também.
- **Cuidado, não exotismo.** Pessoas trabalhando, estudando, conversando na porta. A tensão do jogo vem de incidentes técnicos, nunca de violência ou da polícia.

## 3. Paleta

Todas as cores são **proposta**, exceto as marcadas como implementadas. Os nomes servem para conversar sobre a cena e para virar constantes no código depois.

### 3.1 Estação NODO (tela do PC)

| Nome | Hex | Uso | Situação |
|---|---|---|---|
| Fósforo | `#8CF2A6` | Texto principal, título, prompt | **Implementado** (`Color(0.55, 0.95, 0.65)`) |
| Fundo da estação | `#0A1410` | Fundo do painel e da tela no monitor | **Implementado** (`Color(0.04, 0.08, 0.06)`) |
| Fósforo apagado | `#4F8A63` | Texto secundário, placeholder, saída antiga | Proposta |
| Âmbar de alerta | `#F2C14E` | Aviso, incidente em andamento | Proposta |
| Vermelho tijolo | `#E0674A` | Erro, verificação recusada (falso sucesso) | Proposta |
| Azul caixa d'água | `#5AB4E6` | Links, nomes de máquina, endereço de rede | Proposta |

Regras (proposta): o verde continua a cor da "voz" do NODO; âmbar e vermelho só aparecem quando o mundo do motor está num estado que justifica (incidente, verificação recusada). O vermelho da estação é o mesmo tijolo do bairro, para que o erro na tela "pertença" ao lugar.

### 3.2 Bairro e interiores

| Nome | Hex | Referência | Uso |
|---|---|---|---|
| Tijolo cru | `#B5653F` | Parede sem reboco, comum nas casas de alvenaria | Fachadas, muros, o quarto antes de pintar |
| Reboco gasto | `#D9CBB0` | Parede rebocada e desbotada pelo sol | Paredes internas e externas |
| Azul caixa d'água | `#3E8FCB` | Caixas d'água de polietileno nas lajes | Destaque recorrente na silhueta das lajes |
| Verde portão | `#2F7D5B` | Portões e grades pintados | Esquadrias, portas de aço |
| Amarelo comércio | `#F2C230` | Placas pintadas à mão, toldos | Gráfica, comércio de rua |
| Rosa castelo | `#D88A78` | Fachada do castelo da Fiocruz | Ponto de referência distante, fase de infraestrutura pública |
| Cinza concreto | `#8C8C88` | Viaduto, via elevada, calçada | Infraestrutura urbana |
| Fio preto | `#1E1E22` | Fiação dos postes, cabos | Cabos no mundo e no quarto |
| Céu do meio-dia | `#9FD3F0` | | Fundo diurno |
| Sódio | `#F29A3A` | Luz de poste à noite | Luz noturna da rua |

Os valores são ponto de partida. Quando o levantamento da seção 7 estiver pronto, as cores devem ser conferidas contra as fotos e registros levantados ali.

### 3.3 Equilíbrio de cor (proposta)

- Superfícies grandes ficam dessaturadas (reboco, concreto, piso); a cor saturada vai em objetos pequenos e repetidos (caixa d'água, portão, placa, cabo de rede azul).
- O monitor com a estação é sempre o ponto mais saturado e mais frio da cena interna. O olho do jogador volta para ele sem marcador de interface.

## 4. Estilo dos modelos

**Proposta.**

| Aspecto | Direção |
|---|---|
| Geometria | Low-poly com chanfros grandes; formas lidas pela silhueta. Móveis 200–1.500 triângulos; casa inteira do bairro até ~5.000. |
| Textura | Cor chapada por material (como já está em `Quarto.cs`) e, quando precisar, uma textura pequena de 256–512 px (tijolo, reboco, azulejo) do ambientcg ou polyhaven reduzida. Sem mapas normais nos objetos pequenos. |
| Kits de partida | Kenney "Furniture Kit", "City Kit (Suburban/Roads)", "Building Kit" como base, recoloridos com a paleta. Itens próprios para o que é específico do lugar: caixa d'água, laje com ferro de espera, poste com fiação, portão de ferro, gabinete de PC aberto. |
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

A pesquisa de referências visuais de Manguinhos está sendo feita em outra frente e será gravada em `/mnt/project-files/NODO/identidade-visual/REFERENCIAS_MANGUINHOS.md`. Este guia não depende dela para começar, mas as cores da seção 3.2 e os objetos da seção 9 devem ser conferidos contra ela. Até lá, os elementos abaixo são **hipóteses** a confirmar:

- Via férrea elevada (ramal da SuperVia) e estação Manguinhos.
- Campus da Fiocruz e o castelo mourisco visível do bairro.
- Avenida Brasil, Linha Amarela e viadutos próximos.
- Canal do Cunha e rios canalizados.
- Casas de alvenaria em vários estágios, lajes com caixa d'água, comércio no térreo.
- Equipamentos públicos recentes (biblioteca, parque linear), se as referências confirmarem.

## 8. Título e logo "Manguinhos"

**Proposta.**

- **Forma:** palavra "MANGUINHOS" em letras de letreiro pintado à mão (sem serifa, condensada, contorno), como placa de comércio do bairro. Abaixo, em monoespaçada pequena e verde fósforo: `nodo · fedora linux · rio de janeiro`.
- **Símbolo:** um nó de rede (ponto com três ligações) desenhado como o encontro de fios num poste. Liga o nome NODO, a fiação do bairro e o tema do jogo.
- **Cores:** amarelo comércio sobre tijolo cru (versão bairro) e fósforo sobre fundo da estação (versão tela). A versão tela é a da inicialização da estação; a versão bairro é a da capa e do menu.
- **Tela de título:** a janela do quarto à noite, vista de dentro, com a via elevada e as luzes de sódio lá fora e o monitor aceso em primeiro plano. Usa a mesma cena do quarto, sem arte separada.
- Primeiro rascunho do logo em SVG, feito a partir de fonte OFL e convertido em curvas, para não depender de fonte com licença restrita.

## 9. Aplicação por cenário

### 9.1 Quarto do protagonista (primeiro marco)

Já **implementado**: caixa graybox com piso, paredes, mesa, PC, monitor com `SubViewport`, roteador, servidor, cama, luz omni quente.

**Proposta**, em ordem de impacto:

1. Paredes: uma de tijolo cru (a que ainda não foi rebocada), as outras de reboco gasto. Piso de cerâmica simples ou cimento queimado.
2. Janela com grade de ferro (verde portão) e vista da laje vizinha com caixa d'água azul e fiação. Pode ser um plano com textura no início.
3. Mesa improvisada (tábua sobre cavaletes ou mesa de cozinha antiga), cadeira de plástico ou de escritório gasta.
4. PC de peças usadas com a tampa lateral aberta; roteador da operadora; o "servidor" como um notebook velho ou mini PC sobre uma caixa. Cabos visíveis e um cabo de rede azul que pode virar interação (escopo, seção 3).
5. Objetos de vida: ventilador de coluna, mochila e uniforme escolar, cartaz de show/escola, extensão com benjamim, caneca, caderno de anotações (eco do app Notas).
6. Luz conforme a seção 5, dia como padrão.

### 9.2 Gráfica do bairro (chamados curtos)

**Proposta.**

- Térreo de sobrado, porta de aço de enrolar, placa pintada à mão em amarelo comércio.
- Balcão com vidro e cartazes de serviços (xerox, impressão, plastificação, currículo, foto 3x4).
- Dois ou três PCs de idades diferentes, uma impressora multifuncional em rede, um roteador com etiqueta escrita à mão, fios presos com abraçadeira. Cada chamado deve ter um objeto físico correspondente.
- Luz fria e plana; cores de papel, cartaz e plástico.

### 9.3 Depois do primeiro marco (só direção)

- **Bairro entre cenas:** recorte da rua do protagonista até a gráfica (decisão aberta no escopo sobre andar livre ou trocar de cena).
- **Startup:** escritório pequeno alugado; mesma paleta com menos tijolo e mais branco de parede de escritório.
- **Infraestrutura pública:** sala de operação de empresa fictícia; o castelo rosa da Fiocruz pode aparecer como vizinho e referência de ciência pública, sem que o jogo atribua à Fiocruz sistemas ou incidentes.

## 10. Próximos passos sugeridos

| Passo | Onde valida |
|---|---|
| Incorporar `REFERENCIAS_MANGUINHOS.md` e ajustar paleta e lista de objetos | Nuvem (documento) |
| Centralizar as cores em uma classe `Paleta` em `game/scripts/` e usar no quarto e na estação | Nuvem (código) + PC do Claudio |
| Embarcar fonte OFL do terminal e da interface e testar legibilidade em 1080p | PC do Claudio |
| Quarto, passos 1–6 da seção 9.1, com kit Kenney recolorido | PC do Claudio (FPS na RX 580) |
| Teste de luz dia/noite e medição de FPS | PC do Claudio |
| Rascunho do logo em SVG | Nuvem, revisão do Claudio |
| `game/assets/CREDITOS.md` com origem e licença de cada asset | Nuvem |
