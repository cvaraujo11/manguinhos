# Gráfica rápida de Manguinhos — relatório de entrega

Branch `codex/ia3d-grafica`, criada da `main` atualizada em `36a2027`. Dez peças para a antiga lan house convertida em gráfica do bairro. Não há integração nas cenas. [PR #18](https://github.com/cvaraujo11/manguinhos/pull/18), aberto para revisão, sem merge.

[Peças lado a lado, na mesma escala](previas/grafica/todas_pecas.jpg) · [Folha de detalhes](previas/grafica/detalhes.jpg) · [Reprodução](LEIAME_grafica.md)

## 1. Peças e avaliação

| Peça | Método final | Triângulos | Alvo L×A×P → final (m) | Avaliação e problemas |
|---|---|---:|---|---|
| `balcao_atendimento` | procedural | 808 | 1,60 × 1,05 × 0,60 → 1,600 × 1,050 × 0,600 | **aceita**. MDF, fórmica cinza, rodapé e papel acumulado. Riscos localizados após revisão. Lascas do tampo são discretas e parte das marcas mantém alinhamento geométrico. |
| `impressora_multifuncional` | procedural | 1.690 | 0,55 × 0,60 × 0,55 → 0,550 × 0,600 × 0,550 | **aceita**. Scanner/ADF, bandejas, papel, ventilação e console sem marca. Carcaça em blocos simples; desgaste e amarelecimento moderados. |
| `guilhotina_papel` | procedural | 494 | 0,45 × 0,20 × 0,40 → 0,450 × 0,200 × 0,400 | **aceita**. Base com grade, batente, lâmina elevada e cabo. Articulação simplificada; folhas cobrem parte da grade. |
| `encadernadora_espiral` | procedural | 1.456 | 0,42 × 0,15 × 0,35 → 0,420 × 0,150 × 0,350 | **aceita**. Cabeçote, fenda, 22 dentes e alavanca separados. Mecanismo interno simplificado e sem animação. |
| `plastificadora` | procedural | 636 | 0,40 × 0,10 × 0,15 → 0,400 × 0,100 × 0,150 | **aceita**. Fendas de entrada/saída, LEDs e liberação do rolo. Superfícies simples, instruções sem texto miúdo. |
| `estante_resmas` | procedural | 3.130 | 0,90 × 1,80 × 0,40 → 0,900 × 1,800 × 0,400 | **aceita**. Cinco níveis, resmas, caixas genéricas e cruzeta. Empilhamento ainda regular e rótulos pequenos a distância. |
| `maquininha_cartao` | procedural | 850 | 0,08 × 0,04 × 0,17 → 0,080 × 0,040 × 0,170 | **aceita**. Visor Pillow, doze teclas e duas fendas. Teclas sem números; visor legível sobretudo na vista alta. |
| `cadeira_balcao` | FLUX → TRELLIS (assento) + estrutura procedural | 4.850 | 0,40 × 0,75 × 0,40 → 0,400 × 0,750 × 0,400 | **aceita com ressalva**. Assento TRELLIS preservado; pernas extras removidas e estrutura refeita com quatro pernas e apoio para pés. Irregularidades e abrasão no assento permanecem visíveis em close. |
| `cartaz_precos` | plano + Pillow | 14 | 0,42 × 0,60 × 0,002 → 0,420 × 0,600 × 0,002 | **aceita**. Texto pedido legível, arte Pillow rasterizada com Adwaita Sans. Espessura de 2 mm definida para chapa de suporte; sem relevo no papel. |
| `samambaia_vaso` | procedural | 9.480 | 0,40 × 0,35 × 0,40 → 0,400 × 0,350 × 0,400 | **aceita com ressalva**. Frondes curvas com 960 pinas recortadas e pontas afinadas, substituindo a planta anterior. Folíolos ainda facetados em close, sem translucidez; vaso com desgaste assado. |

Total: **23.408 triângulos** nas dez peças. Todos os atlas são 1024², com metallic 0. Bordas, manchas, riscos e AO foram assados em cor; a fórmica também recebe uma máscara localizada de lascas. O cartaz tem chapa de 2 mm, definida porque o brief só fixa L×A. Nenhum equipamento tem marca de fabricante. O termo XEROX no cartaz foi mantido como solicitado no texto do brief, sem logotipo.

`python ferramentas/ia3d/verificar_grafica.py`: **10/10 aprovados**. O verificador lê os GLBs finais com transformações de nós aplicadas, exige escala 1, origem no centro da base, medidas ±5%, metallic 0, UV/normais, imagens embutidas 1024² e menos de 10 mil triângulos. Todos ficaram nas medidas-alvo à precisão de seis casas decimais. Frente +Z foi conferida pela construção e pelas vistas. Há frente, três-quartos e vista alta de cada peça; a folha conjunta usa escala métrica comum. Não houve medição de FPS em RX 580.

A samambaia também foi copiada para `game/assets/modelos/ia/laboratorio/samambaia_vaso.glb`; o verificador exige igualdade binária entre as duas cópias. O laboratório foi conferido novamente: **7/7 aprovados**. Seu manifesto, licença e verificação foram atualizados. O relatório e as folhas antigas do laboratório ficam como registro histórico; a aparência vigente da planta está nas prévias da gráfica. Os bounds anteriores foram medidos e preservados em `entradas/grafica/samambaia_anterior.json`.

## 2. Consumo e encerramento

- Saldo inicial **189,70 CU**; final **189,07 CU**; gasto **0,63 CU**.
- Sessão exclusiva `ia3d-codex`, NVIDIA L4, Blender 5.2.2 LTS. Watchdog local a cada minuto, parada em 10 CU e teto solicitado de 12 CU.
- `colab --auth=oauth2 stop -s ia3d-codex`: sessão terminada. `colab sessions`: nenhuma sessão ativa. Taxa 0,00/h, zero assignments. Encerramento confirmado em **17/10/2026 às 13:11:44, horário de Brasília**.
- Evidência em `entradas/grafica/encerramento.json`; amostras em `consumo.json`. A banqueta consumiu **uma chamada TRELLIS**, seed 81000, com referência FLUX seed 17106002. A samambaia nova não usou TRELLIS.

## 3. O que deu errado e como foi contornado

1. O kernel voltou a expirar antes de iniciar alguns comandos. Logs e arquivos foram conferidos antes de relançar; reinícios do kernel recuperaram a execução. Os jobs externos e os resultados existentes foram preservados. A API de arquivos também teve esperas intermitentes.
2. A VM não tinha a fonte esperada. O primeiro fallback assumiu uma profundidade de diretórios inexistente em `/content` e gerou `IndexError`; a busca passou a percorrer os ancestrais. Foi enviada a Adwaita Sans já versionada no projeto, rasterizada com Pillow. Faltou também enviar `finalizar_blender.py`, importado pelo exportador antigo; a omissão foi corrigida sem repetir FLUX.
3. A primeira referência FLUX trouxe vários bancos, e a terceira ocultou parte da estrutura. A segunda foi escolhida. TRELLIS 0 duplicou as pernas; o assento foi aproveitado e o aço foi reconstruído proceduralmente. A revisão seguinte encontrou pequenos restos sob o assento e uma união incompleta com uma perna: corte inferior ajustado, chapa de apoio adicionada e tubos embutidos no assento. Não foi feita outra inferência.
4. O primeiro balcão tinha riscos atravessando painéis grandes. A máscara de uso foi reduzida a marcas locais, a intensidade caiu e o tampo ganhou lascas pontuais no bake. A multifuncional tinha o console encoberto pelo scanner; sua posição foi corrigida e o visor recebeu arte própria de impressora.
5. A planta anterior do laboratório tinha folíolos em losango e leitura de armação. A nova usa 20 frondes arqueadas, 960 pinas com contorno recortado, nervura em relevo e planos variados. Uma primeira revisão ainda deixava hastes nuas nas pontas; novas pinas menores cobriram esses trechos. A folhagem continua facetada em close.
6. Duas finalizações simultâneas compartilharam o arquivo de resumo de tempos e uma chamada manual reutilizou o mesmo log de controle. Os metadados por peça e os logs individuais foram usados como evidência final. O finalizador agora relê o resumo antes de registrar cada conclusão; a última entrega foi executada em sequência.

Prévias rejeitadas ficam em `entradas/grafica/rejeitadas/`. Processo concluído e aprovação visual são registrados separadamente no manifesto. Nenhuma terceira tentativa TRELLIS foi feita.

## 4. Tempo

- **Tempo total até a abertura do PR: 32 min 49 s**, às 13:15:21 de Brasília. O registro deste marco é posterior à abertura.

- Início: **12:42:32 de 17/10/2026, Brasília**. Validação local e VM desligada: **13:11:44**. Tempo até esse marco: **29 min 12 s**. Documentação final, commits e abertura do PR são posteriores.
- Diagnóstico/contorno do ambiente: **aproximadamente 7 min** em janelas sobrepostas à implementação e às gerações; estimativa, não medição de esforço exclusivo. Ajustes visuais são trabalho de produção e não entram nessa conta.
- Preparação da VM: **50,0 s**, incluindo Blender em paralelo (**38,5 s**). O primeiro balcão levou **169,5 s** no Blender; sua revisão final levou **19,7 s**. As demais execuções finais ficaram em aproximadamente 12–35 s. Tempos por peça estão nos arquivos `previas/grafica/*_dados.json`; o manifesto inclui os tempos finais e a proveniência TRELLIS.

## 5. Sugestões para pipeline.md

- Permitir explicitamente método híbrido: TRELLIS para estofamento e procedural para pernas, tubos e mecanismos finos.
- Empacotar a lista transitiva de imports e uma fonte conhecida antes de enviar os scripts; usar caminhos válidos tanto no repositório quanto em `/content`.
- Dar nomes próprios aos logs de cada execução e evitar sobrescrever o resumo de tempos quando houver jobs concorrentes. Metadados por peça devem ser a referência.
- Separar primeira compilação/bake de revisões com cache: o tempo do primeiro balcão diferiu muito dos seguintes.
- Revisar a união das partes, oclusão de painéis e o conteúdo de visores, além de validar apenas o envelope externo. Para samambaias, usar pinas estreitas com distribuição densa e pontas afinadas.

`pipeline.md`, `docs`, `game/scripts`, `game/cenas`, `src` e `tests` permaneceram intactos. Licenças e hashes dos arquivos efetivamente usados estão nas pastas de saída e entradas desta leva.
