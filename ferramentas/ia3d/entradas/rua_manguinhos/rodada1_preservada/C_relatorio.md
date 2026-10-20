# Agente C — assets urbanos e orgânicos

Entrega em 20/10/2026 01:58 UTC, worktree `/home/desktopuser/Documents/manguinhos-wt/c-urbanos`. Sete GLBs, 25 prévias finais e proveniência preservada. **Aprovações técnica e visual pendentes do orquestrador.** A revisão C e as verificações abaixo não constituem aprovação visual.

## Assets produzidos

| ID | Método | L × A × P reais do GLB (m), incluindo colisões | Triângulos com colisões | Status |
|---|---|---|---:|---|
| `rua_arvore_calcada` | hibrido | 4,05 × 6,39 × 3,96 | 5822 | Entregue; aprovações pendentes |
| `rua_conjunto_bar` | procedural | 1,69 × 0,88 × 1,69 | 8264 | Entregue; aprovações pendentes |
| `rua_conteiner_lixo` | procedural | 0,60 × 1,07 × 0,74 | 1856 | Entregue; aprovações pendentes |
| `rua_engradados` | procedural | 0,66 × 0,90 × 0,48 | 7668 | Entregue; aprovações pendentes |
| `rua_touceira_mato` | procedural | 0,57 × 0,34 × 0,52 | 740 | Entregue; aprovações pendentes |
| `rua_touceira_mato_b` | procedural | 0,50 × 0,34 × 0,52 | 740 | Entregue; aprovações pendentes |
| `rua_vaso_espada` | hibrido | 0,36 × 0,89 × 0,35 | 1708 | Entregue; aprovações pendentes |

Os sete GLBs somam 17.79 MiB. Metros, raiz em escala 1, frente +Z, altura Y, origem no centro da base. Todos abaixo de 10.000 tri; todas as imagens incorporadas em 1024 × 1024. Não há variante quantizada, marcas, textos ou logotipos nas peças.

## Decisões e acabamento

- Árvore: representação procedural inspirada em oiti; tronco, 11 galhos primários, galhos secundários, sete raízes e canteiro de 0,8 m. Copa com 980 cartões curvos (3.920 tri), oito grupos assimétricos, quatro variantes do ramo em atlas alfa 1024, normal foliar e normais esféricas. Casca com albedo/normal; concreto/terra do canteiro com bake PBR. Alpha MASK, corte 0,5 e dupla face. Colisão apenas no tronco e canteiro. O referencial dos anéis usa transporte paralelo, corrigindo a torção observada na raiz. A borda do canteiro fica cerca de 9 cm acima da base e tem leve levantamento local.
- Vaso: a tentativa FLUX/TRELLIS recebida foi copiada integralmente e tratada como tentativa 1, preservando a reprovação do orquestrador. Não houve segunda inferência. A solução final é híbrida: vaso lathe e folhas inteiras procedurais, com UV explícito e listras retificadas da imagem FLUX. O recorte, prompts, seeds e custos originais estão no manifesto. Não reutilizei a malha derretida; assim o contorno e as listras permanecem íntegros. Barro e terra com bake de cor, rugosidade e normal.
- Contêiner: corpo de PEAD afunilado, tampa/pega/dobradiças, puxador, eixo, duas rodas e dois apoios dianteiros no piso. O fundo inclinado deixa espaço para as rodas. Caixa de colisão simples.
- Conjunto de bar: mesa de cerca de 0,76 m, quatro cadeiras com assento a cerca de 0,44 m, encosto curvo de monobloco com três rasgos passantes, braços largos e pernas afuniladas. Três cadeiras marfim e uma verde dessaturado. A primeira cadeira tubular foi substituída porque evocava madeira. Colisões separadas para mesa e cada cadeira. A ocupação de aproximadamente 1,69 m exige implantação cuidadosa junto ao comércio.
- Engradados: três caixas vazadas, duas verdes e uma ocre, nervuras e alças sem marca, caixa intermediária ligeiramente rotacionada. Chanfros de uma seção nas barras pequenas preservam o limite de triângulos. Colisão da pilha em caixa.
- Mato: duas distribuições distintas de 74 lâminas curvas, textura fibrosa própria e dupla face, sem colisão.

O plástico usa mapas de cor, rugosidade e normal assados em UVs exclusivas, com ruído de desbotamento discreto, riscos curtos, AO, desgaste de borda por Bevel e sujeira inferior ajustada à peça. Reduzi as manchas amplas que pareciam mármore e usei normais ponderadas nas superfícies moldadas. Materiais têm metallic e roughness explícitos; metallic é 0 para plástico, barro, vegetação e superfícies foscas. A rugosidade dos atlas mantém fator 1 no GLB, evitando reduzir indevidamente a rugosidade.

## Arquivos de entrega

GLBs em `game/assets/modelos/ia/rua_manguinhos/`, exatamente os sete IDs da tabela, mais `LICENCAS_C.md`.

- `ferramentas/ia3d/rua_manguinhos/urbanos_gerar.py`
- `ferramentas/ia3d/rua_manguinhos/urbanos_recursos.py`
- `ferramentas/ia3d/rua_manguinhos/urbanos_texturas.py`
- `ferramentas/ia3d/rua_manguinhos/urbanos_verificar.py`
- `ferramentas/ia3d/rua_manguinhos/manifesto_C.json`
- `ferramentas/ia3d/entradas/rua_manguinhos/`: 45 fontes, atlas e imagens de revisão/candidatas. Inclui imagem FLUX seed 19102601, bruto TRELLIS seed 81000 e GLB finalizado reprovado, copiados sem repetir o teste. Cópias da imagem e do bruto comparadas byte a byte com os originais: idênticas.
- `ferramentas/ia3d/previas/rua_manguinhos/<id>_{frente,tres_quartos,close}.png`: 21 vistas Cycles.
- `ferramentas/ia3d/previas/rua_manguinhos/rua_arvore_calcada_{3m,10m,raiz}.png`.
- `ferramentas/ia3d/previas/rua_manguinhos/painel_C.png`: 1800 × 1500, todos os GLBs finais reimportados, em escala comum, com silhueta humana de 1,65 m.
- `~/rua_poc/relatorios/C_marco1.md`: marco árvore + vaso + contêiner, escrito assim que pronto.
- Este relatório: `~/rua_poc/relatorios/C.md`.

A importação Godot extraiu PNGs e arquivos `.import` não rastreados. Foram mantidos; **não fazem parte da entrega enumerada acima** e não devem ser adicionados junto com o diretório inteiro. Nenhum arquivo previamente rastreado foi alterado (`git diff --name-only` sem saída).

## Verificações reais

Comando obrigatório:

```text
~/ia3d-env/bin/python ferramentas/ia3d/verificar_prontidao.py game/assets/modelos/ia/rua_manguinhos
game/assets/modelos/ia/rua_manguinhos
Peça                 Medidas L×A×P (m)  Triângulos  Origem    Escala  Materiais     Textura    Colisão  Arquivo    
-------------------  -----------------  ----------  --------  ------  ------------  ---------  -------  -----------
rua_arvore_calcada   ✔ 4,05×6,39×3,96   ✔ 5.822     ✔ 0,0 cm  ✔ 1     ✔ metallic 0  ✔ 1024 px  · sim    · 6314,0 KB
rua_conjunto_bar     ✔ 1,69×0,88×1,69   ✔ 8.264     ✔ 0,0 cm  ✔ 1     ✔ metallic 0  ✔ 1024 px  · sim    · 2768,5 KB
rua_conteiner_lixo   ✔ 0,60×1,07×0,74   ✔ 1.856     ✔ 0,0 cm  ✔ 1     ✔ metallic 0  ✔ 1024 px  · sim    · 2051,5 KB
rua_engradados       ✔ 0,66×0,90×0,48   ✔ 7.668     ✔ 0,0 cm  ✔ 1     ✔ metallic 0  ✔ 1024 px  · sim    · 3131,2 KB
rua_touceira_mato    ✔ 0,57×0,34×0,52   ✔ 740       ✔ 0,0 cm  ✔ 1     ✔ metallic 0  ✔ 1024 px  · não    · 795,6 KB 
rua_touceira_mato_b  ✔ 0,50×0,34×0,52   ✔ 740       ✔ 0,0 cm  ✔ 1     ✔ metallic 0  ✔ 1024 px  · não    · 795,6 KB 
rua_vaso_espada      ✔ 0,36×0,89×0,35   ✔ 1.708     ✔ 0,0 cm  ✔ 1     ✔ metallic 0  ✔ 1024 px  · não    · 2362,1 KB

7 peça(s): 7 ✔, 0 ⚠, 0 ✘
```

Verificador complementar C, exit 0; conferiu normais finitas/unitárias, UVs, escala, origem, imagens 1024, PBR explícito e MASK/dupla face na copa:

```text
CONTRATO_C_OK: 7 GLBs; normais, UVs, PBR, escala, origem, texturas e alfa. Aprovações pendentes.
```

Importação final `godot --headless --path game --import`, exit 0:

```text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf
ERROR/WARNING/Failed no log final: nenhuma ocorrência.
```

Logs: `~/rua_poc/logs/C_prontidao.log`, `C_contrato.log`, `C_import_godot_final.log` e `C_blender_*.log`. Sintaxe dos quatro geradores/utilitários conferida com `ast.parse`. Hash SHA-256 dos GLBs e medidas finais constam do manifesto.

Revisão visual C: inspecionei as 21 vistas nas folhas `entradas/rua_revisao_C_vistas_1.png` e `_2.png`, além do painel, das vistas a 3/10 m e do detalhe da raiz. Corrigidos apoio do contêiner, repetição esférica da copa, cadeira tubular, torção na raiz, enquadramento cortado do painel e faixa de céu inferior na câmera frontal ortográfica das peças largas. As últimas prévias do bar e do mato foram refeitas a partir dos GLBs finais.

## Recursos, tentativas e falhas

Somente Cycles/OptiX na GPU 1 (`CUDA_VISIBLE_DEVICES=1`); nenhuma nova carga FLUX/TRELLIS nem uso de rede. Pico observado C: **3.614 GiB**, na rodada do painel. O manifesto registra o pico da rodada correspondente de cada asset, explicitando quando é um limite superior de lote, e os custos históricos da tentativa recebida. Todos os processos Blender criados foram registrados com PID/início/fim/status em `~/rua_poc/recursos.jsonl`; nenhum continua ativo.

Falhas preservadas: o wrapper inicial rejeitou flags antes de abrir processo pesado; ajustado para encaminhá-las. O enum de céu `NISHITA` não existe no Blender 5.2 e foi trocado por `SINGLE_SCATTERING` (rodada `C_blender_013716.log`). Uma primeira montagem do painel acessou referência de colisão já removida; corrigida a coleção local (`C_blender_014941.log`). O aviso do exportador sobre reutilização do sampler aparece na árvore porque cor e alfa usam a mesma imagem; os samplers têm a mesma configuração, e o GLB final e sua importação passaram nas verificações. Nenhum erro foi tratado como aprovação.

## Limitações e pendências

- A meta comercial precisa de avaliação do orquestrador na rua montada. A casca, as bifurcações e a disposição da folhagem ainda revelam construção procedural de perto; o atlas tem quatro variantes e pode repetir a poucos metros. Não há vento nem validação botânica/fotográfica local da espécie.
- O desgaste do plástico é discreto, com pouco dano geométrico. As cadeiras são uma interpretação genérica de monobloco; não uma reprodução de produto real. A textura foliar do vaso repete o recorte retificado, conforme documentado.
- Moto opcional não produzida e nenhuma tentativa iniciada.
- Não executei captura Forward+ da rua, teste de colisão caminhando, `dotnet build` ou medição na RX 580: esta entrega só altera assets e ferramentas C; cena, iluminação final, posicionamento e campanha pertencem aos outros escopos. Verificar sombras/overdraw da copa, faixa de circulação junto à mesa e canteiros na integração D.
- Aprovações técnica e visual continuam **pendentes**. Não foi alterado o contrato de coordenadas ou o inventário.
