# Inventário 3D para a sede do telecentro

Levantamento de 18/10/2026, sobre os arquivos locais do repositório.

**Já há uma primeira sede navegável:** estações de informática, atendimento, oficinas de redes, trabalho da equipe e apoio cotidiano foram montados na [cena Telecentro](../game/cenas/Telecentro.tscn). Por indicação do usuário em 18/10/2026, as imagens da pasta `/home/eu/Documentos/manguinhos/NAHM/` orientam a arquitetura e a identidade visual. O catálogo abaixo conserva o levantamento dos 136 GLBs; paredes, arcos e demais elementos novos da sede são gerados por código.

**Planta de estudo v1 (18/10/2026):** [desenho, distribuição e instruções para jogar](telecentro/README.md), com pavilhão de 18 × 12 m, galeria de 2,10 m, dez postos públicos, oficina, equipe/pesquisa, atendimento, convivência e sanitário. A primeira implementação usa essa distribuição. [SVG](telecentro/planta.svg), [PNG](telecentro/planta.png) e [coordenadas](telecentro/planta.json) são gerados junto ao JSON consumido pela cena.

## 1. Acervo disponível

| Conjunto em `game/assets/modelos/` | GLBs | Conteúdo e utilidade |
|---|---:|---|
| `ia/laboratorio/` | 8 | Bancada para três PCs, cadeira azul, gabinete, LCD de 17”, estabilizador, dois quadros brancos e samambaia. Base mais direta para o salão de informática. |
| `ia/laboratorio/chamados/` | 8 | AP de teto, projetor, tela, cabo de rede, patch cord, kit de crimpagem, ferramentas e HD. Base das oficinas e manutenção. |
| `ia/grafica/` | 10 | Balcão, impressora, estante de resmas, guilhotina, encadernadora, plastificadora, banqueta, planta, maquininha e cartaz de preços. Reaproveitamento seletivo para atendimento e impressão. |
| `ia/moveis/` | 11 | Mesa MDF, monitor, teclado, mouse, notebook, livros, estante, caixa e três versões de cama. Periféricos e mobiliário de apoio; camas fora da seleção inicial. |
| `ia/sede/` | 15 | Mesas de escritório/reunião, cadeiras, estante de aço, frigobar, lixeira, caixas, som, plantas e cabideiro, incluindo variantes. Apoio administrativo, com revisão de escala. |
| `carioca/` | 19 | Gabinetes, rack, nobreak, armário, filtro de linha, telefone, climatização, bebedouro, café, canecas, mochila, relógio, extintor e vista da Urca. Infraestrutura e objetos cotidianos. |
| `ia/colegio/` | 7 | Carteira, cadeira escolar, mesa do professor, armário de madeira, quadro verde, ventilador de teto e azulejo. Acervo disponível; não há cena própria de sala de aula entre as cenas atuais. |
| `ia/` (raiz) | 16 | Oito peças com versões original/estilizada: gabinete bege, carteira, quadro verde, cadeira plástica, ventilador de coluna, mochila, espada-de-são-jorge e caixa de som. Alternativas para composição. |
| `ia/quarto/` | 17 | Roteador, luminária, apostilas, ventilador de mesa, planta, mapa do RJ, arte e objetos pessoais, com variantes. Seleção de objetos para estudo e convivência. |
| `kenney_furniture/` | 25 | Kit de referência com móveis, periféricos e decoração. Preservado no acervo; priorizar os conjuntos já adaptados à identidade do jogo. |
| **Total** | **136** | **31,6 MiB; 134 conteúdos distintos por SHA-256.** |

Esses números contam arquivos, não tipos únicos de objeto, aprovações visuais ou peças colocadas numa cena. Existem variantes de textura e modelos diferentes com o mesmo nome, como `carteira_formica` na raiz de `ia/` e em `ia/colegio/`. O caminho completo identifica a peça.

Há duas duplicações exatas: `samambaia_vaso.glb` em `ia/grafica/` e `ia/laboratorio/`; `ventilador_mesa.glb` e `ventilador_mesa_estilizada.glb` em `ia/quarto/`. Nenhum arquivo foi removido.

## 2. Seleção para os ambientes do telecentro

Esta é uma avaliação de reaproveitamento do acervo, sem fixar planta, número de computadores ou programa definitivo do edifício.

| Ambiente / função | Peças já disponíveis | Condição para uso |
|---|---|---|
| **Informática e acesso público** | `ia/laboratorio/bancada_laboratorio`, `monitor_lcd_17`, `gabinete_preto_antigo`; `ia/moveis/teclado`, `mouse`; cadeira azul ou `ia/colegio/cadeira_escolar`. | O laboratório já monta três bancadas de três PCs e a estação docente. Reaproveitar a montagem; configurar identidades e permissões próprias do telecentro. A cadeira escolar é uma opção bem mais leve que a azul. |
| **Atendimento e impressão** | `ia/grafica/balcao_atendimento`, `impressora_multifuncional`, `estante_resmas`; armários, cadeiras e materiais de papelaria dos demais conjuntos. | Balcão de 1,05 m serve como peça de recepção; avaliar também um posto baixo para atendimento sentado. Cartaz comercial e maquininha ficam fora da seleção inicial de um serviço público gratuito. |
| **Oficinas de redes e manutenção** | Oito peças de `ia/laboratorio/chamados/`; `carioca/rack_parede`, `nobreak`, `filtro_linha`; `ia/quarto/roteador_domestico`; quadro branco. | O rack já representa switch e patch panel no mesmo conjunto. Não há peças independentes de switch/patch panel nem pontos RJ45 de parede no catálogo GLB. Projetor, AP e tela exigem orientação de fixação. |
| **Equipe, extensão e pesquisa** | `ia/moveis/mesa_mdf`, `notebook_servidor`, livros; `ia/colegio/mesa_professor_madeira`; `ia/sede/cadeira_giratoria`, estante, caixas e mesas. | Mesa MDF e mesa do professor são boas bases dimensionais. Mesas do conjunto `sede` precisam de revisão antes da composição final. O notebook é uma peça visual; o comportamento de servidor vem do jogo. |
| **Acolhimento e apoio cotidiano** | Bebedouro, garrafa térmica, canecas, frigobar, lixeira, cabideiro, relógio, ventiladores, ar-condicionado, plantas e mapa do RJ. | Reaproveitar para um lugar vivido, de trabalho comunitário e permanência. Dosar plantas densas e revisar cores/texturas junto à iluminação do novo espaço. |

### Medidas que influenciam a montagem

Medidas dos vértices do GLB, com sua hierarquia aplicada, antes de qualquer escala da cena Godot. Ordem: largura × altura × profundidade.

| Peça | Dimensões (m) | Triângulos | Leitura para a sede |
|---|---|---:|---|
| `ia/laboratorio/bancada_laboratorio` | 2,400 × 0,750 × 0,700 | 2.406 | Base já usada para três estações; o número final depende da circulação e dos equipamentos. |
| `ia/moveis/mesa_mdf` | 1,500 × 0,760 × 0,660 | 364 | Boa candidata para posto individual e trabalho da equipe. |
| `ia/colegio/mesa_professor_madeira` | 1,200 × 0,760 × 0,600 | 632 | Alternativa de mesa já em altura coerente com as anteriores. |
| `ia/colegio/cadeira_escolar` | 0,400 × 0,800 × 0,450 | 692 | Alternativa leve para oficinas e estações. |
| `ia/laboratorio/cadeira_polipropileno_azul` | 0,450 × 0,800 × 0,500 | 8.800 | Disponível e já integrada; cara para repetição em grande quantidade. |
| `ia/sede/mesa_escritorio` | 1,285 × 0,673 × 0,687 | 1.096 | Mais baixa que as mesas acima; revisar proporções e altura do tampo. |
| `ia/sede/mesa_reuniao` | 1,473 × 0,572 × 0,783 | 628 | Baixa para reunião com as cadeiras disponíveis; corrigir ou substituir. |
| `ia/sede/cadeira_fixa` | 0,350 × 0,822 × 0,350 | 808 | Estreita em relação às outras cadeiras; revisar proporções. |
| `ia/grafica/balcao_atendimento` | 1,600 × 1,050 × 0,600 | 808 | Não equivale, por si só, a um posto acessível de atendimento. |
| `ia/laboratorio/monitor_lcd_17` | 0,380 × 0,380 × 0,180 | 804 | Modelo 4:3 já usado com tela interativa no laboratório e na gráfica. |

Altura total da caixa não é automaticamente altura do assento ou do tampo. As observações de escala pedem conferência da composição; não representam certificação ergonômica ou de acessibilidade.

## 3. Elementos 3D construídos por código

Esses elementos não entram nos 136 GLBs. Parte já está em auxiliares compartilhados; parte exige extrair/adaptar métodos de uma cena.

| Fonte | Elementos existentes | Forma de reaproveitar |
|---|---|---|
| [MontadorSala.cs](../game/scripts/lugares/MontadorSala.cs) e [MalhaColorida.cs](../game/scripts/lugares/MalhaColorida.cs) | Caixas, blocos com colisão, malha de cores por vértice, calhas de fluorescente, placas, textos 3D, bilhetes e papéis. Posicionamento de GLB pela base e medição do topo. | Auxiliares compartilhados para montar o primeiro volume da sede e distribuir os objetos. Não constituem um kit pronto de portas, janelas e corredores. |
| [Laboratorio.cs](../game/scripts/lugares/Laboratorio.cs) | Sala de 6,4 × 8,4 m, pé-direito de 3,4 m, granilite, paredes com barrado, janelas, iluminação, nove PCs de alunos e posto docente. Tela de projeção, LEDs e marcas físicas de manutenção. | Principal referência de montagem do salão e das oficinas. Os métodos, textos e interações estão vinculados ao colégio e precisam de adaptação. |
| [Grafica.cs](../game/scripts/lugares/Grafica.cs) | Atendimento, monitor interativo, saída de folhas da impressora, iluminação e entorno comercial. | Referência para atendimento e impressão comunitária; adaptar a lógica e os textos ao serviço público. |
| [SalaGuanabaraJr.cs](../game/scripts/poc/SalaGuanabaraJr.cs) | Interior de 6 × 5 m com quatro postos, reunião, café, armários, rack, avisos e infraestrutura. | Prova de composição administrativa já existente; não confundir a pasta de modelos `ia/sede/` com uma sede pronta do telecentro. |
| [MontagemQuarto.cs](../game/scripts/MontagemQuarto.cs), [CasteloMourisco.cs](../game/scripts/lugares/CasteloMourisco.cs) e [VistaUrca.cs](../game/scripts/lugares/VistaUrca.cs) | Quarto, gabinete aberto com componentes, cadeira, ventilador de coluna animado, tijolos/cerâmica, lajes, fios e vizinhança; castelo e paisagem da Urca. | Detalhes cotidianos e fundos de janela. O castelo é cenário distante, não um edifício com interior navegável. A vista da Urca pertence a outro contexto geográfico. |

As cenas existentes são [Quarto](../game/cenas/Quarto.tscn), [Laboratorio](../game/cenas/Laboratorio.tscn), [Grafica](../game/cenas/Grafica.tscn), [Telecentro](../game/cenas/Telecentro.tscn) e a prova [SalaGuanabaraJr](../game/cenas/poc/SalaGuanabaraJr.tscn). Não foram encontradas outras malhas em OBJ, FBX, glTF textual, BLEND, DAE, STL, MESH ou RES dentro de `game/`, excluindo o cache `.godot`.

O modelo de computador não traz automaticamente desktop, identidade, rede ou persistência. Esses comportamentos devem ser conectados à camada documentada em [Computadores e web](COMPUTADORES_E_WEB.md), com escopo próprio para cada estação do telecentro.

## 4. Lacunas e condições de reaproveitamento

| Frente | Situação constatada |
|---|---|
| **Arquitetura da sede** | As sete imagens de `NAHM/` orientaram a planta e a primeira montagem procedural: pavilhão térreo, galeria, arcos, janelas e cobertura. Cem instâncias do acervo ocupam os ambientes. A representação é a primeira versão do cenário. |
| **Identidade institucional** | Placas e mural identificam o telecentro e as cooperações. O símbolo próprio `empresa_publica.svg` aparece na sede e nos três sistemas do navegador; a procedência está em `game/assets/identidade/LICENCAS.md`. Materiais e padrões próprios seguem a referência NAHM. |
| **Peças para práticas de rede** | Rack completo, roteador, AP, cabos enrolados e ferramentas já existem. Para práticas de conexão física mais detalhadas, faltam no catálogo peças independentes como tomadas RJ45, canaletas e equipamentos/conectores manipuláveis. Essa produção depende das dinâmicas escolhidas. |
| **Escala e acabamento** | Revisar mesas/cadeira fixa de `ia/sede/`; conferir assentos, tampos, passagem e alcance na montagem. Mouse e estante baixa já têm ressalvas no histórico do [pipeline](../pipeline.md). A prévia do laboratório mostra marcações muito discretas no quadro; avaliar sua leitura dentro da cena. |
| **Integração e desempenho** | Todos os GLBs estão abaixo de 10 mil triângulos por arquivo; o máximo é a samambaia com 9.480. Isso não garante 60 FPS: cadeiras azuis, plantas, telas e luzes se multiplicam na cena. O conjunto contém texturas de até 2048 px. Colisões, telas interativas e animações devem ser conferidas no novo ambiente. |

### Referência arquitetônica e visual: NAHM

**Orientação do usuário:** usar as imagens de `/home/eu/Documentos/manguinhos/NAHM/` como referência para arquitetura e identidade. As sete capturas foram examinadas neste levantamento; o documento [NAHM.md](../NAHM.md), seção 8, já registra os arquivos e seus elementos visuais.

A tradução abaixo registrou a **proposta de composição para o telecentro** e orienta a primeira implementação. As fotografias orientam linguagem e proporções relativas; não fornecem medidas suficientes para reconstrução exata.

| Captura (`Captura de tela_2026-10-17_…png`) | Elementos observados | Aplicação proposta e relação com o acervo |
|---|---|---|
| `18-45-14` — pavilhão térreo | Tijolo aparente, embasamento de pedra, telha cerâmica, caixilhos escuros com vidros coloridos e pequeno volume central com relógio. | Referência principal para a volumetria externa e a entrada do telecentro. Exige modelar a arquitetura; bebedouro, recepção, armários e demais objetos já podem ocupar o interior. A entrada deve permitir acesso sem depender de escadaria. |
| `18-45-41` — salão claro | Paredes e relevos claros, arcos sobre pares de colunas, janelas altas, madeira escura e luz quente do lustre. | Referência principal para o salão de acesso público: acomodar bancadas e PCs existentes entre vãos e apoios, com circulação e leitura das telas preservadas. Arcos, colunas e esquadrias próximas do jogador ainda precisam de peças próprias. |
| `01-35-24` e `18-45-55` — galerias | Arcos com contorno recortado, balaustradas, azulejos geométricos, mosaicos em azul/ocre/terracota e luminárias pendentes. | Orientar uma área de transição ou convivência e a linguagem gráfica das placas. Criar padrões próprios de piso e barrado; o `azulejo_barrado` do colégio é uma peça existente a comparar, sem presumir que reproduz a referência. |
| `18-45-32` e `18-46-05` — átrio e escada | Madeira escura, ferragens claras, luz âmbar, vitral e piso geométrico. | Selecionar materiais e detalhes para acolhimento e apoio. A escadaria monumental não é necessária para o telecentro: circulação acessível e clareza dos percursos orientam a adaptação. As luminárias ornamentais ainda não existem como peças do catálogo. |
| `18-45-22` — torre e cúpula | Corpo claro facetado, esquadrias escuras, cúpula verde e piso terracota. | Referência para a presença visual do campus ao fundo e para um possível símbolo próprio da Fundação Manguinhos. O castelo procedural existente serve de ponto de partida para o fundo; os detalhes próximos exigem modelagem adicional. |

O conjunto sugere terracota, creme, azul e ocre nos padrões, madeira escura, ferro escuro e verde de cobre como acento. Essa leitura visual deve conviver com os computadores usados, quadros de atividades, avisos de bolsas, oficinas e objetos cotidianos já disponíveis, dando presença ao trabalho comunitário dentro da arquitetura histórica.

Para a identificação, propor placas legíveis de **Telecentro · Fundação Manguinhos**, com a presença da **Empresa Pública** e das cooperações com o **Colégio Imperial** e a **UFGB**. Arcos e padrões geométricos podem orientar os desenhos institucionais próprios. As imagens fornecem referências visuais; os nomes e vínculos vêm da lore do jogo.

Na produção, usar geometria procedural para os vãos, arcos e colunas; padrões próprios em texturas repetíveis para mosaicos, azulejos e relevos finos; poucos pontos de luz para os lustres. Preservar as capturas externas como referência, sem incorporá-las como textura ou asset do jogo. O desempenho dessa composição precisa ser medido na cena, conforme o orçamento do projeto.

Não há animações embutidas nos GLBs inventariados. Animação de ventilador, LED, projeção e movimento de objetos já vistos no jogo são comportamentos montados por código. A existência de uma peça não prova que ela já seja interativa.

O [pipeline](../pipeline.md) e os relatórios de entrega registram a origem e ressalvas visuais. Algumas informações históricas foram superadas pelos arquivos atuais: por exemplo, a samambaia do laboratório já é idêntica à da gráfica, com 9.480 triângulos. O catálogo abaixo mede os arquivos atuais. A classificação para reaproveitamento combina essas medidas, leitura do código e inspeção das pranchas existentes; não houve inspeção renderizada individual dos 136 arquivos.

Procedência dos conjuntos: [IA geral](../game/assets/modelos/ia/LICENCAS.md), [móveis](../game/assets/modelos/ia/moveis/LICENCAS.md), [sede](../game/assets/modelos/ia/sede/LICENCAS.md), [laboratório](../game/assets/modelos/ia/laboratorio/LICENCAS.md), [oficinas](../game/assets/modelos/ia/laboratorio/chamados/LICENCAS.md), [gráfica](../game/assets/modelos/ia/grafica/LICENCAS.md), [colégio](../game/assets/modelos/ia/colegio/LICENCAS.md) e [quarto](../game/assets/modelos/ia/quarto/LICENCAS.md). Peças cariocas têm gerador próprio em [pecas_cariocas.py](../ferramentas/blender/pecas_cariocas.py). A licença das ferramentas de geração não transforma automaticamente todos os arquivos em CC0; manter a procedência de cada conjunto.

## 5. Prévias existentes

Estas pranchas ajudam a reconhecer o acervo. São imagens de entregas anteriores; o JSON registra os GLBs atuais. A samambaia da prancha do laboratório, em particular, antecede a substituição pela versão da gráfica.

![Peças do laboratório na mesma escala](../ferramentas/ia3d/previas/laboratorio/todas_pecas.jpg)

![Peças da gráfica na mesma escala](../ferramentas/ia3d/previas/grafica/todas_pecas.jpg)

## 6. Catálogo técnico completo

[INVENTARIO_3D.json](INVENTARIO_3D.json) contém um registro por arquivo: caminho, recurso Godot, dimensões, limites, centro da base, triângulos, superfícies, materiais, resolução das imagens, animações e hash. Não inclui transformações adicionais de `tscn`/C# nem malhas criadas em tempo de execução.

Para atualizar o JSON, a partir da raiz do repositório:

```sh
python3 ferramentas/ia3d/inventariar_3d.py
```

O script requer NumPy e Pillow, já usados pelos verificadores 3D. A tabela a seguir é o retrato de 18/10/2026; alterações futuras no acervo exigem atualizar também esta tabela e a avaliação acima.

### `carioca/` — 19 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [ar_condicionado_janela.glb](../game/assets/modelos/carioca/ar_condicionado_janela.glb) | 0,660 × 0,428 × 0,575 | 276 | Sem imagem |
| [armario_aco.glb](../game/assets/modelos/carioca/armario_aco.glb) | 0,900 × 1,980 × 0,470 | 168 | Sem imagem |
| [bebedouro_galao.glb](../game/assets/modelos/carioca/bebedouro_galao.glb) | 0,320 × 1,400 × 0,355 | 228 | Sem imagem |
| [caneca_amarela.glb](../game/assets/modelos/carioca/caneca_amarela.glb) | 0,121 × 0,095 × 0,080 | 248 | Sem imagem |
| [caneca_branca.glb](../game/assets/modelos/carioca/caneca_branca.glb) | 0,121 × 0,095 × 0,080 | 248 | Sem imagem |
| [caneca_flamengo.glb](../game/assets/modelos/carioca/caneca_flamengo.glb) | 0,121 × 0,095 × 0,080 | 248 | Sem imagem |
| [extintor.glb](../game/assets/modelos/carioca/extintor.glb) | 0,175 × 0,643 × 0,154 | 160 | Sem imagem |
| [filtro_linha.glb](../game/assets/modelos/carioca/filtro_linha.glb) | 0,720 × 0,090 × 0,060 | 72 | Sem imagem |
| [gabinete_bege.glb](../game/assets/modelos/carioca/gabinete_bege.glb) | 0,190 × 0,400 × 0,429 | 64 | Sem imagem |
| [gabinete_prata.glb](../game/assets/modelos/carioca/gabinete_prata.glb) | 0,190 × 0,400 × 0,429 | 64 | Sem imagem |
| [gabinete_preto.glb](../game/assets/modelos/carioca/gabinete_preto.glb) | 0,190 × 0,400 × 0,429 | 64 | Sem imagem |
| [garrafa_termica.glb](../game/assets/modelos/carioca/garrafa_termica.glb) | 0,340 × 0,340 × 0,220 | 300 | Sem imagem |
| [mochila.glb](../game/assets/modelos/carioca/mochila.glb) | 0,300 × 0,400 × 0,238 | 60 | Sem imagem |
| [nobreak.glb](../game/assets/modelos/carioca/nobreak.glb) | 0,140 × 0,200 × 0,310 | 52 | Sem imagem |
| [rack_parede.glb](../game/assets/modelos/carioca/rack_parede.glb) | 0,550 × 0,400 × 0,415 | 204 | Sem imagem |
| [relogio_parede.glb](../game/assets/modelos/carioca/relogio_parede.glb) | 0,320 × 0,320 × 0,052 | 320 | Sem imagem |
| [telefone_ip.glb](../game/assets/modelos/carioca/telefone_ip.glb) | 0,200 × 0,129 × 0,204 | 36 | Sem imagem |
| [ventilador_parede.glb](../game/assets/modelos/carioca/ventilador_parede.glb) | 0,448 × 0,448 × 0,390 | 1.244 | Sem imagem |
| [vista_urca.glb](../game/assets/modelos/carioca/vista_urca.glb) | 6000,000 × 790,000 × 6000,000 | 872 | Sem imagem |

### `ia/` — 16 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [cadeira_plastico.glb](../game/assets/modelos/ia/cadeira_plastico.glb) | 0,556 × 0,800 × 0,527 | 5.402 | 1024 × 1024 |
| [cadeira_plastico_estilizada.glb](../game/assets/modelos/ia/cadeira_plastico_estilizada.glb) | 0,556 × 0,800 × 0,527 | 5.402 | 1024 × 1024 |
| [caixa_som_festa.glb](../game/assets/modelos/ia/caixa_som_festa.glb) | 0,348 × 0,600 × 0,288 | 5.500 | 1024 × 1024 |
| [caixa_som_festa_estilizada.glb](../game/assets/modelos/ia/caixa_som_festa_estilizada.glb) | 0,348 × 0,600 × 0,288 | 5.500 | 1024 × 1024 |
| [carteira_formica.glb](../game/assets/modelos/ia/carteira_formica.glb) | 0,606 × 0,800 × 0,690 | 5.606 | 1024 × 1024 |
| [carteira_formica_estilizada.glb](../game/assets/modelos/ia/carteira_formica_estilizada.glb) | 0,606 × 0,800 × 0,690 | 5.606 | 1024 × 1024 |
| [espada_sao_jorge.glb](../game/assets/modelos/ia/espada_sao_jorge.glb) | 0,599 × 0,900 × 0,585 | 6.499 | 1024 × 1024 |
| [espada_sao_jorge_estilizada.glb](../game/assets/modelos/ia/espada_sao_jorge_estilizada.glb) | 0,599 × 0,900 × 0,585 | 6.499 | 1024 × 1024 |
| [gabinete_bege.glb](../game/assets/modelos/ia/gabinete_bege.glb) | 0,198 × 0,420 × 0,588 | 5.500 | 1024 × 1024 |
| [gabinete_bege_estilizada.glb](../game/assets/modelos/ia/gabinete_bege_estilizada.glb) | 0,198 × 0,420 × 0,588 | 5.500 | 1024 × 1024 |
| [mochila.glb](../game/assets/modelos/ia/mochila.glb) | 0,337 × 0,420 × 0,233 | 5.500 | 1024 × 1024 |
| [mochila_estilizada.glb](../game/assets/modelos/ia/mochila_estilizada.glb) | 0,337 × 0,420 × 0,233 | 5.500 | 1024 × 1024 |
| [quadro_verde.glb](../game/assets/modelos/ia/quadro_verde.glb) | 1,684 × 1,000 × 0,100 | 3.038 | 1024 × 1024 |
| [quadro_verde_estilizada.glb](../game/assets/modelos/ia/quadro_verde_estilizada.glb) | 1,684 × 1,000 × 0,100 | 3.038 | 1024 × 1024 |
| [ventilador_coluna.glb](../game/assets/modelos/ia/ventilador_coluna.glb) | 0,694 × 1,300 × 0,501 | 8.000 | 1024 × 1024 |
| [ventilador_coluna_estilizada.glb](../game/assets/modelos/ia/ventilador_coluna_estilizada.glb) | 0,694 × 1,300 × 0,501 | 8.000 | 1024 × 1024 |

### `ia/colegio/` — 7 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [armario_madeira_antigo.glb](../game/assets/modelos/ia/colegio/armario_madeira_antigo.glb) | 0,900 × 1,900 × 0,450 | 894 | 1024 × 1024 |
| [azulejo_barrado.glb](../game/assets/modelos/ia/colegio/azulejo_barrado.glb) | 1,200 × 0,600 × 0,010 | 14 | 1024 × 1024 |
| [cadeira_escolar.glb](../game/assets/modelos/ia/colegio/cadeira_escolar.glb) | 0,400 × 0,800 × 0,450 | 692 | 1024 × 1024 |
| [carteira_formica.glb](../game/assets/modelos/ia/colegio/carteira_formica.glb) | 0,600 × 0,760 × 0,450 | 888 | 1024 × 1024 |
| [mesa_professor_madeira.glb](../game/assets/modelos/ia/colegio/mesa_professor_madeira.glb) | 1,200 × 0,760 × 0,600 | 632 | 1024 × 1024 |
| [quadro_verde.glb](../game/assets/modelos/ia/colegio/quadro_verde.glb) | 2,400 × 1,200 × 0,080 | 454 | 2048 × 2048 |
| [ventilador_teto.glb](../game/assets/modelos/ia/colegio/ventilador_teto.glb) | 1,050 × 0,450 × 1,050 | 584 | 1024 × 1024 |

### `ia/grafica/` — 10 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [balcao_atendimento.glb](../game/assets/modelos/ia/grafica/balcao_atendimento.glb) | 1,600 × 1,050 × 0,600 | 808 | 1024 × 1024 |
| [cadeira_balcao.glb](../game/assets/modelos/ia/grafica/cadeira_balcao.glb) | 0,400 × 0,750 × 0,400 | 4.850 | 1024 × 1024 |
| [cartaz_precos.glb](../game/assets/modelos/ia/grafica/cartaz_precos.glb) | 0,420 × 0,600 × 0,002 | 14 | 1024 × 1024 |
| [encadernadora_espiral.glb](../game/assets/modelos/ia/grafica/encadernadora_espiral.glb) | 0,420 × 0,150 × 0,350 | 1.456 | 1024 × 1024 |
| [estante_resmas.glb](../game/assets/modelos/ia/grafica/estante_resmas.glb) | 0,900 × 1,800 × 0,400 | 3.130 | 1024 × 1024 |
| [guilhotina_papel.glb](../game/assets/modelos/ia/grafica/guilhotina_papel.glb) | 0,450 × 0,200 × 0,400 | 494 | 1024 × 1024 |
| [impressora_multifuncional.glb](../game/assets/modelos/ia/grafica/impressora_multifuncional.glb) | 0,550 × 0,600 × 0,550 | 1.690 | 1024 × 1024 |
| [maquininha_cartao.glb](../game/assets/modelos/ia/grafica/maquininha_cartao.glb) | 0,080 × 0,040 × 0,170 | 850 | 1024 × 1024 |
| [plastificadora.glb](../game/assets/modelos/ia/grafica/plastificadora.glb) | 0,400 × 0,100 × 0,150 | 636 | 1024 × 1024 |
| [samambaia_vaso.glb](../game/assets/modelos/ia/grafica/samambaia_vaso.glb) | 0,400 × 0,350 × 0,400 | 9.480 | 1024 × 1024 |

### `ia/laboratorio/` — 8 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [bancada_laboratorio.glb](../game/assets/modelos/ia/laboratorio/bancada_laboratorio.glb) | 2,400 × 0,750 × 0,700 | 2.406 | 2048 × 2048 |
| [cadeira_polipropileno_azul.glb](../game/assets/modelos/ia/laboratorio/cadeira_polipropileno_azul.glb) | 0,450 × 0,800 × 0,500 | 8.800 | 1024 × 1024 |
| [estabilizador.glb](../game/assets/modelos/ia/laboratorio/estabilizador.glb) | 0,250 × 0,100 × 0,180 | 1.550 | 1024 × 1024 |
| [gabinete_preto_antigo.glb](../game/assets/modelos/ia/laboratorio/gabinete_preto_antigo.glb) | 0,180 × 0,400 × 0,420 | 2.246 | 1024 × 1024 |
| [monitor_lcd_17.glb](../game/assets/modelos/ia/laboratorio/monitor_lcd_17.glb) | 0,380 × 0,380 × 0,180 | 804 | 1024 × 1024 |
| [quadro_branco.glb](../game/assets/modelos/ia/laboratorio/quadro_branco.glb) | 1,200 × 0,900 × 0,060 | 742 | 1024 × 1024 |
| [quadro_branco_apagado.glb](../game/assets/modelos/ia/laboratorio/quadro_branco_apagado.glb) | 1,200 × 0,900 × 0,060 | 742 | 1024 × 1024 |
| [samambaia_vaso.glb](../game/assets/modelos/ia/laboratorio/samambaia_vaso.glb) | 0,400 × 0,350 × 0,400 | 9.480 | 1024 × 1024 |

### `ia/laboratorio/chamados/` — 8 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [caixa_cabo_rede.glb](../game/assets/modelos/ia/laboratorio/chamados/caixa_cabo_rede.glb) | 0,360 × 0,360 × 0,200 | 1.350 | 1024 × 1024 |
| [caixa_ferramentas.glb](../game/assets/modelos/ia/laboratorio/chamados/caixa_ferramentas.glb) | 0,400 × 0,180 × 0,200 | 1.118 | 1024 × 1024 |
| [hd_sata_avulso.glb](../game/assets/modelos/ia/laboratorio/chamados/hd_sata_avulso.glb) | 0,100 × 0,026 × 0,147 | 954 | 1024 × 1024 |
| [kit_crimpagem.glb](../game/assets/modelos/ia/laboratorio/chamados/kit_crimpagem.glb) | 0,300 × 0,050 × 0,200 | 1.880 | 1024 × 1024 |
| [patch_cord_enrolado.glb](../game/assets/modelos/ia/laboratorio/chamados/patch_cord_enrolado.glb) | 0,250 × 0,050 × 0,250 | 1.878 | 1024 × 1024 |
| [ponto_acesso_teto.glb](../game/assets/modelos/ia/laboratorio/chamados/ponto_acesso_teto.glb) | 0,200 × 0,040 × 0,200 | 1.882 | 1024 × 1024 |
| [projetor_teto.glb](../game/assets/modelos/ia/laboratorio/chamados/projetor_teto.glb) | 0,320 × 0,450 × 0,260 | 2.304 | 1024 × 1024 |
| [tela_projecao.glb](../game/assets/modelos/ia/laboratorio/chamados/tela_projecao.glb) | 1,800 × 1,400 × 0,080 | 1.002 | 2048 × 2048 |

### `ia/moveis/` — 11 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [caixa_papelao.glb](../game/assets/modelos/ia/moveis/caixa_papelao.glb) | 0,216 × 0,279 × 0,216 | 1.708 | 1024 × 1024; 256 × 256 |
| [cama_solteiro.glb](../game/assets/modelos/ia/moveis/cama_solteiro.glb) | 0,920 × 0,550 × 1,950 | 3.328 | 2048 × 2048; 2048 × 2048; 1024 × 1024; 512 × 512 |
| [cama_solteiro_trellis.glb](../game/assets/modelos/ia/moveis/cama_solteiro_trellis.glb) | 0,920 × 0,550 × 1,950 | 9.000 | 2048 × 2048 |
| [cama_solteiro_trellis_estilizada.glb](../game/assets/modelos/ia/moveis/cama_solteiro_trellis_estilizada.glb) | 0,920 × 0,550 × 1,950 | 9.000 | 2048 × 2048 |
| [estante_baixa.glb](../game/assets/modelos/ia/moveis/estante_baixa.glb) | 0,500 × 0,620 × 0,340 | 232 | 2048 × 2048 |
| [livros_estante.glb](../game/assets/modelos/ia/moveis/livros_estante.glb) | 0,256 × 0,177 × 0,161 | 1.440 | 1024 × 1024; 256 × 256 |
| [mesa_mdf.glb](../game/assets/modelos/ia/moveis/mesa_mdf.glb) | 1,500 × 0,760 × 0,660 | 364 | 2048 × 2048 |
| [monitor_lcd.glb](../game/assets/modelos/ia/moveis/monitor_lcd.glb) | 0,561 × 0,421 × 0,148 | 770 | 1024 × 1024; 512 × 512 |
| [mouse.glb](../game/assets/modelos/ia/moveis/mouse.glb) | 0,060 × 0,029 × 0,101 | 542 | 1024 × 1024; 512 × 512 |
| [notebook_servidor.glb](../game/assets/modelos/ia/moveis/notebook_servidor.glb) | 0,330 × 0,199 × 0,298 | 558 | 1024 × 1024; 1024 × 596; 1024 × 1024; 512 × 512 |
| [teclado.glb](../game/assets/modelos/ia/moveis/teclado.glb) | 0,440 × 0,022 × 0,150 | 1.292 | 1024 × 1024; 512 × 512 |

### `ia/quarto/` — 17 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [bandeira_clube.glb](../game/assets/modelos/ia/quarto/bandeira_clube.glb) | 1,070 × 0,750 × 0,050 | 2.064 | 2048 × 1436 |
| [chinelo_dedo.glb](../game/assets/modelos/ia/quarto/chinelo_dedo.glb) | 0,260 × 0,035 × 0,199 | 5.500 | 1024 × 1024 |
| [chinelo_dedo_estilizada.glb](../game/assets/modelos/ia/quarto/chinelo_dedo_estilizada.glb) | 0,260 × 0,035 × 0,199 | 5.500 | 1024 × 1024 |
| [jiboia_vaso.glb](../game/assets/modelos/ia/quarto/jiboia_vaso.glb) | 0,397 × 0,400 × 0,391 | 5.494 | 1024 × 1024 |
| [jiboia_vaso_estilizada.glb](../game/assets/modelos/ia/quarto/jiboia_vaso_estilizada.glb) | 0,397 × 0,400 × 0,391 | 5.494 | 1024 × 1024 |
| [luminaria_articulada.glb](../game/assets/modelos/ia/quarto/luminaria_articulada.glb) | 0,197 × 0,450 × 0,289 | 5.500 | 1024 × 1024 |
| [luminaria_articulada_estilizada.glb](../game/assets/modelos/ia/quarto/luminaria_articulada_estilizada.glb) | 0,197 × 0,450 × 0,289 | 5.500 | 1024 × 1024 |
| [mapa_estado_rj.glb](../game/assets/modelos/ia/quarto/mapa_estado_rj.glb) | 0,700 × 0,500 × 0,028 | 62 | 2048 × 1462 |
| [pilha_apostilas.glb](../game/assets/modelos/ia/quarto/pilha_apostilas.glb) | 0,300 × 0,180 × 0,231 | 5.500 | 1024 × 1024 |
| [pilha_apostilas_estilizada.glb](../game/assets/modelos/ia/quarto/pilha_apostilas_estilizada.glb) | 0,300 × 0,180 × 0,231 | 5.500 | 1024 × 1024 |
| [poster_banda_punk.glb](../game/assets/modelos/ia/quarto/poster_banda_punk.glb) | 0,420 × 0,600 × 0,010 | 228 | 1434 × 2048 |
| [poster_banda_reggae.glb](../game/assets/modelos/ia/quarto/poster_banda_reggae.glb) | 0,420 × 0,600 × 0,010 | 228 | 1434 × 2048 |
| [quadro_modernista.glb](../game/assets/modelos/ia/quarto/quadro_modernista.glb) | 0,600 × 0,500 × 0,028 | 62 | 2048 × 1728 |
| [roteador_domestico.glb](../game/assets/modelos/ia/quarto/roteador_domestico.glb) | 0,220 × 0,158 × 0,092 | 5.828 | 1024 × 1024 |
| [roteador_domestico_estilizada.glb](../game/assets/modelos/ia/quarto/roteador_domestico_estilizada.glb) | 0,220 × 0,158 × 0,092 | 5.828 | 1024 × 1024 |
| [ventilador_mesa.glb](../game/assets/modelos/ia/quarto/ventilador_mesa.glb) | 0,328 × 0,454 × 0,240 | 3.536 | Sem imagem |
| [ventilador_mesa_estilizada.glb](../game/assets/modelos/ia/quarto/ventilador_mesa_estilizada.glb) | 0,328 × 0,454 × 0,240 | 3.536 | Sem imagem |

### `ia/sede/` — 15 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [cabideiro.glb](../game/assets/modelos/ia/sede/cabideiro.glb) | 0,477 × 1,347 × 0,477 | 7.000 | 1024 × 1024 |
| [cabideiro_estilizada.glb](../game/assets/modelos/ia/sede/cabideiro_estilizada.glb) | 0,477 × 1,347 × 0,477 | 7.000 | 1024 × 1024 |
| [cacto_pequeno.glb](../game/assets/modelos/ia/sede/cacto_pequeno.glb) | 0,166 × 0,245 × 0,166 | 5.500 | 1024 × 1024 |
| [cacto_pequeno_estilizada.glb](../game/assets/modelos/ia/sede/cacto_pequeno_estilizada.glb) | 0,166 × 0,245 × 0,166 | 5.500 | 1024 × 1024 |
| [cadeira_fixa.glb](../game/assets/modelos/ia/sede/cadeira_fixa.glb) | 0,350 × 0,822 × 0,350 | 808 | 1024 × 1024 |
| [cadeira_giratoria.glb](../game/assets/modelos/ia/sede/cadeira_giratoria.glb) | 0,586 × 1,063 × 0,550 | 1.792 | 1024 × 1024 |
| [caixa_papelao_aberta.glb](../game/assets/modelos/ia/sede/caixa_papelao_aberta.glb) | 0,586 × 0,443 × 0,335 | 4.836 | 1024 × 1024 |
| [caixinha_som_pc.glb](../game/assets/modelos/ia/sede/caixinha_som_pc.glb) | 0,259 × 0,521 × 0,233 | 1.216 | 1024 × 1024 |
| [estante_aco.glb](../game/assets/modelos/ia/sede/estante_aco.glb) | 0,700 × 1,540 × 0,438 | 1.300 | 2048 × 2048 |
| [frigobar.glb](../game/assets/modelos/ia/sede/frigobar.glb) | 0,753 × 1,050 × 0,511 | 724 | 2048 × 2048 |
| [lixeira_escritorio.glb](../game/assets/modelos/ia/sede/lixeira_escritorio.glb) | 0,208 × 0,428 × 0,234 | 714 | 1024 × 1024 |
| [mesa_escritorio.glb](../game/assets/modelos/ia/sede/mesa_escritorio.glb) | 1,285 × 0,673 × 0,687 | 1.096 | 2048 × 2048 |
| [mesa_reuniao.glb](../game/assets/modelos/ia/sede/mesa_reuniao.glb) | 1,473 × 0,572 × 0,783 | 628 | 2048 × 2048 |
| [suculenta_copo.glb](../game/assets/modelos/ia/sede/suculenta_copo.glb) | 0,166 × 0,245 × 0,166 | 5.500 | 1024 × 1024 |
| [suculenta_copo_estilizada.glb](../game/assets/modelos/ia/sede/suculenta_copo_estilizada.glb) | 0,166 × 0,245 × 0,166 | 5.500 | 1024 × 1024 |

### `kenney_furniture/` — 25 arquivos

| Arquivo | L × A × P (m) | Triângulos | Imagens (px) |
|---|---|---:|---|
| [bedSingle.glb](../game/assets/modelos/kenney_furniture/bedSingle.glb) | 0,571 × 0,375 × 1,125 | 214 | Sem imagem |
| [bookcaseClosedWide.glb](../game/assets/modelos/kenney_furniture/bookcaseClosedWide.glb) | 0,800 × 0,790 × 0,250 | 372 | Sem imagem |
| [bookcaseOpen.glb](../game/assets/modelos/kenney_furniture/bookcaseOpen.glb) | 0,400 × 0,880 × 0,250 | 320 | Sem imagem |
| [bookcaseOpenLow.glb](../game/assets/modelos/kenney_furniture/bookcaseOpenLow.glb) | 0,400 × 0,400 × 0,250 | 184 | Sem imagem |
| [books.glb](../game/assets/modelos/kenney_furniture/books.glb) | 0,150 × 0,104 × 0,095 | 62 | Sem imagem |
| [cardboardBoxClosed.glb](../game/assets/modelos/kenney_furniture/cardboardBoxClosed.glb) | 0,212 × 0,281 × 0,212 | 60 | Sem imagem |
| [cardboardBoxOpen.glb](../game/assets/modelos/kenney_furniture/cardboardBoxOpen.glb) | 0,372 × 0,281 × 0,212 | 60 | Sem imagem |
| [chair.glb](../game/assets/modelos/kenney_furniture/chair.glb) | 0,200 × 0,470 × 0,200 | 170 | Sem imagem |
| [chairDesk.glb](../game/assets/modelos/kenney_furniture/chairDesk.glb) | 0,335 × 0,608 × 0,314 | 588 | Sem imagem |
| [coatRackStanding.glb](../game/assets/modelos/kenney_furniture/coatRackStanding.glb) | 0,273 × 0,770 × 0,273 | 190 | Sem imagem |
| [computerKeyboard.glb](../game/assets/modelos/kenney_furniture/computerKeyboard.glb) | 0,282 × 0,028 × 0,118 | 32 | Sem imagem |
| [computerMouse.glb](../game/assets/modelos/kenney_furniture/computerMouse.glb) | 0,050 × 0,024 × 0,085 | 71 | Sem imagem |
| [computerScreen.glb](../game/assets/modelos/kenney_furniture/computerScreen.glb) | 0,393 × 0,294 × 0,104 | 72 | Sem imagem |
| [desk.glb](../game/assets/modelos/kenney_furniture/desk.glb) | 0,735 × 0,384 × 0,392 | 198 | Sem imagem |
| [kitchenFridgeSmall.glb](../game/assets/modelos/kenney_furniture/kitchenFridgeSmall.glb) | 0,430 × 0,600 × 0,292 | 152 | Sem imagem |
| [laptop.glb](../game/assets/modelos/kenney_furniture/laptop.glb) | 0,264 × 0,162 × 0,240 | 68 | Sem imagem |
| [plantSmall1.glb](../game/assets/modelos/kenney_furniture/plantSmall1.glb) | 0,095 × 0,140 × 0,095 | 102 | Sem imagem |
| [plantSmall2.glb](../game/assets/modelos/kenney_furniture/plantSmall2.glb) | 0,095 × 0,140 × 0,095 | 158 | Sem imagem |
| [pottedPlant.glb](../game/assets/modelos/kenney_furniture/pottedPlant.glb) | 0,212 × 0,654 × 0,241 | 60 | Sem imagem |
| [radio.glb](../game/assets/modelos/kenney_furniture/radio.glb) | 0,315 × 0,228 × 0,098 | 432 | Sem imagem |
| [rugRectangle.glb](../game/assets/modelos/kenney_furniture/rugRectangle.glb) | 1,570 × 0,010 × 0,920 | 28 | Sem imagem |
| [sideTableDrawers.glb](../game/assets/modelos/kenney_furniture/sideTableDrawers.glb) | 0,534 × 0,384 × 0,222 | 238 | Sem imagem |
| [speakerSmall.glb](../game/assets/modelos/kenney_furniture/speakerSmall.glb) | 0,148 × 0,298 × 0,133 | 220 | Sem imagem |
| [table.glb](../game/assets/modelos/kenney_furniture/table.glb) | 0,842 × 0,327 × 0,447 | 120 | Sem imagem |
| [trashcan.glb](../game/assets/modelos/kenney_furniture/trashcan.glb) | 0,208 × 0,428 × 0,234 | 68 | Sem imagem |

