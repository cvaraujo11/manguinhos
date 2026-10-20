# Desempenho da rua — rodada 2

Godot 4.7.2 .NET, Vulkan Forward+, NVIDIA L40S, viewport real 1920×1080. **60 FPS na RX 580 não foi medido.** A cena continua com 285 bloqueios e zero GLBs B/C. Estes números incluem os novos prolongamentos de rua, telhados, terreno procedural e mato, mas não o conjunto PBR definitivo.

Os JSONs atuais estão em [capturas/medicoes_rodada2](capturas/medicoes_rodada2) e os logs têm prefixo `d2_` em [capturas/logs](capturas/logs). Os resultados anteriores permanecem em [capturas/medicoes](capturas/medicoes), como histórico do marco 1. As imagens atuais estão em [alta](capturas/alta) e [filmic](capturas/filmic); as anteriores, em `marco1` e `marco1_filmic`.

Cada qualidade roda por 80 s após 2 s de aquecimento. VSync e limite de FPS desligados. O controle real faz aproximadamente 186 m e duas travessias; permanece parado após concluir o último marco até completar os 80 s. Não há teleporte entre os pontos. FPS médio usa quadros / tempo de Stopwatch monotônico; mínimo é o inverso do maior intervalo; 1% baixo é o inverso da média dos 1% de quadros mais lentos. P99 é o percentil de tempo de quadro, separado da média dos mais lentos. Draw calls, primitivas, objetos e memórias vêm dos monitores Performance a cada quadro. A memória por render do Godot difere da VRAM global de nvidia-smi.

| Qualidade | FPS médio | FPS mínimo | 1% baixo | Quadro médio (ms) | P99 (ms) | Draw calls médios | Primitivas médias | Objetos médios | Vídeo pico (MiB) | Texturas pico (MiB) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| baixa | 311.29 | 23.65 | 162.98 | 3.21 | 5.61 | 34.39 | 45175.67 | 34.39 | 106.13 | 77.70 |
| media | 270.77 | 15.68 | 185.94 | 3.69 | 4.52 | 43.12 | 48445.25 | 43.12 | 220.71 | 186.74 |
| alta | 261.35 | 23.45 | 171.49 | 3.83 | 4.91 | 45.81 | 49345.53 | 45.81 | 335.36 | 297.36 |

Os três percursos completos mediram 185,34 m, X=1,000–78,958, Y=−0,00026–0,15083 e posição final aproximadamente `(15,000; 0,15074; 3,892)`. Os seis marcos tiveram apoio no chão; as travessias X=65 e X=15 subiram/desceram o meio-fio sem queda ou prisão. O fundo não introduziu colisões.

| Alta, mesmos 20 s iniciais | FPS médio | Draw calls médios | Draw calls máximos |
|---|---:|---:|---:|
| Instâncias individuais | 213.80 | 775.58 | 977 |
| MultiMesh por célula | 282.81 | 63.96 | 74 |

Redução de draw calls médios: 91.75%. Esses 20 s percorrem aproximadamente 50 m; `percurso.completo=false` é esperado e não substitui o ensaio de 80 s.

| Contexto da VM | Consultas com processos | Com Blender |
|---|---:|---:|
| baixa | 27 | 6 |
| media | 27 | 0 |
| alta | 27 | 7 |
| alta_individual | 9 | 8 |
| alta_lotes | 7 | 0 |

São medições da VM compartilhada, não benchmarks isolados nem resultados da RX 580. GPU e índice selecionado pelo driver constam nos logs. Presença de Blender é contexto, sem prova de que ocupava a mesma GPU do render.

## Implementação e custo

Os 305 volumes dos bloqueios continuam agrupados em dez células com MultiMesh. O novo fundo acrescenta duas malhas de pavimento, duas de casario e uma de telhados. Mato usa 2600 instâncias de uma malha de nove vértices, sem alfa. A colina tem 72 copas em outro MultiMesh. Casario, ferrovia, castelo, mato e demais fundos não projetam sombras nem possuem colisão. Distâncias de visibilidade são 500 m para mato, 800 m para novos telhados/continuações e até 1400 m para o castelo. O terreno usa um shader procedural simples; não há texturas novas nem alteração dos GLBs.

Baixa: sombras em duas divisões até 40 m, atlas 2048, sem SSAO/MSAA, escala 0,75 com FSR. Média: quatro divisões até 65 m, atlas 2048, SSAO em meia resolução, MSAA 2×, escala 0,90. Alta: quatro divisões até 90 m, atlas 4096, SSAO completo, MSAA 4×, escala 1. Somente o sol projeta sombra. Sem SDFGI, SSR ou volumetria. Névoa de profundidade começa em 80/95 m e termina em 700/850 m.

A luz ambiente passou a cor neutra #C8C9C4, energia 0,60, contribuição de céu 0,18; os reflexos continuam do céu. AgX é o padrão; as sete imagens Filmic foram regeneradas e o horizonte comparado. Bias 0,08 e normal bias 1,0 continuam evitando acne nos bloqueios. Os contatos dos modelos finais ainda precisam ser revisados.

## Gargalos e limites

Agrupar reduz chamadas de desenho do mesmo trecho, mas a diferença de FPS não isola só o custo de submissão: há desktop e processos de produção na VM, além de sombras, SSAO e apresentação. Não foi medido tempo GPU por passe. Os picos de tempo de quadro permanecem visíveis nas mínimas e no 1% baixo; não se declara estabilidade somente a partir da média. O shader do terreno e os novos telhados precisam ser avaliados no hardware de destino.

GLBs, transparência das folhas, normal maps, atlas e colisões B/C ainda não foram medidos. O caminho de batching importado mantém hierarquia/colisões e deixa malhas originais invisíveis; seu custo de nós precisa ser avaliado após a mesclagem. Os resultados de caixas lisas não representam a qualidade/carga comercial final.

Na RX 580, executar o mesmo trajeto em 1080p de saída, começar pela baixa, avaliar legibilidade com escala 0,75 e depois comparar média/alta e SSAO ligado/desligado. Conferir VRAM, 1% baixo e tempos de quadro. A L40S não substitui essa validação.

## Planta

A cópia de execução contém as alterações D2 autorizadas no parecer: castelo [290,20,-9], colina com topo Y=20, alvo de horizonte [290,38,-9] e entradas de fundo. **A fonte canônica docs/rua_manguinhos/planta.json aguarda sincronização pelo orquestrador.** Não sobrescrever a cópia atual com a versão antiga.
