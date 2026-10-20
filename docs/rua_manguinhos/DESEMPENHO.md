# Desempenho da rua — VM manguinhos

Medições de execução real em Godot 4.7.2 .NET, Vulkan Forward+, NVIDIA L40S, viewport 1920×1080. **60 FPS na RX 580 não foi medido.** A cena medida usa 285 bloqueios e nenhum GLB de B/C; esses números não representam o custo dos modelos PBR definitivos.

Cada qualidade tem execução própria de 80 s, após 2 s de aquecimento, com VSync e limite de FPS desligados. O controle existente faz um percurso de aproximadamente 186 m: ida na calçada norte, retorno, duas travessias e caminhada na calçada sul. Após o último marco, a jogadora permanece parada até completar o intervalo. Não há teleporte durante o percurso. A câmera segue a direção do movimento; os olhos ficam a 1,60 m dos pés.

FPS médio é quantidade de quadros / tempo monotônico de um `Stopwatch`. Mínimo é o inverso do maior intervalo entre quadros; 1% baixo é o inverso da média dos 1% de quadros mais lentos. O JSON separa a média desse grupo do percentil 99 do tempo de quadro. Os monitores `Performance.RenderTotalDrawCallsInFrame`, primitivas, objetos e memória são amostrados a cada quadro de render. Os contadores incluem o que o Godot informa para o viewport; não são um perfil de GPU por estágio.

Os JSONs brutos e o contexto de processos de GPU ficam em [capturas/medicoes](capturas/medicoes). As execuções são sequenciais. A VM compartilhada pode executar produção de B/C; o contexto salva consultas de processos de compute a cada 3 s. O driver pode selecionar qualquer uma das duas L40S, como mostra a linha `Using Device` nos logs. Isso e o ambiente de desktop limitam a comparação entre execuções. O pico de memória do Godot na tabela difere da VRAM global de `nvidia-smi` registrada em `~/rua_poc/recursos.jsonl`.

| Qualidade | FPS médio | FPS mínimo | 1% baixo | Quadro médio (ms) | P99 (ms) | Draw calls médios | Primitivas médias | Objetos médios | Vídeo pico (MiB) | Texturas pico (MiB) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| baixa | 318.66 | 32.52 | 113.43 | 3.14 | 6.55 | 30.39 | 26468.90 | 30.39 | 104.63 | 77.70 |
| media | 272.64 | 32.41 | 193.01 | 3.67 | 4.49 | 39.23 | 29728.85 | 39.23 | 219.22 | 186.74 |
| alta | 265.40 | 24.88 | 89.23 | 3.77 | 8.14 | 42.28 | 30917.83 | 42.28 | 333.87 | 297.36 |

Os três percursos completos mediram 185,34 m, X=1,000–78,958, Y=−0,00026–0,15083 e posição final aproximadamente `(15,000; 0,15074; 3,892)`. Os seis marcos tiveram apoio no chão; o último foi alcançado por volta de 74,16 s. Houve subida/descida nas travessias X=65 e X=15. As diferenças residuais de Y são a tolerância do contato físico.

| Comparação: alta, mesmos 20 s iniciais | FPS médio | Draw calls médios | Draw calls máximos |
|---|---:|---:|---:|
| Instâncias individuais | 251.90 | 772.38 | 973 |
| MultiMesh por célula | 275.42 | 59.52 | 70 |

Agrupamento reduziu os draw calls médios desse trecho em 92.29%. Os 20 s percorrem aproximadamente 50 m da calçada norte; `percurso.completo=false` é esperado nessa comparação curta, que não substitui os ensaios de 80 s.

Contexto `media`: 27 consultas com processos registrados, 0 contendo Blender. Contexto `baixa`: 27 consultas com processos registrados, 2 contendo Blender. Contexto `alta`: 27 consultas com processos registrados, 6 contendo Blender. Contexto `alta_individual`: 7 consultas com processos registrados, 7 contendo Blender. Contexto `alta_lotes`: 8 consultas com processos registrados, 2 contendo Blender.

As mínimas instantâneas mostram picos de tempo de quadro inclusive na L40S. A média e o 1% baixo não garantem ausência de travamentos; é necessário revisar a estabilidade com os assets finais e sem produção concorrente.


## O que foi feito

Os 305 volumes visuais dos bloqueios, incluindo o perfil especial dos dez pavimentos, usam `MultiMeshInstance3D` em dez células espaciais. A malha de caixa é compartilhada, com cor por instância e material fosco. Quando os GLBs existirem, cada malha/material importado também será agrupado por célula, preservando transforms internos, materiais de superfície e colisões. A malha/material fica compartilhada; não há bake nem alteração dos assets durante a montagem.

Casario, prédios do PAC e ferrovia usam uma malha por conjunto. O castelo existente usa uma malha e mantém escala 1; vegetação distante usa um MultiMesh de 72 copas simples. Os conjuntos de fundo não projetam sombra e têm alcance de visibilidade de 1200–1400 m. Os cabos usam uma malha única de tubos com seis lados e 48 segmentos por catenária, sem colisão ou sombra. Somente o sol projeta sombras. SDFGI, SSR e volumetria permanecem desligados.

Baixa usa sombras em duas divisões até 40 m, atlas 2048, sem SSAO/MSAA, escala 0,75 com FSR. Média usa quatro divisões até 65 m, atlas 2048, SSAO em meia resolução, MSAA 2× e escala 0,90. Alta usa quatro divisões até 90 m, atlas 4096, SSAO em resolução completa e MSAA 4×. Baixa/média usam filtro de sombra SoftLow; alta, SoftMedium. Névoa de profundidade começa depois de 100/120 m, preservando a leitura das fachadas próximas.

AgX e Filmic foram renderizados e comparados em condições iguais; [AgX](capturas/alta/horizonte.png) é o padrão e [Filmic](capturas/filmic/horizonte.png) fica disponível para comparação. AgX conservou os verdes e cremes menos saturados; Filmic deu mais calor e saturação a esses tons, sem trazer ganho suficiente nesta cena de bloqueios. A escolha deve ser revisada com os albedos PBR definitivos. Bias 0,08 e normal bias 1,0 eliminaram as faixas de auto-sombreamento visíveis no asfalto e nas lajes; os contatos ainda precisam ser revistos com a geometria final.

## Gargalos e limites

A comparação entre agrupamento e instâncias individuais compara a submissão dos mesmos volumes, no mesmo trecho inicial de 20 s. A concorrência registrada impede tratar a diferença de FPS como um benchmark isolado. Uma redução de draw calls não implica ganho proporcional em FPS: o tamanho dos atlas de sombra, SSAO, MSAA, escalonamento e apresentação da janela também consomem tempo. Não foi feita medição de tempo GPU por passe, portanto não se atribui um gargalo definitivo somente ao FPS.

Ainda faltam os GLBs e texturas PBR neste worktree. Transparência das folhas, contagem de superfícies, atlas, colisões reais, tangentes e dimensões de B/C precisam entrar na próxima medição. O batching de malhas importadas está implementado, mas não foi validado com o conjunto final da rua. Os nós de malha originais ficam invisíveis quando agrupados para preservar sua hierarquia e colisões; existe custo de nós em CPU a reavaliar com os assets finais. Nenhum ganho foi extrapolado para a RX 580.

Na RX 580, começar com baixa em 1080p de saída, conferir legibilidade com escala 0,75 e medir o mesmo trajeto. Depois comparar média/alta, SSAO ligado/desligado e atlas de sombras. Só manter SSAO se o cenário final sustentar a meta medida. É necessário medir VRAM, transparência da vegetação, tempos de quadro e os 1% baixos no hardware de destino; as L40S não substituem essa validação.
