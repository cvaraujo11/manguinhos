# Desempenho da rua — correções finais E

Medições reais da VM, Godot 4.7.2 .NET, Vulkan Forward+, NVIDIA L40S, saída 1920×1080. **60 FPS na RX 580 não foi medido.** Esta série usa os 22 GLBs anteriores à nova correção B/C: 245 instâncias e 50 reservas procedurais. Os três IDs novos de muro/pilar ainda estavam ausentes. Os hashes dos 22 GLBs coincidem com a auditoria E.

Dados brutos e logs: [medicoes_final](capturas/medicoes_final). Referência: [rodada 4](capturas/medicoes_rodada4) e [revisão independente E](qualidade/RELATORIO.md). Oito capturas atuais em [alta](capturas/alta); sete closes em [revisao_E](capturas/revisao_E/README.md). `capturas/final` conserva a base anterior do orquestrador.

## Percurso e renderização

Cada execução aquece por 2 s e mede 80 s, com VSync/limite de FPS desligados. FPS médio = quadros/tempo Stopwatch; mínimo = inverso do quadro mais lento; 1% baixo = inverso da média do 1% mais lento; P99 é percentil separado. Inspeção e capturas não rodam junto ao percurso. Os contadores de primitivas/chamadas incluem passes como sombras; não equivalem à geometria base.

| Qualidade | FPS médio | Mínimo | 1% baixo | Quadro ms | P99 ms | Draw calls médios | Máximo | Primitivas médias | Objetos médios | Vídeo pico MiB | Textura pico MiB |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| baixa | 261.88 | 62.60 | 187.68 | 3.819 | 4.688 | 210.55 | 423 | 384199 | 210.55 | 717.30 | 655.14 |
| media | 233.60 | 32.10 | 149.12 | 4.281 | 5.663 | 317.21 | 606 | 574764 | 317.21 | 831.89 | 764.18 |
| alta | 234.54 | 121.68 | 177.79 | 4.264 | 5.201 | 358.69 | 684 | 646790 | 358.69 | 946.54 | 874.81 |

Alta é 1080p nativo com MSAA 4×, quatro cascatas/4096 até 90 m e SSAO alto. Média usa escala interna 0,90/FSR, MSAA 2×, SSAO em meia resolução e sombras 2048 até 65 m; baixa usa 0,75/FSR, sem MSAA/SSAO, duas cascatas/2048 até 40 m. Não apresentar média/baixa como 1080p nativo. Névoa de profundidade, sem SDFGI/SSR/volumetria.

| Qualidade | FPS R4 → final | Draw calls R4 → final | Δ chamadas | Vídeo R4 → final MiB | Δ vídeo MiB |
|---|---:|---:|---:|---:|---:|
| baixa | 260.49 → 261.88 | 183.88 → 210.55 | +14.5% | 704.79 → 717.30 | +12.51 |
| media | 244.51 → 233.60 | 273.95 → 317.21 | +15.8% | 819.38 → 831.89 | +12.51 |
| alta | 221.41 → 234.54 | 316.28 → 358.69 | +13.4% | 934.03 → 946.54 | +12.51 |


Há mais chamadas: plaquetas, arremates completos, juntas, duas superfícies PBR em cada continuação e mata do Castelo. Agrupamento atual: **548 instâncias visuais em 185 grupos**, contra 402/152 na R4. Uma versão intermediária tinha 221 grupos; agrupar as faces de reboco por célula reduziu para 185, mantendo a geometria. Isso é contagem de grupos, não benchmark isolado de draw calls ou ganho de FPS. O FPS entre rodadas varia com carga/cache/CPU; o valor de alta maior que média nesta série não prova que a qualidade alta seja mais barata.

| Qualidade | Distância m | Posição final X;Y;Z | Faixa Y | Marcos no chão |
|---|---:|---|---|---:|
| baixa | 185.338 | 14.99995;0.15076;3.88986 | 0.000065–0.150933 | 6/6 |
| media | 185.339 | 14.99995;0.15072;3.88964 | 0.000051–0.150933 | 6/6 |
| alta | 185.338 | 14.99995;0.15076;3.88986 | 0.000065–0.150933 | 6/6 |


Nos três casos: `completo=true`, `pista_e_calcada_com_apoio=true`, X de 1 a aproximadamente 78,958 m, seis marcos apoiados. A posição final confirma ida/volta pelas calçadas e duas travessias; Y≈0/0,15 confirma pista, subida e descida pelas rampas. Nenhum teleporte entre marcos, aprisionamento ou queda. Não é exploração manual de cada canto.

A [inspeção final](capturas/inspecao_final.json) registra `falhas=[]`, 318 amostras de passagem de 1,2 m, 325 formas de colisão importadas, 40 apoios de acessórios e 162 raios nas emendas do pavimento. O portão 24 permanece com a colisão original; arremates e pisos conservam as caixas da planta.

## Custos medidos e prioridades

Contagem atual de geometria base, sem colisões, culling, LOD ou passes de sombra:

| Família | Triângulos instanciados | Observação |
|---|---:|---|
| 59 muros GLB A/B | 229864 | Maior família de GLBs; redução geométrica depende da entrega B. |
| Mata do Castelo | 65280 | 340 instâncias × 96 cartões × 2 triângulos; uma chamada, sem sombra. |
| 12 casas B | 49584 | Terceira família entre essas contagens; materiais compartilhados. |

Os GLBs somam **434544 triângulos visuais**, por [contagem e hashes](capturas/medicoes_final/geometria.json). A mata é procedural e não entra nesse total. Geometria não é tempo GPU nem ranking completo dos passes.

Os três recursos opcionais medidos na R4 foram SSAO (diferença GPU nominal 0,281 ms), sombras (0,237 ms) e MSAA (0,216 ms), médias de oito câmeras em execuções distintas. **São dados históricos, não repetidos nesta revisão.** A revisão E encontrou economia de 0,403 ms ao desligar sombras, 0,170 ms no SSAO e 0,140 ms no fundo durante seu percurso curto; porém somente sombras se reproduziram claramente nas repetições estáticas (0,426 ms). Segundo/terceiro lugar não têm ordenação robusta nesta VM. Não somar esses valores nem extrapolá-los à RX 580. Nesta rodada foram repetidas as três qualidades completas, sem novas ablações.

O custo das texturas e as cascatas permanecem relevantes para a RX 580. O monitor Godot mede suas alocações; o pico global de `nvidia-smi` registrado em recursos inclui driver/contexto e possíveis outros processos. Consultas de compute arquivadas com cada série não detectam todos os renderizadores Vulkan; não garantem GPU exclusiva.

## Correções, limites e próxima integração

Asfalto/calçadas das continuações e recuo comercial compartilham mapas e UV mundial com o trecho principal. O sol usa bias 0,8/normal bias zero; a plataforma verde nativa do Castelo é retirada na integração, com colina irregular e cartões alfa no lugar das esferas. Há 24 plaquetas vetoriais, 28 muros A/31 B e distribuição revista de acessórios (13 varais/17 caixas/6 antenas/7 ferros). As duas variantes novas de muro e o segundo pilar serão incluídos automaticamente após importação, com hash estável e sem ciclo A/B/C/D.

**Pendências:** receber/importar os GLBs corrigidos B/C, rever suas colisões/envelopes/âncoras das plaquetas e repetir captura/percurso/medição; sincronizar a planta canônica; medir percurso e vista mais cara em RX 580 real, incluindo P99/1% baixo, memória e qualidade ajustada. A geometria dos muros atuais e o casario simplificado continuam limites visuais/geométricos. As plaquetas das casas podem ser parcialmente ocultas pelos muros em ângulos da rua. A L40S não valida a meta no hardware alvo.

Importação/build sem erros e **172/172 testes do motor**. As oito capturas padrão e os closes finais foram abertos. Um harness auxiliar GDScript salvou imagens, mas falhou ao encerrar com erro de referência Mono; ficou separado em `revisao_E/tentativa_auxiliar`. A série C# foi repetida com término normal. Exit 0 e estes checks não são aprovação visual.
