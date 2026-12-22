# Manguinhos · M5.4.2 · Guia de Arte e Referências do Quarto

[Plano M5.4](../M5.4.md) · [Identidade visual](../../IDENTIDADE_VISUAL.md) · [Identidades institucionais](../../IDENTIDADES_INSTITUCIONAIS.md) · [Iluminação](../../ILUMINACAO.md) · [Planta do quarto](../../quarto/README.md) · [Escopo](../../ESCOPO.md) · [Lore](../../LORE.md)

**Estado em 21/12/2026** — Guia consolidado e seis estudos tridimensionais originais renderizados no Blender 5.3.1 (EEVEE, 1920 × 1080, AgX). **Nenhuma cena, malha, textura ou script de produção em `game/` foi alterado nesta etapa.** Os estudos representam intenção visual para orientar a M5.4.3–M5.4.6.

**Legenda de governança** — **[Decisão]** = orientação vigente do usuário; **[Observado]** = verificado no código, nas cenas ou nas capturas da M5.4.1; **[Proposta]** = direção artística a validar nas próximas etapas.

---

## 1. Diretrizes gerais e restrições

- **[Decisão]** Realismo estilizado brasileiro focado em interiores (padrão de densidade do *IT Specialist Simulator*, com referências cariocas de rotina, manutenção e reaproveitamento). Cenas externas completas ficam para fase posterior; aqui entram as vistas pelas janelas.
- **[Decisão]** Bairro de Manguinhos retratado com cuidado, sem caricatura nem estereótipo de violência. A tensão vem dos incidentes técnicos.
- **[Decisão]** Instituições fictícias: Colégio Imperial, Universidade Federal da Guanabara (UFGB), Guanabara Jr., Fundação Manguinhos (e Telecentro) e Empresa Pública de Infraestrutura e Sustentação Tecnológica.
- **[Decisão]** Recursos próprios ou CC0 (além de fontes OFL e assets gerados localmente com licença permissiva documentada em `game/assets/modelos/ia/*/LICENCAS.md`). Sem serviços pagos nesta etapa.
- **[Decisão]** Desempenho alvo: **60 FPS em 1920 × 1080 nativo na RX 580 2048SP (Athlon 240GE)**, Vulkan Forward+, **sem SDFGI**; luz pré-calculada apenas quando houver ganho comprovado.
- **[Observado]** Na referência M5.4.1 (`builds/M5.4/01-referencia/`), todos os cinco percursos ficaram acima de 130 FPS medianos (P95 entre 6,97 e 9,12 ms), mas a primeira abertura do MouriscoOS gerou picos entre 182 e 296 ms em gráfica, laboratório e telecentro (acompanhar na M5.4.8).

---

## 2. Matriz comparável dos cinco interiores

Valores HEX extraídos de `game/scripts/Paleta.cs`, `game/scripts/lugares/*.cs` e ajustados como **[Proposta]** onde indicado.

### 2.1 Paleta, hierarquia cromática e contraste

| Ambiente | Dominante (base) | Secundária / apoio | Acentos / pistas | Contraste fundo × tarefa |
|---|---|---|---|---|
| **Quarto** | Reboco gasto `#D9CBB0` **[Obs.]** → `#D2C5AE` **[Prop.]**; cerâmica `#B7A48C` | Tijolo cru `#B5653F` **[Obs.]** → `#9E5B3E` **[Prop.]**; madeira MDF `#A7845C` | Azul caixa d'água / Cat6 `#3E8FCB` / `#2D7BC2`; verde portão `#2F7D5B`; amarelo comércio `#F2C230`; fósforo `#8CF2A6` | **[Prop.]** Reduzir saturação da parede de tijolo para destacar monitor, cabo azul, etiquetas `.1`/`.100` e trava amarela da baia. |
| **Casa** | Reboco `#D8D0C1` / `#D8D5CB`; piso `#B8B3A9` **[Obs.]** | Madeira `#76563C` / `#8A6244`; cimento/alumínio `#8B8981` | Verde oliva `#637A55`; terracota `#B74332`; mostarda `#E7C657`; azul estação `#5AB4E6` **[Obs.]** | **[Prop.]** Diferenciar cozinha (clara/cerâmica fria) e sala (mais quente) para que garrafa térmica e objetos interativos não compitam com blocos neutros. |
| **Gráfica** | Reboco amarelado `#E4DCC4` / `#C9B98E`; piso `#BDB6A8` **[Obs.]** | Balcão madeira escura `#6B4A3A`; metal `#9A9A96` | Amarelo comércio `#F2C230`; azul serviço `#2B5FA8` / `#1E3A8A`; laranja aviso `#F28C28`; verde pronta `#59D97A` | **[Prop.]** Balcão escuro e faixa azul direcionam o olhar, mas a frente/traseira do monitor precisa de contraste claro para mostrar o lado de operação. |
| **Laboratório** | Reboco `#E2DDD2`; barrado azulado `#9DB8C7` / `#5E87A3` **[Obs.]** | Bancada cinza `#8E9399`; piso claro `#CFC8BA` | Azul cadeira/identidade `#1C3FAA` / `#2E73B8`; verde quadro `#1F5E46`; amarelo aviso `#F2C230` / `#FFE873`; vermelho alerta `#C8262B` | **[Prop.]** Faixas numeradas de alto contraste nas pontas das bancadas quebram a repetição de monitores e gabinetes pretos (`#202020`–`#26282B`). |
| **Telecentro** | Parede clara `#F0EEE5` / `#DCDAD2`; piso estrelado (creme/azul/terracota) **[Obs.]** | Madeira `#A7845C`; esquadria escura `#243C3D` | Verde petróleo institucional `#235C59` / `#26574F`; cobre oxidado `#6FA58C`; creme `#F6F0DF`; azul estação `#5AB4E6` | **[Prop.]** O piso da galeria já conduz fortemente ao fundo; sinalização em petróleo/creme nos arcos e números nas mesas destacam a sala de postos à esquerda. |

### 2.2 Escala em metros, densidade, repouso visual e circulação

| Ambiente | Dimensões de referência **[Obs.]** | Densidade e mobiliário | Áreas de repouso visual **[Prop.]** | Passagens livres mínimas **[Prop.]** |
|---|---|---|---|---|
| **Quarto** | 4,00 × 3,40 m (livre 3,80 × 3,20 m), pé-direito 2,60 m; porta 0,80 × 2,10 m; mesa 1,50 × 0,66 × 0,76 m; cama 0,92 × 1,95 m | Alta na bancada/estante (estudo + homelab + manutenção) e leve no centro/cama | Parede direita creme (acima dos pôsteres), faixa superior do teto e piso central | ≥ 0,80 m no vão da porta; corredor central livre (raio ≥ 0,65 m em `planta.json`) |
| **Casa** | 9,40 × 6,80 m, pé-direito 2,60 m; porta do quarto 0,80 × 2,05 m **[Obs.]** | Baixa-média (corredor, cozinha com geladeira/fogão/mesa, serviço) | Paredes do corredor com apenas 1 pista visual de setor e rodapé contínuo | ≥ 0,90 m no corredor e em volta da mesa da copa; volume livre acima da garrafa de café |
| **Gráfica** | 5,00 × 4,50 m (`x ∈ [-2,5; 2,5]`, `z ∈ [-2,25; 2,25]`), pé-direito 3,00 m; porta de enrolar 3,20 × 2,60 m **[Obs.]** | Média-alta (balcão, bancada de acabamento, estante de resmas, multifuncional, bebedouro) | Faixa central da parede de fundo sob o letreiro azul e piso livre de acesso à impressora | ≥ 0,95 m entre balcão e bancada lateral e no corredor até a multifuncional |
| **Laboratório** | 6,40 × 8,40 m (`x ∈ [-3,2; 3,2]`, `z ∈ [-4,2; 4,2]`), pé-direito 3,40 m; 3 janelas 1,20 × 2,00 m **[Obs.]** | Alta e modular (3 fileiras × 3 PCs, mesa do professor, quadro, projetor) | Teto branco, faixa superior acima do barrado azul e parede entre janelas | ≥ 1,10 m entre fileiras e ≥ 1,00 m na entrada (fora da sombra da parede lateral) |
| **Telecentro** | ~18 × 12 m (origem planta `(9, 6)`), arcos em galeria central com salas laterais **[Obs.]** | Média por sala, repetitiva nos postos públicos; baixa na galeria | Paredes lisas da galeria e teto entre luminárias, valorizando o piso hidráulico | ≥ 1,60 m na galeria central e ≥ 1,00 m nos acessos pelas arcadas |

### 2.3 Materiais, rugosidade, fabricação e desgaste

| Ambiente | Materiais principais | Rugosidade-alvo **[Prop.]** | Detalhes de fabricação **[Prop.]** | Desgaste coerente com o uso **[Prop.]** |
|---|---|---|---|---|
| **Quarto** | Tijolo aparente, reboco, cerâmica 40×40, MDF, ABS bege, aço pintado, vidro temperado, feltro, borracha ESD | Tijolo `0.80–0.96`; reboco `0.90–0.95`; cerâmica `0.44–0.58` (rejunte `0.88`); ABS `0.50`; aço `0.38–0.44` (`metallic 0.45–0.80`); vidro `0.10` | Chanfros no gabinete, aletas frontais, USB/P2, parafusos recartilhados, rodapé, canaleta PVC, abraçadeiras, caneca oca | Leve amarelamento do ABS frontal, marcas discretas junto ao teclado/mouse e borda da mesa; sem sujeira pesada |
| **Casa** | Reboco fosco, cerâmica cinza, madeira verniz, esmalte branco (geladeira/fogão), plástico térmico | Reboco `0.90`; cerâmica `0.50–0.65`; madeira `0.62`; esmalte `0.28–0.38` | Puxadores, frisos de porta, rejunte variado, botijão/capa de crochê, louças e utensílios moldados | Atrito suave em batentes, puxadores e tampo da mesa; aparência cuidada de residência familiar |
| **Gráfica** | Tinta lavável dois tons, piso liso, fórmica/MDF escuro no balcão, aço pintado, papel sulfite, plástico cinza | Parede `0.85`; piso `0.60`; fórmica `0.45`; papel `0.92`; aço `0.40` | Etiquetas de preço/Pix, bandejas de papel, abraçadeiras nos cabos de rede, caixa de resmas com impressão nítida | Borda de balcão com leve polimento pelo uso, folhas empilhadas organizadas (sem lixo espalhado aleatório) |
| **Laboratório** | Reboco, esmalte sintético no barrado, cerâmica clara, fórmica cinza, aço tubular, plástico azul injetado, alumínio | Parede `0.88`; barrado `0.52`; fórmica `0.48`; plástico cadeira `0.42`; aço `0.38` | Plaquinhas de patrimônio, etiquetas numéricas nos gabinetes/monitores, esquadrias e ferrolhos das janelas | Pequenos riscos em pés de cadeira e bordas das bancadas; lousa com marcas sutis de apagador |
| **Telecentro** | Reboco claro, ladrilho hidráulico estampado, madeira laminada, aço pintado petróleo, vidro/alumínio | Parede `0.90`; ladrilho `0.52–0.62`; esquadria `0.42`; bancadas `0.48` | Arcos neomouriscos com frisos limpos, canaletas de piso/parede, totens/placas institucionais da Fundação Manguinhos | Manutenção comunitária visível: desgaste concentrado no eixo de passagem dos arcos e nos teclados públicos |

### 2.4 Sinalização, ponto focal, luz e aplicações

| Ambiente | Ponto focal ao entrar | Tratamento de luz (dia × noite) | Aplicação concreta **[Prop.]** | Escolha a evitar (e por quê) |
|---|---|---|---|---|
| **Quarto** | Bancada iluminada com monitor MouriscoOS, cadeira e gabinete piloto | **08h:** sol quente + sombra da grade verde + bounce frio da janela. **20h:** lâmpada quente moderada + foco da luminária + monitor frio + sódio pela grade | Quadro de cortiça com horário/IPs, etiquetas `.1`/`.100`, tapetes de zona e cabo Cat6 azul preso por abraçadeiras | **Evitar:** parede de tijolo supersaturada e papel solto flutuando — roubam atenção dos equipamentos e parecem provisórios |
| **Casa** | **[Prop.]** Enquadramento indicando a copa/cozinha a partir do corredor | **Dia:** claridade suave da abertura + luz ambiente equilibrada. **Noite:** luminárias de teto quentes distintas por cômodo | Placa/quadro discreto ou piso/iluminação guiando do corredor para a mesa do café e quadro elétrico | **Evitar:** objetos cúbicos genéricos sobre a mesa — competem com a animação da garrafa térmica (M5.4.1) |
| **Gráfica** | **[Prop.]** Balcão com passagem clara até o lado do atendente e impressora visível | **Dia/Noite:** 3 calhas fluorescentes frias/neutras planas (`#E8F0F0`) contrastando com o sol externo na rua (camada externa) | Faixa/seta discreta de acesso técnico, monitor posicionado com ângulo visível e fluxo papel → bandeja → saída | **Evitar:** manter o jogador olhando a traseira preta do monitor — quebra a leitura da tarefa e mascara o alvo |
| **Laboratório** | **[Prop.]** Bancada principal com numeração clara, quadro e janelas do Centro à esquerda | **Dia:** 6 calhas + claridade azulada das 3 janelas. **Noite:** calhas principais + brilho uniforme das telas | Placas `FILEIRA A/B/C` e etiquetas `PC-05` / `PC-07` legíveis sem mira, evitando a borda da parede na entrada | **Evitar:** fileiras idênticas sem numeração física — obrigam o jogador a varrer PC por PC com a mira |
| **Telecentro** | Galeria de arcos conduzindo à saída e placa lateral destacando a sala de postos | **Dia:** calhas neutras + luz natural pelas janelas/saída. **Noite:** destaque nos postos ativos e sinalização iluminada | Placa em verde petróleo/creme na face dos arcos (`POSTOS PÚBLICOS`, `OFICINAS`) e números fixos nas bancadas | **Evitar:** deixar só o eixo central iluminado e atrativo — o olho vai para o fundo e ignora os postos à esquerda |

---

## 3. Levantamento do quarto e divergências verificadas

### 3.1 Fontes consultadas no Godot AI MCP e no código

- **[Observado]** Godot AI MCP (`godot-ai`): sessão ativa `game@d67a18b82f128465`, projeto `Manguinhos` (`/home/eu/Documentos/GitHub/manguinhos/game/`), Godot `4.8-stable`, plugin/servidor `4.6.2`, `res://cenas/Quarto.tscn`, `readiness=ready`, `play_state=stopped`.
- **[Observado]** `Quarto.tscn` contém **31 nós** e apenas **9 instâncias GLB** (`Mesa`, `Monitor`, `Teclado`, `Mouse`, `Cama`, `Estante`, `Livros`, `CaixaPapelao`, `Servidor` + `TextoTela`). Não contém paredes, piso, teto, janela, luzes, câmera, cadeira, gabinete, roteador, ventilador, cabos nem quadros — **todos criados em execução** por `MontagemQuarto.cs`, `Quarto.cs`, `CaboRede.cs`, `Jogador.cs` e `TelaInicial.cs`.
- **[Observado]** Captura do editor enquadrando `/Quarto/Mesa,/Quarto/Monitor,/Quarto/Servidor,/Quarto/Estante` confirmou o conjunto flutuando sobre a grade (arquitetura gerada só em tempo de execução).
- **[Observado]** Menu **Quarto vivo** (`TelaInicial.cs`) capturado em execução com perfil descartável (`builds/M5.4/02-guia-arte/r1/godot/`): usa `CameraAbertura` separada em `(1.35, 1.65, 1.25)` m, FOV vertical `70°`, `LookAt(-0.40, 1.12, -1.40)`. O painel esquerdo (`margin_left=64`, largura `432` no canvas base) ocupa **4,7% → 36,3%** da largura em `1920×1080` (viewport efetivo `1367×720`) e **5,0% → 38,8%** em `1024×600` (viewport `1280×750`). O scrim escuro vai de **0% a 65%** da largura.

### 3.2 Divergências entre planta, cena salva, execução e auditoria

| Elemento | `docs/quarto/planta.json` | `Quarto.tscn` / execução real | Impacto / ação recomendada |
|---|---|---|---|
| **Monitor** | `(0.10, 0.76, -1.33)` | `(-0.15, 1.08, -1.50)` (`Modelo` local `y=-0.32`) | Deslocado −0,25 m em X e −0,17 m em Z. Atualizar planta na M5.4.6. |
| **Teclado / Mouse** | `(0.10, 0.76, -1.13)` / `(0.41, 0.76, -1.13)` | `(-0.15, 0.76, -1.17)` / `(0.22, 0.76, -1.13)` | Acompanham o monitor real. |
| **Cama** | `(1.45, 0.00, 0.45)` | `(1.53, 0.00, 0.62)` | Diferença de +0,08 m em X e +0,17 m em Z. |
| **Estante / Servidor / Caixa** | `(-1.65, 0, -1.45)` / caixa no piso `(-1.65, 0, -0.95)` | `(-1.40, 0, -1.50)` / `CaixaPapelao` dentro da estante `(0, 0.02, 0)` | Divergência espacial de +0,25 m em X. |
| **Gabinete** | `carioca/gabinete_bege.glb` (`0.19×0.40×0.429 m`) | Procedural em `MontagemQuarto.cs` `(0.62, 0.97, -1.38)` (`0.20×0.42×0.42 m`) | GLB tem contagem `0` em `inventario.csv`; substituir casca na M5.4.3 mantendo pivôs. |
| **Cadeira** | `ia/cadeira_plastico.glb` | Procedural em `MontagemQuarto.cs` `(-0.10, 0, -0.72)`, `rotY=8°` | Avaliar troca por modelo chanfrado na M5.4.3. |
| **Caneca e caderno** | Ausentes | Cilindro amarelo 8 lados `(0.36, 0.8075, -1.12)` e caderno `(-0.58, 0.766, -1.20)` | Caneca provisória substituída por peça oca no estudo M5.4.2. |
| **Cabo de rede azul** | Ausente | Criado em runtime por `CaboRede.cs` com sobra enrolada no piso | No estudo M5.4.2, guiado pela parede atrás da estante com abraçadeiras. |
| **Câmera `entrada`** | Porta física em `(-1.00, 0..2.10, +1.70)` | `cameras.csv` (M5.4.1) usa `(0.30, 1.60, 0.70)`, `rot=(0,0,0)` (spawn do jogador) | Não coincide com o vão físico da porta; estudo inclui `controle-porta-08h.png` separado. |
| **Inventário M5.4.1** | — | 171 GLBs: 145 conferem, 25 de `rua_manguinhos` fora do catálogo, `fogao` da casa com hash diferente | Preservar `builds/M5.4/01-referencia/` intacto; investigar `fogao` na M5.4.7. |
| **HUD em `1200-*-jogo.png`** | — | Relógio permanece `08:00` nas capturas noturnas da M5.4.1 | Comportamento intencional da auditoria (apenas a luz varia, mantendo o mesmo estado de jogo). |

---

## 4. Seis estudos visuais originais do quarto (1920 × 1080)

Todos renderizados localmente no **Blender 5.3.1 / EEVEE** (cena separada `M542_Estudo_Quarto`, preservando `Scene` original com `Cube`, `Light` e `Camera`), **AgX**, `Medium High Contrast`, 64 amostras TAA, `use_raytracing=True`, `use_fast_gi=True` (3 bounces). Conversão própria de eixos: **`Blender(x, y, z) = Godot(x, -z, y)`** (`det = +1`), ordem intrínseca Godot `R = Ry * Rx * Rz` e FOV vertical `70°` (`sensor_fit = VERTICAL`, `sensor_height = 24 mm`, `lens = 17.1378 mm`).

### 4.1 Entrada — Da posição de chegada (`08h` e `20h`)

![Estudo entrada 08h](entrada-08h.png)
![Estudo entrada 20h](entrada-20h.png)

- **Câmera (`Cam_Entrada`):** Godot `(0.30, 1.60, 0.70)` → alvo `(0.04, 1.14, -1.33)` (inclinação aproximada **−12,5°** em relação à M5.4.1 `0°`). Controle da porta física salvo em `builds/M5.4/02-guia-arte/r1/renders/controle-porta-08h.png` (`(-0.98, 1.56, 1.44)` → `(0.06, 1.08, -1.25)`).
- **Pergunta visual:** *A cadeira e a bancada orientam a chegada?* — Sim: faixa fina de teto no topo, cadeira inteira à vista, janela gradeada à esquerda e conjunto rede → estudo → gabinete em leitura contínua.
- **Fontes de luz:** **08h:** sol `#FFE4BC` pela grade verde projetando sombras diagonais na parede, bancada e parede direita + fill frio `#BFE0F5` da janela. **20h:** lâmpada de teto `#FFD29B` moderada + luminária `#FFE2B8` focada no caderno/teclado + área fria do monitor `#AED8FF` + sódio `#F29A3A` suave pela grade externa.
- **Materiais / mudanças:** Tijolo dessaturado (`#9E5B3E` / `#874A33`), rodapé cerâmico `0,08 m`, quadro de cortiça com moldura (substituindo folha solta), canaleta PVC vertical/horizontal e cadeira com friso de encosto.
- **Zonas livres:** Corredor central entre a porta e a cadeira, piso à direita até a cama e vão frontal da bancada.

### 4.2 Posto — Da cadeira (`08h` e `20h`)

![Estudo posto 08h](posto-08h.png)
![Estudo posto 20h](posto-20h.png)

- **Câmera (`Cam_Posto`):** pose exata da M5.4.1 — Godot `(-0.28, 1.37, -0.05)`, `rot=(-14.470347°, -5.500411°, 0°)`, FOV vertical `70°`.
- **Pergunta visual:** *É possível separar estudo, servidor e rede sem depender da interface?* — Sim: três zonas distintas (rede/homelab à esquerda com etiquetas `.1`/`.100`, estudo ao centro sobre feltro grafite, manutenção à direita sobre tapete ESD azul).
- **Fontes de luz:** **08h:** sol atravessa o tampo da esquerda para a direita sem lavar o terminal. **20h:** cone quente da luminária destaca caderno e teclado; monitor e terminal do servidor emitem luz própria legível; LEDs fósforo/azul identificam status de rede e serviço.
- **Materiais / mudanças:** Tapete de feltro `#263136`, base ventilada sob o notebook-servidor, etiquetas `ROTEADOR · 192.168.1.1`, `SERVIDOR · .100 · HTTP` e `ETH0 → PC`, cabo Cat6 azul guiado por abraçadeiras atrás da estante e energia preta separada.
- **Zonas livres:** Centro do tampo (teclado/mouse), superfície frontal do caderno e área livre de passagem entre estante e mesa.

### 4.3 Detalhe — Junto ao gabinete piloto (`08h` e `20h`)

![Estudo detalhe 08h](detalhe-08h.png)
![Estudo detalhe 20h](detalhe-20h.png)

- **Câmera (`Cam_Detalhe`):** pose exata da M5.4.1 — Godot `(0.32, 1.33, -0.67)`, `rot=(-30.728067°, -31.633757°, 0°)`, FOV vertical `70°`.
- **Pergunta visual:** *Botão, tampa e baia são reconhecíveis pela forma e pelo material?* — Sim, mesmo sem contorno amarelo da mira, tanto sob sol matinal quanto à noite.
- **Fontes de luz:** **08h:** rasante solar revela chanfros da moldura ABS, aletas de ventilação, trava amarela e brilho metálico do aço escovado. **20h:** lâmpada quente + reflexo frio do monitor modelam os mesmos volumes sem apagar os ícones ou o interior pela tampa de vidro.
- **Materiais / mudanças:** Gabinete piloto chanfrado (aço pintado `#B4B1A8`, ABS bege `#D2C8B2`, aço escovado `#8E9398`, metal escuro `#24282E`, vidro `#5B8088` com `alpha 0.22`), 8 aletas frontais, 2× USB + P2, botão circular esculpido com LEDs fósforo/âmbar, baia `SATA · DADOS` com trava amarela, 4 parafusos recartilhados, bandeja magnética, chave Phillips e caneca cerâmica oca com café.
- **Zonas livres:** Área imediatamente à frente da baia SATA (curso de extração `z=+0.22 → +0.382 m`), raio de abertura lateral da tampa (`-103°`) e borda livre ao redor da caneca.

### 4.4 Verificação matemática de projeção (Godot × Blender)

Comparação feita na câmera **Menu (`CameraAbertura` vs `Cam_Menu`)** em `builds/M5.4/02-guia-arte/r1/validacao_projecao.json`:

| Ponto fixo (Godot m) | Godot UV (1367×720) | Blender UV (1920×1080) | ΔV | Erro total frac. |
|---|---|---|---|---|
| `monitor_tela` `(-0.15, 0.9963, -1.4535)` | `(0.5284, 0.5312)` | `(0.5304, 0.5312)` | `0.0000` | `0.0019` |
| `mesa_centro_tampo` `(0.10, 0.76, -1.33)` | `(0.5483, 0.5993)` | `(0.5516, 0.5993)` | `0.0000` | `0.0033` |
| `gabinete_centro_frente` `(0.62, 0.97, -1.17)` | `(0.6090, 0.5777)` | `(0.6164, 0.5777)` | `0.0000` | `0.0074` |
| `roteador_centro` `(-1.40, 1.46, -1.56)` | `(0.4269, 0.4167)` | `(0.4219, 0.4167)` | `0.0000` | `0.0050` |
| `servidor_centro` `(-1.40, 0.74, -1.45)` | `(0.4215, 0.5512)` | `(0.4162, 0.5512)` | `0.0000` | `0.0053` |
| `cadeira_assento` `(-0.10, 0.44, -0.72)` | `(0.4821, 0.7166)` | `(0.4808, 0.7166)` | `0.0000` | `0.0012` |

*ΔV = 0,0000 em todos os pontos confirma conversão exata; o residual mínimo em U (`0.001–0.007`) decorre da diferença de razão de aspecto da janela Godot (`1367×720 = 1.899`) contra `1920×1080 (1.778)`.*

---

## 5. Prova do menu Quarto vivo (`1920 × 1080` e `1024 × 600`)

- **Arquivos locais:** `builds/M5.4/02-guia-arte/r1/menu/prova-menu-1920x1080.png` e `prova-menu-1024x600.png` (lado a lado com `godot/menu-*-jogo.png` reais).
- **[Observado]** A câmera do menu permanece distinta da câmera da entrada (`(1.35, 1.65, 1.25)` → `(-0.40, 1.12, -1.40)`). Em ambos os tamanhos, **bancada, cadeira, monitor MouriscoOS, gabinete piloto, quadro de cortiça e mapa** ficam completamente livres à direita (`x > 0.43`).
- **[Observado — ponto de atenção]** O gradiente escuro (`scrim`, 0 → 65% da largura em `TelaInicial.cs`) encobre quase totalmente a **janela com grade** e tangencia o **roteador/servidor** (`x ≈ 0.42`). Na M5.4.6, se quiser valorizar a janela no menu, avaliar encurtar o scrim para `0.30 → 0.50` sem perder contraste do letreiro `MANGUINHOS`.

---

## 6. Três prioridades do piloto como critérios observáveis (M5.4.6)

| Prioridade | Evidência atual (M5.4.1) | Mudança proposta (M5.4.2) | Vistas | O que preservar | Como verificar na M5.4.6 | Risco / custo RX 580 |
|---|---|---|---|---|---|---|
| **1. Entrada** | `0480-entrada-limpa.png`: parede e teto dominam; cadeira cortada na base; papel solto | Inclinação leve (`−12,5°` na pose de chegada ou revisão controlada), tijolo menos saturado, rodapé, quadro de cortiça | `entrada-08h/20h`, `prova-menu` | `CameraAbertura` do menu **Quarto vivo**, margem esquerda e circulação livre | Sem HUD, identificar cadeira, mesa e corredor; conferir menu em `1920×1080` e `1024×600` | **Baixo** — sem novas luzes nem SDFGI; rodapé/cortiça adicionam poucos triângulos |
| **2. Bancada** | `0480-posto-limpa.png`: equipamento de rede e servidor se confundem com estudo | Três zonas (feltro de estudo, ESD de manutenção, rede à esquerda), etiquetas `.1`/`.100`, base do servidor e cabo Cat6 azul preso com abraçadeiras | `posto-08h/20h`, `entrada-08h/20h` | Interação do cabo (`CaboRede.cs`), LEDs de rede/servidor e área livre de teclado/mouse | Com HUD oculto, apontar estudo vs manutenção vs servidor e traçar o caminho do cabo até o roteador (08h e 20h) | **Baixo-Médio** — texturas de etiqueta pequenas (≤ 512 px), cabo simples; manter 1 luz com sombra por cena |
| **3. Gabinete** | `0480-detalhe-limpa.png`: caixa lisa depende do contorno amarelo; caneca é cilindro de 8 lados | Gabinete piloto chanfrado com grade frontal, USB/P2, botão power esculpido, baia SATA amarela, vidro com parafusos, chave Phillips e caneca real | `detalhe-08h/20h`, `posto-08h/20h` | Alvos (`energia_pc`, `baia`, `gabinete`), abertura da tampa (`−103°`), curso SATA (`0.22→0.382 m`), rotação do cooler e colisões | Sem mira, distinguir botão, baia e tampa às 08h e 20h; operar ciclo completo de ligar/desligar/abrir/extrair no Godot | **Médio** — geometria próxima com chanfros moderados + normal maps para microdetalhes; validar chamadas e P95 ≤ 16,7 ms na RX 580 |

---

## 7. Fontes, autoria, licenças e reprodução

### 7.1 Recursos e licenças

- **Geometria e texturas novas da M5.4.2** (gabinete piloto, caneca, chave Phillips, quadro de cortiça, etiquetas, telas simuladas): autoria própria do projeto, sem ativos externos ou serviços pagos.
- **GLBs reaproveitados do projeto** (`mesa_mdf`, `monitor_lcd`, `teclado`, `mouse`, `cama_solteiro`, `estante_baixa`, `livros_estante`, `caixa_papelao`, `notebook_servidor`, `roteador_domestico`, `luminaria_articulada`, `jiboia_vaso`, `chinelo_dedo`, `pilha_apostilas`, `mapa_estado_rj`, `poster_banda_reggae`, `poster_banda_punk`, `bandeira_clube`, `quadro_modernista`): licenças registradas em `game/assets/modelos/ia/quarto/LICENCAS.md` e `moveis/LICENCAS.md` (Apache 2.0 / MIT / CC0 / IBGE livre com crédito).
- **Fontes:** `AdwaitaSans-Regular.ttf` e `AdwaitaMono-Regular.ttf` (SIL OFL 1.1, embarcadas em `game/fontes/`).

### 7.2 Arquivos versionados vs locais

- **No repositório (versionado):**
  - `docs/QOL/M5.4.2/GUIA_DE_ARTE.md` (este guia)
  - `docs/QOL/M5.4.2/{entrada,posto,detalhe}-{08h,20h}.png` (6 estudos limpos 1920 × 1080)
  - `ferramentas/blender/m542_estudo_quarto.py` (roteiro reproduzível com câmeras, materiais, luzes e parâmetros de render)
- **Apenas na máquina local (ignorado pelo Git):**
  - `builds/M5.4/02-guia-arte/r1/m542_estudo_quarto.blend` (fonte editável com cenas `Scene` e `M542_Estudo_Quarto`)
  - `builds/M5.4/02-guia-arte/r1/index.html` (galeria comparativa local)
  - `builds/M5.4/02-guia-arte/r1/comparacoes/` (6 pares lado a lado)
  - `builds/M5.4/02-guia-arte/r1/pranchas/` (3 pranchas manhã/noite anotadas)
  - `builds/M5.4/02-guia-arte/r1/menu/` (provas do menu em `1920×1080` e `1024×600`)
  - `builds/M5.4/02-guia-arte/r1/godot/` (capturas e JSONs do menu real em execução)
  - `builds/M5.4/02-guia-arte/r1/renders/` (9 renders brutos, incluindo `menu-08h/20h` e `controle-porta-08h`)
  - `builds/M5.4/02-guia-arte/r1/cameras_blender.json`, `validacao_projecao.json`, `mcp_registros.md` e `texturas/`

### 7.3 Como reproduzir

```bash
python3 ferramentas/blender/m542_estudo_quarto.py --apenas-texturas --saida builds/M5.4/02-guia-arte/r1
blender --background --python ferramentas/blender/m542_estudo_quarto.py -- --render --saida builds/M5.4/02-guia-arte/r1
```

---

## 8. Limitações conhecidas desta rodada

1. Os estudos foram renderizados no **Blender EEVEE** (Cycles não estava habilitado na instalação atual do Blender 5.3.1), com `use_raytracing` e `use_fast_gi`. **Um render do Blender não comprova desempenho nem fidelidade final no Godot Forward+ na RX 580.**
2. A captura local do menu `menu-1920x1080-jogo.png` saiu com `1920×1011` devido à moldura/área útil do gerenciador de janelas (mesmo fenômeno do `historico/` da M5.4.1). A prova `prova-menu-1920x1080.png` normaliza o lado real para `1920×1080` mantendo as frações exatas (`painel_esquerdo_frac`).
3. As cenas `Casa`, `Gráfica`, `Laboratório` e `Telecentro` foram fundamentadas em leitura de código e inspeção das capturas da M5.4.1, sem estudos 3D no Blender nesta etapa (escopo reservado à M5.4.7).
4. O gabinete piloto não foi exportado/testado em cópia isolada do Godot nesta rodada (pertence à **M5.4.3**). Os pivôs e dimensões foram preservados geometricamente (`0.20 × 0.42 × 0.42 m`, centro `(0.62, 0.97, -1.38)`).
5. `fogao` da casa (hash diferente em `inventario.csv`) e a exceção intermitente `Handle is not initialized` (M5.2.7) continuam abertos nas respectivas etapas.
