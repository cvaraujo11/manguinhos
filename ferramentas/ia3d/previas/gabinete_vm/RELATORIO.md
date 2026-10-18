# Teste FLUX do gabinete na VM — 18/10/2026

**Resultado técnico:** geração de referências validada em uma NVIDIA L40S. **Resultado visual:** candidata 2 da revisão recomendada para experimentar o TRELLIS; aprovação do usuário pendente. Nenhuma reconstrução 3D, finalização Blender ou substituição no jogo foi feita nesta etapa.

![Três candidatas da revisão](revisao/candidatas.png)

## Medições

FLUX.1-schnell com transformador NF4, cálculo bfloat16, CPU offload, 768 × 768, quatro passos e seeds 18102026, 18102027 e 18102028. Apenas a GPU 0 foi usada. A carga inclui consulta de proveniência, download quando necessário e preparação do modelo; os tempos das imagens incluem inferência e gravação do PNG.

| Rodada | Preparação/carga | Imagem 1 | Imagem 2 | Imagem 3 | Total |
|---|---:|---:|---:|---:|---:|
| Inicial, sem cache | 763,92 s | 19,21 s | 11,37 s | 10,32 s | 805,05 s |
| Revisão, com cache | 10,11 s | 12,34 s | 12,66 s | 13,46 s | 48,84 s |

O monitor observou pico de **9.703 MiB (9,48 GiB)** na GPU 0 e zero na GPU 1 em ambas as rodadas. O pico alocado pelo PyTorch foi 8,94 GiB; reservado, 8,965 GiB. São métricas diferentes: o monitor inclui memória fora do alocador PyTorch e amostra aproximadamente a cada segundo. Não houve benchmark com duas GPUs nem geração sem quantização.

Os pesos ocuparam cerca de 32 GiB no cache do Hugging Face. O download dos arquivos restantes foi antecipado em um segundo processo durante a primeira carga; o manifesto inicial inclui esse tempo de espera. Uma rodada com cache não precisa repetir essa transferência.

## Avaliação visual

A [rodada inicial](inicial/candidatas.png) foi rejeitada para reconstrução: as três imagens confundem frente e lateral, expondo componentes pela frente. Seu prompt tinha 176 tokens CLIP, com truncamento após 77; o T5 recebeu o texto mais longo. O manifesto preserva o prompt original.

A revisão manteve as mesmas seeds e encurtou o prompt para **69 tokens CLIP**, sem truncamento. O script passou a recusar prompts acima do limite do tokenizer nas próximas execuções.

1. **Seed 18102026:** frente correta, mas lateral quase fechada, com uma pequena janela. Rejeitada para este objetivo.
2. **Seed 18102027:** frente fechada, lateral amplamente aberta e cavidade legível. **Recomendada para o teste TRELLIS.** Os componentes não têm anatomia técnica exata; ventoinha, placa-mãe e caixas inferiores precisam de revisão se a peça avançar. Há inscrições/símbolos gerados que também precisam ser removidos do asset final.
3. **Seed 18102028:** interior visível, mas parte inferior da lateral permanece fechada e o encontro com a frente é menos convincente. Reserva visual.

A imagem não comprova medidas nem topologia. O alvo continua sendo 0,20 × 0,42 × 0,42 m, origem no centro da base, frente +Z e abertura em -X. Esses critérios só poderão ser verificados depois da reconstrução e finalização.

## Reprodução e artefatos

Execute `testar_gabinete_vm.py` conforme o `LEIAME.md` de `ferramentas/ia3d/`, usando uma pasta nova. `gabinete_vm.json` contém o prompt revisado. Cada subpasta deste relatório preserva PNGs, manifesto com configuração, proveniência dos pesos, log e amostras de GPU. As imagens são referências geradas com FLUX.1-schnell, cujo modelo é Apache-2.0; nenhum modelo de terceiro foi importado nesta etapa.

O próximo teste proposto é uma reconstrução da candidata 2, conferindo principalmente a profundidade da cavidade e a separação entre componentes. O limite segue em duas chamadas TRELLIS por peça. Caso a malha funda o interior, a reserva é estrutura e componentes procedurais no Blender.
