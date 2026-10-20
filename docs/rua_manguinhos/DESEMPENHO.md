# Desempenho da rua — rodada 3

Godot 4.7.2 .NET, Vulkan Forward+, NVIDIA L40S, viewport real 1920×1080. **Não foi medida a RX 580.** Agora estão presentes 18 instâncias de sete IDs de C e 267 bloqueios de B/peças procedurais da planta. Os resultados atuais não incluem os futuros GLBs de arquitetura.

Os JSONs atuais ficam em [capturas/medicoes_rodada3](capturas/medicoes_rodada3). A comparação usa [rodada 2](capturas/medicoes_rodada2), preservada sem alterar seus dados. Logs desta rodada têm prefixo `d3_` em [capturas/logs](capturas/logs). Capturas atuais: oito câmeras em `alta` e `filmic`; as sete anteriores foram preservadas em `rodada2_alta` e `rodada2_filmic`.

Cada qualidade teve uma execução de 80 s, após 2 s de aquecimento, VSync e limite de FPS desligados. O controle real percorre cerca de 186 m e duas travessias; fica parado após o último marco até completar o intervalo. FPS médio é quadros/tempo monotônico Stopwatch. Mínimo é o inverso do maior intervalo e 1% baixo é o inverso da média dos quadros mais lentos nesse grupo. P99 é o percentil de tempo, separado dessa média. Draw calls, primitivas, objetos e memória são amostrados por quadro via Performance. A inspeção detalhada não roda durante as medições.

| Qualidade | FPS médio | FPS mínimo | 1% baixo | Quadro médio (ms) | P99 (ms) | Draw calls médios | Primitivas médias | Objetos médios | Vídeo pico (MiB) | Texturas pico (MiB) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| baixa | 312.29 | 10.90 | 82.33 | 3.20 | 7.55 | 70.29 | 79919.05 | 70.29 | 246.66 | 211.07 |
| media | 274.29 | 37.27 | 107.84 | 3.65 | 7.22 | 95.93 | 103324.23 | 95.93 | 361.25 | 320.11 |
| alta | 257.07 | 16.26 | 77.28 | 3.89 | 8.98 | 108.00 | 114127.57 | 108.00 | 475.90 | 430.74 |

Comparação com a rodada 2, mesmo trajeto de 80 s e opções de qualidade:

| Qualidade | Draw calls R2 | Draw calls R3 | Δ draw calls | Vídeo R2 (MiB) | Vídeo R3 (MiB) | Δ vídeo (MiB) | Δ texturas (MiB) |
|---|---:|---:|---:|---:|---:|---:|---:|
| baixa | 34.39 | 70.29 | +104.40% | 106.13 | 246.66 | +140.54 | +133.37 |
| media | 43.12 | 95.93 | +122.45% | 220.71 | 361.25 | +140.54 | +133.37 |
| alta | 45.81 | 108.00 | +135.76% | 335.36 | 475.90 | +140.54 | +133.37 |

Os três percursos mediram 185,34 m; X=1,000–78,958, Y=−0,00026–0,15083; posição final aproximada `(15,000;0,15074;3,892)`. Seis marcos com apoio no chão e as duas travessias concluídas. A comparação inclui tanto os GLBs de C quanto os pisos privados de apoio acrescentados nesta rodada. Não atribuir toda a diferença de chamadas somente aos assets nem tratar a diferença de FPS como benchmark isolado.

| Contexto da VM | Consultas com processos | Contendo Blender |
|---|---:|---:|
| baixa | 29 | 12 |
| media | 29 | 6 |
| alta | 28 | 13 |

Medições reais da VM L40S, com processos de produção presentes em parte do intervalo. Memória vem dos contadores Performance do Godot; o pico global de nvidia-smi pode incluir outros agentes. As mínimas revelam picos de quadro e não sustentam garantia de 60 FPS estáveis. **60 FPS na RX 580 continua sem medição.**

## Mudanças de custo e instanciamento

As caixas de C foram substituídas por GLBs com malhas/materiais compartilhados. O agrupamento registra 387 instâncias visuais em 38 grupos, contra 305 em dez grupos antes. Esse total inclui também os novos pisos privados, recortados para não duplicar superfícies do comércio/becos. Formas de colisão permanecem nos nós originais e não recebem colisão de copa. Os pisos privados são visuais e não ampliam a área caminhável.

A copa foi importada como AlphaScissor 0,5, duas faces, normal map e metallic zero. Não foi necessário override nem modificar import/GLB. O scissor segue o passe opaco com recorte e projeta sombra recortada, evitando a ordenação por blending. Sombras, normais e albedos de C aumentam a carga e a memória em relação às caixas lisas. Não há compressão de textura adicional aplicada por D para favorecer o resultado. O aumento de memória e chamadas deve ser reavaliado com a arquitetura de B no hardware de destino.

Baixa mantém atlas 2048, duas divisões/40 m, sem SSAO/MSAA e escala 0,75 FSR. Média: atlas 2048, quatro divisões/65 m, SSAO em meia resolução, MSAA 2×, escala 0,90. Alta: atlas 4096, quatro divisões/90 m, SSAO completo, MSAA 4×, escala 1. Somente o sol projeta sombra; sem SDFGI, SSR ou volumetria. Luz ambiente neutra e fundo aprovado da rodada 2 preservados.

## Verificações e limites

A [inspeção C](capturas/inspecao_rodada3.json) mediu bases visuais em Y=0,15 e testou as onze formas importadas com varreduras de cápsula. `falhas=[]`; faixa de 1,2 m sem invasão em 318 consultas. O [envelope visual](capturas/passagem_visual_rodada3.json) reserva no mínimo 1,263 m, limitado por mato_02. Não se trata de certificação normativa. Os vasos usam caixa de reserva da planta e as touceiras não têm colisão.

Importação, compilação e 172 testes do motor passaram. Oito capturas finais foram abertas, inclusive `arvore_comercio`; seus muros/poste ainda são bloqueios e escondem parcialmente o tronco da árvore T2. Isso é limitação de composição a rever com B.

Não houve perfil de GPU por passe nem ensaio isolado de CPU. Produção concorrente, driver, desktop e caches limitam comparações de FPS entre rodadas. Não se atribui um gargalo definitivo apenas à média. Ao receber B, repetir o mesmo trajeto e comparar normais, transparência, memória e 1% baixo; depois medir em RX 580. Só manter SSAO no hardware de destino se a meta for sustentada por medição real.

## Planta canônica

A revisão D2 foi sincronizada pelo orquestrador. A D3 adiciona `arvore_comercio` e alterna quatro touceiras para a variação B somente na cópia de execução, como autorizado. Essa mudança aguarda sincronização pelo orquestrador em `docs/rua_manguinhos/planta.json`. Não sobrescrever a cópia com a fonte anterior à D3.
