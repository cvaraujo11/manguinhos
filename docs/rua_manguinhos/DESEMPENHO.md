# Desempenho da rua — rodada 4

Godot 4.7.2 .NET, Vulkan Forward+, NVIDIA L40S, viewport real 1920×1080. **60 FPS na RX 580 não foi medido.** Cena com 245 instâncias GLB (todos os 15 IDs B e sete C), 50 peças procedurais de reserva, arquitetura e acessórios de B ainda anteriores ao acabamento de textura paralelo.

Dados brutos em [medicoes_rodada4](capturas/medicoes_rodada4); base histórica em [medicoes_rodada3](capturas/medicoes_rodada3). Capturas finais em `alta`/`filmic`; oito câmeras por série. Histórico anterior em `rodada3_alta`/`rodada3_filmic`. [Pares antes/depois](capturas/comparacao/README.md) usam cópias exatas dos PNGs do marco 1 e desta rodada, sem alegar condições idênticas.

Cada qualidade teve 80 s de render após 2 s de aquecimento, com VSync e limite de FPS desligados. A jogadora percorre aproximadamente 185 m usando o controle real e permanece parada depois do sexto marco. FPS médio=quadros/tempo monotônico Stopwatch; mínimo=inverso do maior intervalo; 1% baixo=inverso da média dos quadros mais lentos desse grupo. P99 é percentil separado. Contadores Performance são amostrados por quadro. Inspeção detalhada e capturas não rodam durante os percursos.

| Qualidade | FPS médio | Mínimo | 1% baixo | Quadro médio ms | P99 ms | Draw calls médios | Primitivas médias | Objetos médios | Vídeo pico MiB | Textura pico MiB |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| baixa | 260.49 | 30.43 | 80.56 | 3.84 | 8.59 | 183.88 | 438565.90 | 183.88 | 704.79 | 643.14 |
| media | 244.51 | 35.17 | 183.32 | 4.09 | 4.95 | 273.95 | 664222.68 | 273.95 | 819.38 | 752.18 |
| alta | 221.41 | 36.38 | 159.90 | 4.52 | 5.42 | 316.28 | 763008.77 | 316.28 | 934.03 | 862.81 |

Comparação com a rodada 3, mesmo trajeto de 80 s e qualidades:

| Qualidade | FPS R3 → R4 | Draw calls R3 → R4 | Δ draw calls | Vídeo R3 → R4 MiB | Δ vídeo MiB | Texturas R3 → R4 MiB |
|---|---:|---:|---:|---:|---:|---:|
| baixa | 312.29 → 260.49 | 70.29 → 183.88 | +161.60% | 246.66 → 704.79 | +458.12 | 211.07 → 643.14 |
| media | 274.29 → 244.51 | 95.93 → 273.95 | +185.58% | 361.25 → 819.38 | +458.12 | 320.11 → 752.18 |
| alta | 257.07 → 221.41 | 108.00 → 316.28 | +192.85% | 475.90 → 934.03 | +458.12 | 430.74 → 862.81 |

O aumento inclui toda a arquitetura B, quatro antenas, variação de muros, PBR dos arremates e asfalto em coordenadas mundiais. Não isola o custo de uma peça nem permite extrapolar FPS para outra GPU.

## Três custos opcionais medidos na GPU

Tempo GPU do viewport obtido por RenderingServer com medição habilitada, em ms; oito câmeras fixas, 60 quadros de estabilização e 60 amostras por câmera. Alta 1920×1080, VSync/limite de FPS desligados. Cada linha desliga só esse recurso; os demais permanecem ativos. Ranking entre os três recursos testados, sem decomposição exaustiva dos passes.

| Ordem | Recurso | GPU base ms | GPU sem recurso ms | Diferença ms | Diferença relativa |
|---|---|---:|---:|---:|---:|
| 1 | SSAO alta | 0.975 | 0.695 | +0.281 | +28.8% |
| 2 | Sombras do sol, quatro cascatas | 0.975 | 0.739 | +0.237 | +24.3% |
| 3 | MSAA 4× | 0.975 | 0.759 | +0.216 | +22.2% |

São diferenças marginais observadas em execuções separadas, não parcelas somáveis nem garantia de custo idêntico na RX 580. O contexto de processos GPU foi registrado com cada condição. Memória e geometria de B são outros custos medidos na comparação R3/R4 acima; não foram isolados por passe. A próxima etapa no alvo é repetir esses testes e escolher resolução de sombras, SSAO e MSAA pelos piores quadros, não apenas pelo FPS médio.

## Variação por instância

| Alta, percurso 80 s | FPS médio | Draw calls médios | Draw calls máximo | Vídeo pico MiB |
|---|---:|---:|---:|---:|
| variação ativa | 221.41 | 316.28 | 597 | 934.03 |
| sem variação de casas | 240.73 | 315.18 | 597 | 934.02 |

Médias ao longo do percurso são ponderadas pelos quadros e pelo tempo parado ao final. Para separar custo em chamadas da diferença de distribuição dos quadros, houve uma conferência adicional: cada câmera fixa aguarda 60 quadros e coleta 60 amostras em alta, com e sem a variação de casas, 1920×1080 e HUD oculto. Mesma cena/geometria, sem movimento.

| Câmera fixa | Chamadas sem variação | Com variação | Δ |
|---|---:|---:|---:|
| geral | 521 | 521 | +0 |
| olhos | 520 | 520 | +0 |
| close_fachada | 89 | 89 | +0 |
| horizonte | 171 | 171 | +0 |
| comercio | 474 | 474 | +0 |
| retorno | 589 | 589 | +0 |
| lajes | 209 | 209 | +0 |
| arvore_comercio | 576 | 576 | +0 |

O shader de casas é compartilhado por atlas; o multiplicador vem da cor de instância. A técnica não exige um material por casa. Esta conferência mede chamadas, não o tempo de GPU de cada operação do shader. A máscara de reboco é geométrica, sem substituição semântica perfeita de todas as superfícies claras.

## Circulação

| Qualidade | Distância m | Posição final X;Y;Z | Faixa X | Faixa Y | Marcos apoiados |
|---|---:|---|---|---|---:|
| baixa | 185.339 | 14.99995;0.15072;3.88964 | 1.000–78.958 | 0.000051–0.150933 | 6/6 |
| media | 185.339 | 14.99995;0.15072;3.88964 | 1.000–78.958 | 0.000051–0.150933 | 6/6 |
| alta | 185.338 | 14.99995;0.15076;3.88986 | 1.000–78.958 | 0.000065–0.150933 | 6/6 |

Os três percursos concluíram ida/volta nas calçadas e duas travessias usando o CharacterBody3D real. `completo=true`, `pista_e_calcada_com_apoio=true`; sem teleporte entre marcos. Pista em Y≈0 e passeios em Y≈0,15 confirmam subida/descida do meio-fio nas rampas. Não houve queda ou aprisionamento.

A [inspeção no motor](capturas/inspecao_rodada4.json) encontrou `falhas=[]`: 325 colisões importadas, passagem de 1,2 m em 318 amostras, 40 acessórios de B com todos os pés apoiados em triângulos de laje (desvio máximo zero) e 162 raios junto às emendas do pavimento. A [conferência de alinhamento](capturas/alinhamento_rodada4.json) registra envelopes frontais e aberturas previstas. Essas verificações não declaram aprovação visual ou certificação normativa.

## Custo, decisões e limitações

O agrupamento passou de 387 instâncias visuais em 38 grupos na R3 para 402 em 152 grupos. As caixas lisas compartilhavam poucos materiais; os GLBs de B trazem atlas próprios, mais geometria e mais superfícies/cascatas visíveis. O total inclui a fachada N3 e os acessórios adicionais; o custo também depende da diversidade de materiais e das cascatas de sombra. Malhas e materiais permanecem compartilhados em células de 16 m X/32 m Z, com colisões preservadas nos nós importados. Nenhuma textura/GLB foi regravada por D.

Muros: alternância estável 30 A/29 B. Pavimentos: oito A/dois B da planta. O asfalto plano recebe albedo/normal/ORM em mundo XZ/4 m; os demais detalhes conservam atlas. Arremates usam reboco triplanar em metros. Casas mantêm normal/ORM, variam o reboco e o bloco superior A com multiplicadores por instância e recebem distribuição adicional de acessórios. A N3 recebe fachada procedural PBR dentro do envelope aprovado, sem modificar a colisão. Caixas/varais agora assentam na laje real; quatro antenas variam a silhueta. Pontos de energia em Y mundial=9 m e três ramais novos compõem uma só malha de cabos.

Baixa: atlas 2048, duas cascatas/40 m, sem SSAO/MSAA, escala 0,75 FSR. Média: atlas 2048, quatro cascatas/65 m, SSAO em meia resolução, MSAA 2×, escala 0,90. Alta: atlas 4096, quatro cascatas/90 m, SSAO completo, MSAA 4×, escala 1. Somente o sol projeta sombra; sem SDFGI/SSR/volumetria. Luz, céu e horizonte aprovados da rodada 2 preservados.

Não houve perfil de hardware por passe ou benchmark isolado de CPU. Os testes adicionais registram tempo de render GPU/CPU do viewport e desligam três recursos, um por vez. Aumento de chamadas, primitivas e memória é observável; não atribuir um gargalo definitivo só ao FPS. Para RX 580, medir o mesmo trajeto no hardware real e verificar os picos de quadro/1% baixo, sobretudo sombras/SSAO e consumo de memória. A integração em L40S não estabelece 60 FPS estáveis no alvo.

| Série | Consultas com processos | Contendo Blender |
|---|---:|---:|
| baixa | 30 | 7 |
| media | 30 | 2 |
| alta | 28 | 0 |
| alta_sem_variacao | 28 | 0 |

Os contadores de vídeo/textura são do Godot. O pico global de nvidia-smi registrado em recursos pode incluir produção concorrente. Blender presente em uma consulta não prova disputa pela mesma GPU; variações de carga/desktop/cache limitam comparações de FPS entre rodadas.

Duas tentativas de medição foram interrompidas durante a correção do asfalto e excluídas; os diagnósticos estão nos logs com `interrompida`/`antes_tangente`. O primeiro encerramento por SIGTERM gerou erro de render buffer no Godot; terminou com SIGKILL no mesmo PID próprio. A série final foi refeita sem erro novo. Não houve seleção de uma corrida por apresentar FPS melhor.

## Verificação e próxima substituição

Importação/build sem erros e 172/172 testes do motor passaram. As oito capturas finais AgX foram abertas; borda escura do reboco, inscrições repetidas nos atlas e geometria repetida de remendos continuam como limites visuais documentados. O ajuste paralelo de B ainda não faz parte destas medições.

A [lista estrutural D4](capturas/integracao_rodada4.json) informa hashes dos modelos e mudanças de implantação para sincronização pelo orquestrador. Não se editou a planta canônica. Após receber os GLBs/texturas retocados por B, importar e repetir as capturas e o percurso; depois medir em RX 580.
