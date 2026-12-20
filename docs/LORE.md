# Manguinhos — lore e campanha

**Registro:** 17/10/2026, madrugada, horário de Brasília. Substitui a campanha "homelab → startup → infraestrutura pública" de [ESCOPO.md](ESCOPO.md) e reúne o que foi alinhado com o Claudio até aqui. A lore anterior do Game NODO continua em [referencia/LORE_NO_HOMELAB.md](referencia/LORE_NO_HOMELAB.md).

**Atualização (19/12/2026):** **proposta** de alinhamento da narrativa e da progressão técnica com **Segurança da Informação e Cibersegurança (Blue Team / Defesa)**, mapeada ao `ACERVO_SI` (54 tópicos / 29 editais 2022–2026) para apoiar a preparação para concursos públicos. Em 20/12/2026, o motor recebeu o [porte dos chamados da demo](PLANO_PORTE_SI.md). A progressão das fases posteriores continua em proposta.

Como no resto da documentação, cada item é **decisão** (dita pelo usuário), **proposta** (sugestão a validar) ou **aberto**.

## 1. Ethos

**Decisão** (18/10/2026): o ethos de Manguinhos é uma **crítica ao neoliberalismo implementado no Brasil**. O jogo demonstra como um ecossistema de entes públicos e de serviços públicos pode oferecer oportunidades de integração e ascensão social, sustentando condições materiais de subsistência, formação, trabalho e produção científica e intelectual a serviço da comunidade.

O Colégio Imperial, a Universidade Federal da Guanabara, a Fundação Manguinhos, seu telecentro e a Empresa Pública de Infraestrutura e Sustentação Tecnológica compõem esse ecossistema. A integração entre educação pública, bolsas, pesquisa, serviços e trabalho permite que o conhecimento circule entre as instituições e o território. Os termos de cooperação da Fundação com o colégio e a universidade, assim como o financiamento do telecentro pela Empresa Pública, dão continuidade a essas relações.

A trajetória da protagonista torna essa integração concreta: no último ano do técnico em Redes de Computadores, ela se inscreve no processo seletivo de um projeto de extensão do colégio e atua como bolsista no telecentro; durante a graduação em Ciência da Computação, ela se inscreve na iniciação científica da universidade e desenvolve pesquisa no mesmo espaço (**proposta de 19/12/2026:** foco em **Segurança da Informação, defesa cibernética, privacidade/LGPD e resposta a incidentes**, preparando-a para atuar com **ETIR/CSIRT**). O concurso para a Empresa Pública prolonga sua atuação nesse ecossistema — alinhado às referências do setor público brasileiro (`GSI/PR`, `CTIR Gov`, `PNSI`, `PNCiber`, `E-Ciber` e `PPSI`). As inscrições nos sistemas institucionais e a identificação da Empresa Pública como desenvolvedora e responsável pela sustentação desses sistemas fazem parte dessa experiência, conforme registrado no [roadmap, seção 4.1](../roadmap.md#41-navegador-e-sistemas-institucionais).

A ascensão social da personagem está ligada às condições coletivas que permitem desenvolver seu talento: renda para se manter, tempo para estudar e experimentar, acesso à infraestrutura, orientação e continuidade de trabalho. A estabilidade e a autonomia conquistadas ampliam sua capacidade de contribuir com o bairro. O conhecimento produzido permanece disponível para os projetos e serviços da comunidade, e as necessidades dos frequentadores do telecentro alimentam novas práticas e perguntas de pesquisa.

Esse ethos orienta a experiência jogável por meio de situações cotidianas: uma bolsa que permite continuar estudando, uma oficina que depende da infraestrutura funcionando, um serviço recuperado e uma pesquisa que responde a uma necessidade local. As instituições têm limites, conflitos e pessoas com interesses próprios; sua continuidade exige financiamento, manutenção, cooperação e participação comunitária. O jogador participa desse trabalho e percebe seus efeitos na própria trajetória e na vida de quem utiliza os serviços.

| Tema | Situação |
|---|---|
| O jogo acompanha o cotidiano e as dinâmicas diárias de uma jovem da periferia do Rio, moradora de Manguinhos, com talento para infraestrutura de TI e (**proposta**) segurança defensiva (Blue Team). Ele começa em incidentes simples e a história cresce em complexidade junto com o cenário. | **Decisão** (base); **proposta** (foco SI). |
| A cidade do Rio é o universo do jogo em todas as fases. | **Decisão.** |
| O jogo será vendido. | **Decisão.** |
| Retratar o bairro com cuidado, sem caricatura e sem estereótipo de violência; a tensão vem dos incidentes técnicos (falhas, ataques, vazamentos e recuperação). | **Decisão** (herdada de [IDENTIDADE_VISUAL.md](IDENTIDADE_VISUAL.md)). |
| A protagonista é mulher. | **Decisão** (17/10/2026). Os textos do jogo já falam em segunda pessoa ("você"), sem marcar gênero. |

## 2. Campanha

| Fase | Conteúdo | Situação |
|---|---|---|
| **Escola** (abertura) | Último ano do ensino médio num colégio federal tradicional, inspirado no Colégio Pedro II, no campus do Centro do Rio. Poucas cenas simples no prédio. O homelab no quarto e os primeiros chamados da gráfica do bairro acontecem nesta fase. **Proposta SI:** fundamentos práticos de Tier 1 (`T31`, `T21–T23`, `T32`, `T35`, `T38`, `T39`, `T48`, `T52`, `T53`, `T13`). | **Decisão**, incluindo o campus do Centro (17/10/2026). |
| Escola expandida | Mais conteúdo na escola, depois do lançamento ou como DLC. | **Proposta do Claudio**, sem compromisso. |
| **Vestibular** | Transição para a universidade. | **Decisão.** Forma de jogar: **aberto**. |
| **Universidade e Empresa Júnior** (mid game) | Bacharelado em Ciência da Computação numa universidade federal inspirada na UNIRIO. A personagem entra na Empresa Júnior, que atende o setor de infraestrutura tecnológica de uma instituição de pesquisa em saúde inspirada na Fiocruz, em Manguinhos. É a fase mais complexa do jogo. **Proposta SI:** apoio à **ETIR/CSIRT** institucional, gestão de riscos (`T04`), ISO 27001/27002 (`T03`), gestão de vulnerabilidades (`T43`), logs/SIEM (`T44`) e forense (`T47`/RFC 3227). | **Decisão.** |
| **Concurso** (fase final) | Aprovação em concurso na Empresa Pública de Infraestrutura e Sustentação Tecnológica, uma empresa genérica com referência na Dataprev. **Proposta SI:** governança, conformidade e normativos públicos (`T17`, `T18` — GSI/PR, PNSI, PNCiber, E-Ciber, PPSI, LAI). | **Decisão**, para o futuro. |

A Empresa Júnior **substitui a startup** do escopo anterior. **Decisão**, por consequência da campanha acima.

### 2.1 Vínculo da Empresa Júnior com a instituição

Na proposta original, a Empresa Júnior tem um contrato de manutenção da infraestrutura. **Proposta:** tratar o vínculo como um projeto pontual ou estágio por convênio da universidade. Na vida real, uma empresa júnior dificilmente mantém sistemas críticos de um órgão federal, contratados por licitação. O ajuste preserva a credibilidade que o jogo quer ter como simulador. **Aguardando decisão.**

## 3. Nomes das instituições

**Decisão** (17/10/2026): as instituições reais servem de referência, e o jogo usa nomes fictícios. Os nomes reais são marcas de instituições públicas, e o jogo retrata incidentes nos sistemas delas.

| Referência real | Nome no jogo | Situação |
|---|---|---|
| Colégio Pedro II | Colégio Imperial | **Decisão** (17/10/2026) |
| UNIRIO | Universidade Federal da Guanabara (UFGB) | **Decisão** (17/10/2026) |
| Empresa Júnior da UNIRIO | Guanabara Jr. | **Decisão** (17/10/2026) |
| Fiocruz | Fundação Manguinhos | **Decisão** (17/10/2026) |
| Dataprev | Empresa Pública de Infraestrutura e Sustentação Tecnológica | **Decisão** (17/10/2026). Sigla: **aberto**. |

O Castelo Mourisco já aparece da janela do quarto. Se a Fundação Manguinhos terá um castelo equivalente é **aberto**.

## 4. Geografia e cenas

- **Manguinhos** é o bairro onde a protagonista mora (**decisão**). A instituição de pesquisa fica no próprio bairro: no meio do jogo, ela trabalha no lugar que vê da janela de casa.
- **Trajeto diário** de Manguinhos até o colégio, no Centro, e depois até a universidade, na Urca, de trem, metrô ou ônibus. Mostra a cidade e a desigualdade sem discurso. **Proposta.**
- **Cenas internas:** colégio, sede física da Empresa Júnior na universidade e visitas ao setor de infraestrutura da instituição de pesquisa. **Decisão.**
- **Cenas-vinheta** ligadas por deslocamentos, em vez de cidade aberta. **Proposta**, compatível com o desempenho do PC de desenvolvimento.

## 5. Padrão visual

| Tema | Situação |
|---|---|
| As cenas internas têm, no mínimo, a densidade visual e a qualidade das cenas do IT Specialist Simulator. | **Decisão** (17/10/2026). |
| Engine continua Godot 4 .NET. O padrão do IT (low-poly, luz de teto, SSAO, muitos objetos) está dentro do que o Godot e a RX 580 fazem. | **Decisão.** |
| Primeira fase do roadmap: foco nas dinâmicas dentro das instituições (colégio, Guanabara Jr., setor de infraestrutura da Fundação Manguinhos e o quarto). As cenas internas seguem o padrão do IT. | **Decisão** (17/10/2026). |
| Cenas externas densas, com maior fidelidade e trabalho artístico pesado (rua, trajeto, bairro), ficam para uma fase posterior do roadmap. | **Decisão** (17/10/2026). A decisão "realista com IA" vale para essa fase externa. |
| Interiores com a densidade do IT **e elementos da realidade carioca**. O ganho de trabalhar bem as referências ao contexto geográfico não é abandonado. | **Decisão** (17/10/2026). |
| Como o Rio entra nos interiores: pelas janelas (Pão de Açúcar da Guanabara Jr., na Urca; o castelo da Fundação Manguinhos; o casario do Centro no Colégio Imperial), por objetos-símbolo feitos para o jogo (carteira de fórmica, quadro verde, azulejo, ar-condicionado de janela, bebedouro de galão, garrafa térmica de café, plaqueta de patrimônio, nobreak com aviso) e por detalhes de superfície (cartazes, avisos escritos à mão, português real nas telas). A densidade vem de uma família de assets base; as peças cariocas são simplificadas para o estilo dela, para não destoar. | **Proposta.** Prova em andamento: sala da Guanabara Jr. |
| Produção de assets: Blender por script no PC; geração por IA no Colab para peças orgânicas; kits CC0 (Kenney, Quaternius, KayKit, Poly Haven). Para geração por IA em asset definitivo, preferir TRELLIS (MIT) ao Hunyuan3D-2, cuja licença exclui UE, Reino Unido e Coreia do Sul. | **Proposta.** Teste de ponta a ponta feito em 17/10/2026 com Hunyuan3D-2 numa L4 (0,36 unidade de computação). |

## 6. O que o IT tem e falta aqui (referência de volume)

Capturas do IT Specialist Simulator analisadas em 17/10/2026. **Proposta** de lista de sistemas para planejar o escopo, sem compromisso de copiar:

- menu, novo jogo com avatar, slots de save, dificuldade, telas de carregamento com dicas;
- HUD com data e hora, experiência, energia, nível, reputação e árvore de especializações;
- tablet com apps (e-mail com vários remetentes, autenticação, PDF, antivírus, pagamentos, notas, navegador, arquivos), mochila e mapa;
- sistema operacional simulado no monitor, com janelas, gerenciador de servidor e explorador de arquivos;
- vários ambientes interligados.

O diferencial do Manguinhos continua sendo o motor: mundo imutável, evidência atual e falso sucesso recusado.
