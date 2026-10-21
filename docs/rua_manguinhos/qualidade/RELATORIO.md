# Revisão independente E — Rua de Manguinhos

20/10/2026 · worktree `e-qualidade` · Godot 4.7.2 .NET, Forward+ Vulkan · VM com NVIDIA L40S.

**Parecer: a integração funciona e pode ser percorrida, mas ainda não atende ao acabamento comercial pedido.** Os bloqueadores visuais são repetição de fachadas e desgaste, transição abrupta do trecho detalhado para o fundo e colina do Castelo com linguagem de primitivas. Há divergências mensuráveis de envelopes, especialmente na árvore. Nenhum asset ou código de B/C/D foi corrigido. Este documento é um parecer de revisão, sem aprovação visual ou alteração das aprovações pendentes dos manifestos.

## Evidências e método

- [Oito capturas da cena padrão](capturas_padrao/), 1920×1080 reais, com agrupamento de instâncias ativado. [Folha da cena](folha_cena.png).
- [Oito capturas sem agrupamento e inspeção física](capturas/). As diferenças médias entre modos ficam abaixo de 0,07 nível de cor por canal de 8 bits; [comparação numérica](comparacao_agrupamento.json). A inspeção preserva os nós originais necessários ao verificador de D.
- Prévias recebidas, abertas em cinco folhas: [B1](folha_B_1.png), [B2](folha_B_2.png), [B3](folha_B_3.png), [C1](folha_C_1.png), [C2](folha_C_2.png). São prévias dos produtores, não novas renderizações E.
- [Verificador solicitado](prontidao.json), [saída de terminal](prontidao.log), [auditoria independente dos GLBs](auditoria_glbs.json), [medidas resumidas](auditoria_glbs.log), [inspeção no motor](inspecao_motor.json).
- [Recortes de pendências](folha_pendencias.png), sem retocar os renders; [contexto e hashes da integração](contexto.json), commit-base `57bcfe7c15812155b9d37d04c3e9814f636a06ff`.
- [Closes independentes E](extras/) e [folha dos closes](folha_extras.png): muro/portão a cerca de 1 m, vegetação, cadeiras, engradados, calçada, cabos, raiz e limite leste. [Contagem integral em runtime](extras/cena_runtime.json), sem alterar a cena de D.
- Documentação obrigatória lida: `CLAUDE.md`, `pipeline.md`, seções indicadas de `IDENTIDADE_VISUAL.md`, `REFERENCIAS_MANGUINHOS.md` e `docs/casa/README.md`. Sem rede, inferência IA ou alteração do contrato.

As medidas independentes aplicam a hierarquia completa dos nós. Os envelopes **visuais** excluem malhas `-colonly`/`-convcolonly`; o verificador genérico inclui colisões. Essa distinção explica a profundidade dos portões e pequenas diferenças no contêiner/engradados. Todos os desvios superiores a 5% são explicitados, inclusive nos alvos aproximados; isso não transforma automaticamente uma diferença de envelope em defeito visual.

## Auditoria técnica e proveniência

Há **22 GLBs finais**, todos legíveis, abaixo de 10.000 triângulos por arquivo, com raízes de escala 1 e centro da base na origem dentro da tolerância do verificador. Nenhum vértice visual com UV0 fora de [0,1] foi encontrado. Todos os materiais declaram `metallicFactor` e `roughnessFactor`. Nenhuma imagem excede 2048 px. As três casas usam 2048 com justificativa escrita nos manifestos/licenças; os demais mapas e os 18 PNGs dos seis conjuntos tileáveis têm 1024 px.

O verificador genérico retorna 0, mas seu limite padrão é 2048 e ele não confronta o inventário. O resultado não equivale a prontidão comercial. A auditoria E acrescenta medidas contra o contrato, contagem sem colisões, fatores PBR explícitos, intervalo de UV, normais e hashes.

O pavimento GLB usa atlas UV0 em [0,1]; D aplica coordenadas mundiais em metros ao asfalto no shader de integração. Isso não é prova de UVs métricas no GLB inteiro: a calçada continua no atlas e sua repetição é visível.

Não apareceu orientação global invertida nos testes de volume das malhas fechadas analisadas. Normais unitárias presentes. Um triângulo da folhagem tem normal média oposta ao winding; os cartões usam normais artificiais e material MASK de dupla face, portanto é **indício localizado, não prova de face virada**. Há triângulos de área quase nula no conjunto de bar (24), garrafas dos engradados (108), poste (16) e vaso (96), pelo limiar de dobro da área ≤1e−9 m². Sem artefato visual atribuído a eles nesta revisão. O teste de volume não garante orientação externa de todo componente de uma malha aberta ou composta.

Casas, portões e comércio mostram a fachada para a rua, coerentes com +Z local e os giros de 180° ao norte/0° ao sul. Luminárias apontam para a pista. A comparação das prévias frontais com as capturas/planta não revelou asset principal invertido. Objetos simétricos/folhagens não têm uma frente semântica que a imagem sozinha permita comprovar.

Colisões estão presentes nas casas, muros, pilares, portões, pavimentos, poste, árvore, mesa/cadeiras, contêiner e engradados. Caixa d'água, antena, ferros, varal, vaso e mato não trazem colisão; os pequenos acessórios/peças de laje não são obstáculos da faixa pública explorável. Não é ausência impeditiva neste recorte.

Os 22 arquivos têm entrada correspondente em `manifesto_B.json`/`manifesto_C.json` e cobertura em `LICENCAS_B.md`/`LICENCAS_C.md`. Método, justificativa, medidas, triângulos, materiais, mapas, seeds, tentativas, licença, tempo/VRAM e aprovações estão registrados. Os sete hashes disponíveis de C conferem com os GLBs auditados. B não fornece hash por asset; não era requisito do contrato.

A única inferência herdada identificada é a tentativa 1 da espada: FLUX seed **19102601**, TRELLIS seed **81000**, rejeitada e preservada. A tentativa 2 descrita é a substituição procedural com textura foliar derivada da referência FLUX; **não** é segunda inferência TRELLIS. Não há evidência de mais de duas tentativas TRELLIS por peça. Mais de duas revisões procedurais não violam esse limite. As licenças declaradas são CC0 próprio, FLUX.1-schnell/Apache 2.0 e TRELLIS/MIT. Não houve verificação externa de licenças nesta tarefa sem rede.

Não identifiquei marca, logotipo, inscrição IA ou nome de comércio real nas imagens examinadas. O letreiro vetorial é “Mercearia do Largo”, fictício. A documentação da planta ainda diz “Mercearia da Esquina”: divergência de documentação, não indício de uso de marca. Textos/números dos assets B são procedurais; a numeração fixa repetida conflita com a numeração dos lotes adicionada por D.

## Tabela por asset

✔ = verificações técnicas desta revisão atendidas; ⚠ = desvio/ressalva explícita; ✘ = requisito impeditivo descumprido. “Ressalva”/“reprovado” são pareceres E, **não aprovação visual**. Triângulos abaixo são visuais, sem colisão. Dimensões em L×A×P, metros.

| Asset | Técnico | Visual E | Tri | Motivo objetivo |
|---|---|---|---:|---|
| `rua_casa_a` | ✔ | ressalva | 3.508 | 6×6,3×7; silhueta e vãos legíveis. Dez cópias repetem janelas, ar-condicionado e número 128; tijolo e manchas idênticos. |
| `rua_casa_b` | ✔ | ressalva | 4.132 | 5×3,601×7; doze cópias repetem número 142, vãos e arranjo da platibanda. |
| `rua_casa_c_comercio` | ✔ | ressalva | 4.914 | 7×6,5×7; toldo/letreiro legíveis. Produtos são cilindros idênticos; enrolamento da porta pouco legível; 134 diverge do 25 do lote. |
| `rua_muro_modulo` | ✔ | reprovado | 3.896 | 2×1,9×0,2; mesmo recorte de reboco aparece 30 vezes. Contorno muito caro para módulo de 2 m. |
| `rua_muro_modulo_b` | ✔ | reprovado | 3.896 | 29 cópias; variação conserva o mesmo tipo de faixa ondulada e manchas em posições recorrentes. |
| `rua_muro_pilar` | ✔ | ressalva | 88 | 0,3×2,05×0,3; manchas iguais nos pilares do close e ao longo da rua denunciam repetição. |
| `rua_portao_social` | ⚠ | ressalva | 868 | Envelope com colisão 1,002×2,1×0,125; visual P=0,095 (−20,8% do nominal 0,12). Barras separadas e maçaneta legível no close recebido. |
| `rua_portao_garagem` | ⚠ | ressalva | 2.624 | Colisão P=0,12, visual P=0,11 (−8,3%); pintura e ferrugem repetidas nas cinco instâncias. |
| `rua_pavimento_trecho` | ✔ | ressalva | 866 | 8×0,15×9,6, perfil correto; remendos/tampas repetem em ritmo de 8 m. |
| `rua_pavimento_trecho_b` | ✔ | ressalva | 1.022 | Perfil correto, boca de lobo legível; segunda variação ainda deixa padrão periódico. |
| `rua_poste` | ⚠ | ressalva | 994 | 0,9×9,5×1,8; fixações documentadas e usadas por D; 16 triângulos quase nulos. Concreto parece marmorizado no fuste próximo. |
| `rua_caixa_dagua` | ✔ | ressalva | 1.016 | 1,5×1,12×1,5, desvio de altura +1,8%; tampa/base legíveis. Dezessete cópias azuis iguais. |
| `rua_laje_ferros` | ✔ | ressalva | 424 | 0,970×1×0,165; inventário permite variável, porém diferente da reserva A de 0,35×1,2×0,35. Apoios reais passaram. |
| `rua_laje_varal` | ✔ | ressalva | 372 | 2,536×1,75×0,76; variável; excede largura/altura da reserva A em 5,7%/9,4%. Mesmos três panos retangulares se repetem. |
| `rua_laje_antena` | ✔ | ressalva | 206 | 1,4×1,65×1,2; sem alvo fixo; silhueta reconhecível e apoio verificado nas instâncias de laje. |
| `rua_arvore_calcada` | ✘ | reprovado | 7.084 | 5,879×4,682×5,353 contra 4,5×6,5×4,5: +30,6%/−28%/+19%. Copa baixa e achatada; ultrapassa a reserva da planta. |
| `rua_vaso_espada` | ⚠ | ressalva | 1.708 | 0,361×0,893×0,353: largura/profundidade −19,8%/−21,6%. Folhas legíveis; sais muito uniformes na faixa inferior; 96 triângulos quase nulos. |
| `rua_touceira_mato` | ⚠ | ressalva | 620 | 0,674×0,233×0,644: +12,4%/−33,3%/+7,4%. Redução de altura é documentada na rodada 2, mas diverge do contrato fixado. |
| `rua_touceira_mato_b` | ⚠ | ressalva | 620 | 0,549×0,235×0,674: −8,5%/−32,9%/+12,3%. Mesma ressalva de envelope. |
| `rua_conteiner_lixo` | ✔ | ressalva | 1.844 | 0,599×1,066×0,742, dentro de 5%; tampa/rodas/apoios legíveis. Escorrimentos amplos e claros cobrem grande parte da face. |
| `rua_engradados` | ⚠ | ressalva | 9.792 | Visual 0,653×0,885×0,479: largura −6,7%; envelope físico 0,66, ainda −5,7%. Perto do teto de triângulos; 108 triângulos quase nulos nas garrafas. |

`rua_laje_kit` foi entregue como três peças separadas, conforme permitido. `rua_moto` é opcional, ausente e não instanciada: não é falha impeditiva.

## Cena, escala e leitura visual

As oito câmeras obrigatórias/adicionais de D foram abertas e examinadas. Portões de 2,1 m, poste de 9,5 m, meio-fio de 15 cm e câmera dos olhos a 1,75 m mundial dão escala humana consistente. Não identifiquei flutuação generalizada, malhas enterradas ou z-fighting evidente nas capturas estáticas. Não houve indício claro de acne ou faixas de cascata nas oito vistas; a inspeção estática não exclui cintilação durante movimento.

Os **12 closes extras E** acrescentam problemas que não eram claros nessas oito vistas: borramento a cerca de 1 m no tijolo/reboco e nas fissuras da calçada; uma junta vertical escura entre módulos perto da árvore; raízes triangulares finas, parecidas com lâminas, no canteiro. As cadeiras assentam visualmente no piso e as barras do portão permanecem separadas. A imagem de raiz inicialmente obstruída pelo muro foi preservada em `tentativas/arvore_contato_obstruida.png` e reenquadrada dentro do recuo privado para inspecionar a peça, sem alterar a área jogável.

No poste, o pontilhado preto do canal do duplo T e sob a luminária **desaparece ao desligar a sombra do sol**, mantendo câmera/material: [com sombra](extras/cabos_fixacao.png), [sem sombra](extras/cabos_sem_sombras.png). Portanto há artefato de sombra nessa vista próxima; não atribuir somente à textura do concreto. Os cabos chegam aos isoladores, sem pontas flutuantes aparentes. No [close dos engradados](extras/engradados_2m.png), a garrafa frontal esquerda exibe pontilhado de transparência; precisa de revisão do material no Godot.

O [close da casa 24](capturas_padrao/close_fachada.png) mostra portão funcionalmente legível, mas o remendo plano à direita e as manchas idênticas dos pilares destoam do detalhe do metal. A [vista dos olhos](capturas_padrao/olhos.png) e o [retorno](capturas_padrao/retorno.png) revelam periodicidade de muros, tampas, remendos, casas e varais. Variar levemente a cor do reboco não elimina a repetição de silhueta, aberturas e desgaste.

Na [vista geral](capturas_padrao/geral.png), o entorno residencial é um conjunto de volumes planos pouco detalhados, sobre terreno exposto quase vazio. Na [vista do horizonte](capturas_padrao/horizonte.png), o asfalto e o casario perdem textura e sombra de forma abrupta após o limite da POC. O Castelo é reconhecível, porém sua base apresenta faixa verde retangular, talude geométrico e copas esféricas grandes. O marco funciona para orientação; o tratamento da colina ainda não acompanha o primeiro plano.

No [comércio](capturas_padrao/comercio.png), toldo, cadeiras, planta, engradados e contêiner compõem cotidiano sem elementos de ameaça. O interior raso, os produtos iguais, a meia-porta e o piso do recuo quase sem textura mantêm aparência de protótipo. As árvores usam MASK/dupla face e não exibem retângulo de fundo opaco nas vistas examinadas; o agrupamento compacto de cartões fica evidente na borda e na copa vista de cima. Não identifiquei marca ou representação proibida pelo brief: sem violência, polícia, barricada, lixo espalhado ou pichação usada como ameaça.

Luz e direção das sombras são coerentes entre os assets. O tratamento geral é dessaturado e legível, mas o material muito simples do fundo e a vegetação geométrica do morro produzem quebra de linguagem. Não há base fotográfica local adicional suficiente para atestar autenticidade de um endereço ou espécie botânica; as referências documentais distinguem essas inferências corretamente.

A [comparação com a casa fornecida](comparacao_casa_rua.png) preserva os arquivos originais: a base `casa00000029.png` tem 1280×720 e mostra essencialmente uma quina interna clara com um volume branco. Ela não oferece enquadramento equivalente de fachada, vegetação ou materiais. Serve como registro de luz/contraste muito limitado; não sustenta afirmar superioridade ou paridade com o acabamento de toda a casa.

## Física e contagens

Inspeção no Godot, sem agrupamento, registrou **245 instâncias GLB, 40 apoios de acessórios de laje, 162 raios em emendas e 318 amostras de passagem de 1,2 m; zero falhas reportadas**. As duas cópias da planta, documental e de execução, são idênticas nesta revisão. O percurso automatizado usa o controle real, não teletransporte entre checkpoints.

Somatório independente: **434.772 triângulos visuais GLB** em 245 instâncias, antes de culling/LOD/sombras. Os 50 itens registrados como `bloqueios` por D são descritores previstos da planta (arremates, pisos e protagonista com montagem própria); o log não acusa asset GLB faltante. Não somar triângulos de colisão ao custo visual.

| Maiores contribuições GLB | Instâncias | Tri por peça | Total |
|---|---:|---:|---:|
| Muro A | 30 | 3.896 | 116.880 |
| Muro B | 29 | 3.896 | 112.984 |
| Casa B | 12 | 4.132 | 49.584 |
| Casa A | 10 | 3.508 | 35.080 |
| Caixa d'água | 17 | 1.016 | 17.272 |

Os muros respondem por **52,9%** da geometria GLB instanciada. O gerador usa 320 intervalos em cada borda ondulada de reboco. Essa é uma oportunidade objetiva de otimização; não foi modificado nesta revisão. A contagem GLB não inclui Castelo, entorno, cabos e montagens procedurais de D. A contagem independente da árvore de render em runtime soma **488.942 triângulos base**: 434.772 GLB + 54.170 procedurais. O total GLB importado confere exatamente com a leitura binária independente. A contagem usa malha base e multiplicação de instâncias, inclui geometria fora do enquadramento e exclui originais ocultos; não aplica LOD, culling de câmera ou passagens de sombra.

## Desempenho — exclusivamente VM L40S

Medições reais a 1920×1080, VSync desligado, sem Movie Maker/tempo fixo. Dois segundos de aquecimento excluídos. Cada qualidade usa percurso de 95 s, incluindo ida/retorno, travessias e parada após concluir. O tempo por quadro vem de relógio monotônico entre quadros, não de um temporizador GPU. Os dados brutos preservam máximos, p99, 1% baixo, draw calls, primitivas, VRAM do motor e amostras de VRAM total da GPU por `nvidia-smi`.

| Qualidade | Escala / MSAA | FPS médio / 1% baixo | Quadro médio / p99 (ms) | Draw calls médios / máx. | Primitivas médias | VRAM Godot / texturas (MiB) | GPU total pico (MiB) |
|---|---|---:|---:|---:|---:|---:|---:|
| [alta](desempenho_alta.json) | 1,00 / 4× | 243.7 / 176.9 | 4.103 / 4.991 | 278.2 / 597 | 551883 | 933.9 / 862.8 | 1231 |
| [media](desempenho_media.json) | 0,90 / 2× | 252.2 / 160.4 | 3.964 / 5.024 | 241.4 / 530 | 480328 | 819.3 / 752.2 | 1231 |
| [baixa](desempenho_baixa.json) | 0,75 / sem | 269.0 / 196.8 | 3.717 / 4.577 | 164.6 / 361 | 324190 | 704.7 / 643.1 | 975 |

As três execuções completaram seis marcos em aproximadamente 74,2 s e 185,3 m, com apoio confirmado em pista e calçada. X alcançou 1–78,96 m; as extremidades exatas 0/80 não fazem parte dos checkpoints. Os piores quadros isolados foram 26,68 / 27,52 / 26,63 ms em alta/média/baixa. O “1% baixo” do medidor é o inverso da média do 1% de quadros mais lentos; p99 é o percentil, outra estatística.

As escalas internas são 1,00/0,90/0,75 para alta/média/baixa: saída 1080p em todas, mas média e baixa usam renderização interna reduzida e FSR. Não apresentar esses modos como três medições nativas 1080p equivalentes. Primitivas do monitor são trabalho de render por quadro e podem incluir passagens de sombra; diferem do somatório de malhas da cena.

Ablações corrigidas no primeiro segmento do mesmo percurso: 35 s por caso, 2 s de aquecimento, alta nativa. Essa duração termina pouco depois do primeiro retorno; não é o percurso completo de 95 s.

| Desligamento | FPS médio | Quadro médio (ms) | Economia frente à base (ms) | Draw calls médios | Primitivas médias |
|---|---:|---:|---:|---:|---:|
| [Base](comparacao_base.json) | 239.1 | 4.182 | +0.000 | 366.9 | 732704 |
| [Sombras](comparacao_sem_sombras.json) | 264.6 | 3.779 | +0.403 | 112.1 | 208342 |
| [SSAO](comparacao_sem_ssao.json) | 249.2 | 4.012 | +0.170 | 368.2 | 734936 |
| [MSAA](comparacao_sem_msaa.json) | 245.6 | 4.072 | +0.110 | 368.5 | 735622 |
| [Névoa](comparacao_sem_nevoa.json) | 240.8 | 4.153 | +0.029 | 365.7 | 730401 |
| [Fundo inteiro](comparacao_sem_fundo.json) | 247.4 | 4.043 | +0.140 | 350.5 | 688179 |
| [Vegetação GLB de C](comparacao_sem_vegetacao.json) | 244.6 | 4.088 | +0.094 | 309.6 | 683792 |

**Três maiores economias nominais do percurso curto:** sombras **0,403 ms (9,6%)**, SSAO **0,170 ms (4,1%)**, fundo **0,140 ms (3,3%)**. São diferenças observadas entre execuções, não tempos GPU isolados. O fundo desligado inclui 17 nós de Castelo/colina, casario, ferrovia, continuações, telhados, mato e terreno; a ablação de vegetação remove 14 grupos de árvore/vaso/mato de C, preservando o fundo. Flags nativas de sombra/SSAO/MSAA e script temporário para névoa/fundo/vegetação; nenhum código de D editado.

Para conferir a estabilidade, rodei [três rodadas em câmera fixa](perfil_estatico.json), no mesmo processo/GPU, com a ordem invertida na segunda rodada: 2 s de estabilização + 5 s de amostragem por caso, 21 amostras. Base média **4,107 ms**, variando entre **3,956 e 4,199 ms**. Economia média: sombras **0,426 ms**; SSAO **0,055 ms**; vegetação **0,014 ms**; MSAA **−0,017 ms**; fundo **−0,044 ms**; névoa **−0,080 ms**. Valores negativos significam que remover o recurso não produziu ganho mensurável nessa rodada. **Somente o custo das sombras se reproduziu claramente. A ordem de segundo/terceiro lugar não é robusta nesta VM**; não usar os 0,170/0,140 ms como ganhos garantidos na RX 580. O ranking geométrico dos muros, por outro lado, é uma contagem exata independente de timing.

As primeiras cinco ablações tiveram erro do meu harness ao acessar a cena antes de `scene_changed`; uma sexta desligava o fundo parcialmente. Foram rejeitadas, preservadas em [tentativas](tentativas/) e repetidas com os controles corretos. Os registros E correspondentes foram retificados em `recursos.jsonl`. As medições de qualidade de 95 s não dependiam desse harness e não foram afetadas.

O perfil estático auxiliar registrou `ERROR: NO GRAB` do X11 na tentativa inicial de capturar o mouse em `_Ready`; a cena e as 21 amostras terminaram. Essa execução é mantida **com ressalva de entrada**, pois usa câmera própria e física/entrada da jogadora desativadas; não valida captura do mouse. O runner corrigido usa `--diagnostico-render` para evitar a tentativa de captura nas futuras reproduções. Os closes finais foram refeitos com esse argumento, sem esse erro.

**RX 580:** sem teste neste hardware. A L40S não valida a meta de 60 FPS em 1080p. O gasto de texturas, contornos densos nos muros, cartões alfa, sombras de quatro cascatas/4096, MSAA 4× e SSAO alto são riscos concretos. Memória do monitor Godot não é a VRAM total do processo/driver; a amostragem `nvidia-smi` inclui contexto, framebuffer e outras alocações. Não extrapolar FPS por razão de potência entre placas.

## Correções pedidas, verificáveis

### B — arquitetura e materiais

1. **Muros A/B — prioridade alta:** reduzir o contorno de 320 intervalos a uma geometria que conserve a silhueta a 1–3 m, usando o normal/bake para os detalhes pequenos. Meta de revisão proposta: até 800 triângulos visuais por módulo, sem ultrapassar 2×1,9×0,2 m. Mostrar frente/close e delta de triângulos. Criar recortes de reboco/manchas efetivamente diferentes para quebrar a sequência de 59 cópias.
2. **Números fixos — prioridade alta:** retirar 128/142 dos assets repetidos e coordenar a inscrição por lote com D. No comércio, resolver 134 versus 25. Aceite: cada residência/comércio da cena tem uma única numeração coerente, em captura legível.
3. **Pilares e reboco:** variar a posição/silhueta das manchas hoje idênticas, sobretudo no par de pilares do portão 24. Aceite: close não mostra cópias da mesma mancha na mesma altura dos dois lados.
4. **Pavimentos:** separar visualmente a frequência dos remendos/tampas do módulo de 8 m; entregar variantes/elementos reposicionáveis para D. Aceite: vista longitudinal de pelo menos 32 m sem repetir o mesmo par de remendos e tampa em cada trecho.
5. **Casas e comércio:** oferecer pelo menos variações verificáveis de vãos/acessórios/silhueta para A/B, além da mudança de cor de D. No comércio, tornar legíveis as lâminas/caixa de enrolar aberta e substituir a fileira de cilindros iguais por volumes de mercadorias sem marcas, com variedade de tamanho e distribuição.
6. **Portões:** explicitar se a profundidade nominal se aplica ao envelope físico ou à peça visível; hoje a colisão atende, mas a parte visível é mais fina que o inventário em mais de 5%. Não engrossar a peça sem resolver essa definição com o orquestrador.
7. **Densidade de textura:** rever UV/uso dos mapas tileáveis nos muros e placas de calçada para preservar detalhe a 1 m. As fissuras e manchas estão borradas nos closes `muro_1m`/`calcada_proxima`; usar a resolução contratual de forma mais eficiente antes de propor exceção de tamanho. Aceite: comparação na mesma câmera com poro/fissura legível, sem ampliar as manchas como substituto de detalhe.

### C — urbanos e orgânicos

1. **Árvore — prioridade alta:** devolver copa/envelope compatíveis com 4,5×6,5×4,5 m, sem deformar a peça por escala de nó. A atual copa é 1,82 m mais baixa e 1,38 m mais larga que o contrato. A reserva da planta é excedida; o alcance visual entra aproximadamente 0,38 m sobre o passeio em Z. Mostrar nova frente e captura a 3 m/10 m com passagem preservada. Se a intenção for manter a árvore baixa revisada, a alteração de contrato cabe ao orquestrador e precisa ser expressa.
2. **Conjunto de bar:** resolver envelope 1,782×0,870×1,782 versus alvo 1,6×0,9×1,6; preservar proporção humana e não resolver por escala uniforme. Remover os 24 triângulos de área quase nula e registrar nova contagem.
3. **Vaso, matos e engradados:** registrar para decisão do orquestrador as diferenças >5% listadas na tabela. A redução de altura do mato e preservação da espada têm justificativas históricas; essas justificativas não alteram o inventário final automaticamente.
4. **Engradados:** reduzir custo das garrafas e eliminar os 108 triângulos quase nulos, preservando gargalos e vãos. Hoje 9.792 triângulos visuais para um único prop pequeno, próximo do teto contratual.
5. **Folhagem:** localizar o único triângulo com normal média contrária ao winding; conferir se decorre das normais esféricas e eliminar inversão se houver. Aceite: close em Godot sem face escura/recorte inesperado, mantendo alfa MASK.
6. **Materiais:** quebrar a faixa quase contínua de sais brancos do vaso e reduzir a uniformidade dos escorrimentos claros da face do contêiner. Comparar antes/depois no mesmo close e luz; não eliminar desgaste.
7. **Raízes/vidro:** dar espessura e transição arredondada às raízes triangulares visíveis em `extras/arvore_contato.png`; remover a aparência de lâminas. No material das garrafas, conferir a transparência/transmissão importada que produz pontilhado em `extras/engradados_2m.png`. Aceite: mesmos closes sem os recortes finos e sem pontilhado visível.

### D — integração, fundo e desempenho

1. **Fim dos 80 m — prioridade alta:** manter continuidade de albedo/normal/roughness e escala do asfalto/calçada nas continuações leste/oeste. A simplificação precisa ocorrer além da zona visível próxima. Aceite: câmeras `horizonte` e `retorno` sem linha evidente entre pista escura detalhada e pista lisa clara.
2. **Castelo/colina — prioridade alta:** integrar a base nativa do Castelo ao morro; eliminar a faixa/plataforma retangular visível e substituir a leitura de esferas isoladas por massas de vegetação coerentes. Aceite: `horizonte` mantém o marco reconhecível, sem pedestal geométrico ou esferas contrastando com as árvores próximas.
3. **Entorno:** preencher a faixa imediatamente atrás dos lotes e evitar o contraste abrupto entre casas detalhadas e caixas sem textura que aparecem na geral/lajes. Não usar névoa para esconder ausência de fachada. A composição precisa conservar a abertura para o Castelo.
4. **Repetição/numeração:** combinar variantes de B, mudar distribuição de varais/caixas/acessórios e renderizar somente a numeração coerente por lote. Corrigir “da Esquina” versus “do Largo” na documentação para refletir o nome final fictício.
5. **Recorte comercial/casa 24:** dar ao piso do recuo e aos arremates próximos densidade/material compatível com o passeio, sem o grande painel plano do close à direita do portão. Conferir contato de cadeiras/raízes em captura próxima após qualquer ajuste.
6. **RX 580:** medir percurso e vista mais cara no hardware alvo, primeiro com alta e depois com SSAO/MSAA/sombras ajustados. Registrar p99/1% baixo e memória, sem promover a medição L40S a aprovação de desempenho. Considerar a redução de muros de B antes de sacrificar a vegetação cotidiana.
7. **Sombras do poste — prioridade alta:** eliminar o pontilhado preto no canal e sob a luminária mostrado no par de capturas extras com/sem sombra. Rever bias/filtro/normais em conjunto com B; não mascarar o defeito na textura. Aceite: close com sombra ligada sem os pontos e sem afastar perceptivelmente a sombra de contato.
8. **Juntas do muro:** conferir alinhamento/folgas de módulos e pingadeiras na árvore sul; a linha escura vertical do close `arvore_3m` é visível na face e na cobertura. Aceite: remover vão escuro indevido, preservando juntas construtivas discretas.

## Limitações e pendências

- Não há aprovação visual, correção de terceiros ou mudança de escopo. Pareceres anteriores nos manifestos não são transferidos às revisões atuais.
- UVs foram checadas quanto ao intervalo, não foi produzida prova independente de ausência de sobreposição de todos os atlas. O manifesto B possui seu próprio teste amostrado; não foi tratado como teste E.
- Normais/winding/volume detectam problemas específicos; malhas abertas, normais artificiais e componentes sobrepostos limitam a prova automática.
- Inspeção física é a malha de amostragem existente de D, mais o percurso real; não substitui exploração manual de todas as entradas e cantos ou certificação de acessibilidade.
- Capturas estáticas não comprovam ausência de shimmering, popping de LOD e transições de cascata durante movimento. Não foi feito teste na RX 580, GPU AMD ou build exportado.
- Verificação de licença/proveniência feita nos registros e artefatos locais, sem auditar histórico externo de geração ou validar fontes na rede.
- O registro de recursos das execuções E monitoradas está em `~/rua_poc/recursos.jsonl`. No encerramento, nenhum Godot/worker criado por E permanecia em execução; `nvidia-smi` mostrava **0 MiB nas duas GPUs**.

## Comandos e resultado real

```text
~/ia3d-env/bin/python ferramentas/ia3d/verificar_prontidao.py game/assets/modelos/ia/rua_manguinhos --json docs/rua_manguinhos/qualidade/prontidao.json
exit 0 — 22 arquivos; limite padrão de textura 2048; aprovação não inferida

~/ia3d-env/bin/python ferramentas/ia3d/rua_manguinhos/revisar_glbs.py
Triângulos GLB instanciados: 434772

godot --headless --path game --import
exit 0 — log integral em importacao.log

dotnet build game/Manguinhos.csproj
Build succeeded. 0 Warning(s), 0 Error(s).

godot --path game --scene res://cenas/poc/RuaManguinhos.tscn --resolution 1920x1080 -- --capturas=... --verificar=... --sem-lotes
RUA_INSPECAO instancias=245 falhas=0 passagem_amostras=318
RUA_CAPTURA ... 1920x1080 Ok — oito imagens

Verificação final E, 2026-10-20T07:51:06Z
22 GLBs inalterados; fontes da integração inalteradas; 28 capturas 1920x1080
5 scripts com AST válida; todos os JSONs legíveis; três percursos completos
falhas de consistência da entrega E: []
```

[Verificação final em JSON](verificacoes_finais.json). As 28 capturas compreendem 8 padrão + 8 sem agrupamento + 12 extras; as tentativas rejeitadas ficam separadas e não entram nesse total. `git diff --check` sem saída; `git status --short` mostra somente este diretório de qualidade e os cinco scripts E não rastreados. Os limites visuais e de hardware acima permanecem, independentemente desses checks.

Arquivos criados por E: este diretório de qualidade (relatório, JSONs, logs, capturas e folhas), e scripts `revisar_glbs.py`, `revisar_execucoes.py`, `revisar_folhas.py`, `revisar_cameras.py`, `revisar_perfil.py` em `ferramentas/ia3d/rua_manguinhos/`. Assets produzidos por E: nenhum; somente revisão. Cópia final deste relatório em `~/rua_poc/relatorios/E.md`. Sem commit, branch, merge, tracker ou alteração de arquivo rastreado fora do escopo.
