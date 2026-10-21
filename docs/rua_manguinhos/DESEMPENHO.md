# Desempenho final da Rua de Manguinhos

Medições da versão integrada na VM, Godot 4.7.2 .NET, Vulkan Forward+, NVIDIA L40S, viewport 1920×1080. A cena contém 245 instâncias GLB de 25 IDs/variantes e 50 reservas procedurais da planta. **A meta de 60 FPS na RX 580 ainda não foi medida.**

Dados reproduzíveis: [JSON de alta](capturas/medicoes_final/alta.json), [média](capturas/medicoes_final/media.json), [baixa](capturas/medicoes_final/baixa.json), [contagem geométrica e hashes](capturas/medicoes_final/geometria.json), [inspeção final](capturas/inspecao_final.json). As oito capturas atuais estão em [alta](capturas/alta). A série R4 e a revisão E são históricas e usaram versões anteriores dos assets.

## Percurso e renderização

Cada execução aquece por 2 s e mede 80 s com VSync e limite de FPS desligados. FPS médio = quadros/tempo monotônico; mínimo = inverso do quadro mais lento; 1% baixo = inverso da média do 1% mais lento. P99 é percentil separado. A câmera percorre a rota sem teleporte. Os contadores incluem passes de renderização, como sombras.

| Qualidade | FPS médio | Mínimo | 1% baixo | Quadro médio ms | P99 ms | Draw calls médios/máx. | Primitivas médias | Vídeo pico MiB | Textura pico MiB |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| baixa | 264,11 | 103,65 | 198,46 | 3,786 | 4,593 | 312,69 / 636 | 250.233 | 925,03 | 863,21 |
| média | 243,36 | 111,35 | 181,92 | 4,109 | 4,986 | 472,85 / 924 | 359.431 | 1.039,62 | 972,25 |
| alta | 234,16 | 67,68 | 150,88 | 4,271 | 5,553 | 545,60 / 1.052 | 407.231 | 1.154,27 | 1.082,88 |

Alta usa 1080p nativo, MSAA 4×, quatro cascatas até 90 m e SSAO alto. Média usa escala interna 0,90/FSR, MSAA 2× e sombras até 65 m. Baixa usa escala 0,75/FSR, sem MSAA/SSAO e sombras até 40 m. Não apresentar média/baixa como 1080p nativo.

As três execuções completaram 185,338 m e os seis marcos ficaram apoiados no chão. Os campos percurso.completo e pista_e_calcada_com_apoio são verdadeiros em todos os JSONs; não houve teleporte entre marcos, queda ou aprisionamento. Isto verifica a rota definida, não cada canto explorável.

A inspeção registra 245 instâncias, 325 formas de colisão, 318 amostras de passagem sem invasões, 40 apoios de acessórios, 162 raios nas emendas e falhas vazias. O portão 24 conserva a colisão original; arremates e pisos conservam as caixas da planta. O agrupamento final usa 548 instâncias visuais em 213 grupos. Isso não é medição isolada de draw calls nem garante ganho de FPS.

## Geometria e custos

Os 25 GLBs totalizam **250.642 triângulos instanciados**, sem colisões, assets procedurais ou passes de sombra. Os 59 módulos de muro usam 776 triângulos cada (45.784 instanciados); os 68 pilares usam 100 cada (6.800). A mata distante é procedural: 340 instâncias de 96 cartões, ou 65.280 triângulos, fora do total GLB.

A série R4, com assets anteriores, serve apenas como referência histórica: a troca de geometria, materiais e grupos impede atribuir as diferenças de FPS a uma única causa. As ablações de SSAO, sombras e MSAA descritas na revisão E também são históricas; não foram repetidas nesta rodada e não devem ser somadas ou extrapoladas à RX 580.

## Limites visuais e validação

As capturas integradas foram revisadas; a composição geral está consistente. Ressalva visual: a copa da árvore ainda parece arredondada e o tronco fino em algumas vistas. O vaso mantém 96 triângulos quase degenerados da entrega, sem impacto relevante no trajeto. A L40S não valida desempenho no hardware-alvo RX 580.

Godot importou os assets sem erros, o build C# terminou com 0 avisos/0 erros e os testes do motor passaram: **172/172**. O relatório estruturado está em [verificacao_final.json](capturas/medicoes_final/verificacao_final.json).
