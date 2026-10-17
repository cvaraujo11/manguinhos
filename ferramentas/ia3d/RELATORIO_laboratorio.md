# Laboratório do Colégio Imperial — relatório de entrega

Branch `codex/ia3d-laboratorio`, base `main` em `7829596`. Sete peças geradas para o laboratório de um colégio federal no Centro do Rio. Produção e documentação em português; prompts de imagem em inglês.

[Todas as peças, lado a lado e na mesma escala](previas/laboratorio/todas_pecas.jpg) · [Folha de detalhes](previas/laboratorio/detalhes.jpg) · [Como reproduzir](LEIAME_laboratorio.md)

## 1. Peças, medidas e avaliação

| Peça | Método final | Triângulos | Alvo L×A×P (m) → final (m) | Avaliação e problemas |
|---|---|---:|---|---|
| `bancada_laboratorio` | Procedural + FLUX | 2406 | 2,40 × 0,75 × 0,70 → 2,400 × 0,750 × 0,700 | **aceita**. Estrutura de licitação, tampo cinza e seis tomadas; desgaste discreto a distância. Calha recuada fica parcialmente escondida pelo tampo nas vistas altas. |
| `cadeira_polipropileno_azul` | FLUX → TRELLIS, tentativa 1 | 8800 | 0,45 × 0,80 × 0,50 → 0,450 × 0,800 × 0,500 | **aceita com ressalva**. Segunda malha tem quatro pernas separadas e alça aberta; azul corrigido. A concha mantém pequenas irregularidades e alguns riscos retos. |
| `gabinete_preto_antigo` | Procedural | 2246 | 0,18 × 0,40 × 0,42 → 0,180 × 0,400 × 0,420 | **aceita**. Baias, DVD, USB, grelhas e traseira dão leitura de PC de 2010. Riscos ainda têm algum alinhamento geométrico; conectores são simplificados. |
| `monitor_lcd_17` | Procedural | 804 | 0,38 × 0,38 × 0,18 → 0,380 × 0,380 × 0,180 | **aceita**. Tela plana 4:3 de 17 polegadas conferida; base redonda e moldura larga. Encontros dos segmentos da moldura ficam visíveis de perto. |
| `estabilizador` | Procedural | 1550 | 0,25 × 0,10 × 0,18 → 0,250 × 0,100 × 0,180 | **aceita**. Formato horizontal do brief, chave, LED verde emissivo e tomadas atrás. Conectores simplificados e desgaste de borda relativamente uniforme. |
| `quadro_branco` | Plano + arte procedural | 742 | 1,20 × 0,90 × 0,06 → 1,200 × 0,900 × 0,060 | **aceita**. Moldura e bandeja legíveis; diagrama e traços apagados na superfície. Resíduos são sutis; profundidade de 6 cm foi definida para incluir a bandeja. |
| `samambaia_vaso` | Procedural, reserva após 2 TRELLIS rejeitados | 6520 | 0,40 × 0,35 × 0,40 → 0,400 × 0,350 × 0,400 | **aceita com ressalva**. Reserva procedural com 28 frondes e folíolos explícitos. Identificável em escala de cenário, mas a folhagem é planar e bastante geométrica, menos natural que a referência FLUX. |

O brief do quadro fixa L×A; os 0,06 m de profundidade incluem a bandeja. Total: **23.068 triângulos** nas sete peças. A bancada usa atlas 2048²; as demais, 1024². Todos têm metallic 0, origem no centro da base e escala 1. Desgaste assado em cor com Bevel/AO/manchas/riscos; o shader do jogo só recebe o material final.

`python3 ferramentas/ia3d/verificar_laboratorio.py`: **7/7 aprovados**. A verificação lê os GLBs finais, aplica a hierarquia dos nós, confere triângulos, textura, medidas, origem e escala. No monitor também verifica os dois triângulos coplanares da tela, normal +Z, área visível 0,34544 × 0,25908 m e diagonal de 17″. A inspeção da alça da cadeira por raios confirmou uma abertura real; a área clara da prévia é o fundo visto através dela.

A conferência visual usou frente, três-quartos e vista alta. A folha conjunta preserva a mesma escala. Não houve medição de FPS numa RX 580.

## 2. Consumo e encerramento

- Saldo inicial: **190,85 CU**; final: **189,70 CU**; gasto medido: **1,15 CU**.
- Sessão exclusiva `ia3d-codex`, NVIDIA L4 (23034 MiB), taxa observada 1,54 CU/h. Watchdog local consultou o saldo a cada minuto, com parada em 8 CU e teto solicitado de 10 CU.
- `colab --auth=oauth2 stop -s ia3d-codex`: sessão terminada. `colab sessions`: nenhuma sessão ativa. `colab usage`: taxa 0,00/h e zero assignments. Evidência em `entradas/laboratorio/encerramento.json`; amostras em `consumo.json`.

## 3. O que falhou e como foi contornado

1. O download do Blender com urllib retornou HTTP 403. O upload do tar inteiro pela CLI retornou HTTP 400; uma transferência em partes foi abandonada. A mesma URL oficial funcionou com requests e User-Agent de navegador. Blender 5.2.2 instalado; pacote oficial com SHA-256 fixado no preparador e hash do executável registrado no ambiente.
2. Cadeira TRELLIS 0 trouxe uma placa de chão; ela dominou os bounds e distorceu as proporções ao normalizar. A segunda referência, frontal, com remoção binária de fundo, gerou quatro pernas separadas e sem o piso. Foi mantida a tentativa 1; matiz/saturação corrigidas no bake.
3. Samambaia TRELLIS 0 fundiu os folíolos em folhas largas. A tentativa 1 perdeu as frondes na remoção de fundo e virou um bloco escuro. Foram **exatamente duas tentativas**, ambas rejeitadas visualmente, embora os processos tivessem exit code 0. A peça final é procedural: vaso, 28 frondes curvas e folíolos com nervura geométrica. Sua aparência é estilizada e continua sendo a principal ressalva visual.
4. O primeiro desgaste dos plásticos fazia riscos longos demais. A máscara de uso passou de 3,2 para 18/m nas peças pequenas; bordas ficaram menos esbranquiçadas e com raio menor. As marcas continuam levemente geométricas em close.
5. O recálculo global de normais virou a face aberta da tela. A validação detectou normal −Z; a face foi corrigida para +Z e o GLB passou na repetição. O nó Separate Color em HSV manteve nomes internos diferentes dos rótulos; acessar os canais por índice resolveu o erro de bake.
6. Duas chamadas ao kernel expiraram em 90 s. Logs/arquivos foram conferidos antes de repetir. O envio de scripts passou a usar diretamente a API de arquivos, sem exec só para extrair tar; reiniciar o kernel restaurou a execução. Os GLBs existentes foram preservados.

Referências e previews rejeitados ficam em `entradas/laboratorio/rejeitadas/`. `resultados_3d.json` registra sucesso técnico do processo; a aprovação visual verdadeira está em `laboratorio.json`.

## 4. Tempo

- Do início (2026-10-17T14:37:59+00:00) à validação local e confirmação de VM desligada (2026-10-17T15:26:42.917747+00:00): **48 min 43 s**. Preparação dos commits e abertura do PR acontecem depois desse marco.
- Janelas observadas de diagnóstico/contorno do ambiente: **aproximadamente 13.2 min**. Foram sobrepostas à implementação e às gerações; não representam esforço exclusivo nem devem ser somadas ao total. Os limites temporais estão em `laboratorio.json`.
- Reconstruções TRELLIS: cadeira 0 = 133,9 s, cadeira 1 = 55,3 s; samambaia 0 = 75,3 s, samambaia 1 = 55,8 s. Incluem carga/download quando necessário, além da inferência.
- A primeira bancada 2048 px levou 145,4 s no Blender; os outros bakes/renders ficaram em aproximadamente 12–35 s por execução. Houve repetições para ajustar materiais, normais e folhagem. Registros finais em `tempos_blender.json` e primeira rodada em `iteracoes.json`.

## 5. Sugestões para pipeline.md

- Separar no manifesto **processo concluído** de **peça aprovada visualmente**; exit code 0 não detecta piso, perda de folhas ou forma errada.
- Documentar download oficial do Blender com User-Agent, envio direto dos scripts e inspeção dos arquivos após timeout antes de repetir jobs; reiniciar o kernel quando a conexão ficar presa.
- Medir UV, bake, render e primeira execução separadamente; o tempo de uma bancada 2048 px diferiu muito das peças pequenas.
- Ajustar o tamanho físico das máscaras de desgaste; os parâmetros da sede produziam riscos atravessando gabinetes pequenos. Em plantas, aplicar desgaste ao vaso e preservar as folhas.
- Validar o GLB com transformações dos nós aplicadas e verificar a normal/diagonal/área da tela. Inspecionar aberturas pela geometria quando o fundo claro da prévia causar ambiguidade.
- Para folhagem pinada muito fina, prever a reserva procedural desde o brief e interromper o TRELLIS após duas tentativas. Fixar também a revisão do DINOv2 carregado via Torch Hub para melhorar a reprodução.

`pipeline.md` foi mantido intacto. Alterações desta entrega estão nas ferramentas, nos modelos e nas imagens do laboratório.
