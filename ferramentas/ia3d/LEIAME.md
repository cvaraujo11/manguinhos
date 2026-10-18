# Peças de IA da Guanabara Jr.

## Teste do gabinete na VM manguinhos

O teste local usa o ambiente já instalado em `~/ia3d-env`, sem Colab. Configuração, prompt, três seeds e medidas ficam em `gabinete_vm.json`.

```bash
CUDA_VISIBLE_DEVICES=0 ~/ia3d-env/bin/python -u ferramentas/ia3d/testar_gabinete_vm.py \
  --saida ~/.local/share/manguinhos/ia3d/gabinete-20261018
```

A primeira execução baixa os pesos. A saída contém três PNGs, `candidatas.png`, manifesto com tempos e picos de memória do PyTorch, proveniência dos pesos e `gpu.csv` com amostras de VRAM/uso por GPU. O pico observado pelo monitor tem resolução de aproximadamente um segundo e inclui outros processos que estejam usando a placa. A geração usa a primeira GPU visível ao PyTorch; o monitor registra todas as placas físicas. Escolha uma pasta nova por execução para preservar os resultados. Nenhum modelo do jogo é substituído; a aprovação visual precede a etapa TRELLIS.

## Histórico da leva da Guanabara Jr.

FLUX.1-schnell → TRELLIS-image-large no Colab L4; Blender 5.2 local. Não integra a cena. Prompts e seeds finais estão em `entradas/prompts.json`; ajustes e reparos locais, em `ajustes_finais.json`.

1. **Preparar:** `colab usage`, `colab new -s ia3d-sol --gpu L4`, `python3 ferramentas/ia3d/lancar_colab.py preparar_colab.py`. Aguarde `/content/preparacao_ok`; rode `colab restart-kernel -s ia3d-sol` antes das inferências. Dependências efetivas em `ambiente_requirements.txt`.
2. **Imagens:** `python3 ferramentas/ia3d/lancar_colab.py gerar_imagens.py`. Aguarde `/content/ia3d/imagens_ok`. São três candidatas 768 × 768 por peça. Para reproduzir as escolhas, envie `entradas/prompts.json` como `/content/ia3d/escolhas.json`. Para escolher outra, use `selecionar_imagem.py <peça> <seed> '<motivo>'`, que baixa o PNG e atualiza o manifesto.
3. **3D:** `python3 ferramentas/ia3d/lancar_colab.py lote_3d.py`. Aguarde `lote_3d_ok`; cada peça tem até duas tentativas. `repetir_3d.py <peças>` permite a segunda tentativa visual sem fazer terceira. Empacote com `lancar_colab.py empacotar_brutos.py` (use `--com-repeticoes` se iniciou repetições), baixe `/content/ia3d_brutos.tar.gz` para `/tmp/ia3d-bruto/` e desligue: `colab stop -s ia3d-sol`. Confirme com `colab sessions` e `colab usage`.
4. **Finalizar:** extraia o pacote em `/tmp/ia3d-bruto/rodada/` e rode `python3 ferramentas/ia3d/finalizar_lote.py`. Usa Xvfb/Mesa, EEVEE 800 × 800, duas vistas de cada variante, textura 1024 × 1024, metálico zero e origem central na base. A altura define a escala uniforme. Aceita `--somente <peças>`; requer Pillow no `python3` local.
5. **Verificar:** `python3 ferramentas/ia3d/verificar_entregas.py` valida os GLBs e monta comparações lado a lado. Após registrar a avaliação em `avaliacao_visual.json`, `documentar_entrega.py` atualiza licenças e relatório, consultando o saldo e confirmando a sessão encerrada.

Consulte `colab usage` a cada peça. `vigiar_consumo.py` monitora o limite de 55 unidades; nunca deixe a VM ligada durante pausas longas. Se o CLI perder conexão, confira logs e arquivos em `/content` antes de repetir um job.

O espelho público do FLUX tem os sete pesos idênticos por SHA-256 ao original; a carga usa NF4. O TRELLIS exporta RGB do decodificador de malha para UV com Open3D/xatlas, sem os renderizadores opcionais Gaussian/Octree. Revisões, licenças e hashes estão em `entradas/proveniencia_flux.json` e `game/assets/modelos/ia/LICENCAS.md`.

Para reproduzir a quarta candidata do gabinete selecionado, execute também `python3 ferramentas/ia3d/lancar_colab.py gerar_extras.py` após as imagens iniciais. O arquivo `extras.json` contém os três prompts adicionais; as extras da cadeira e do ventilador foram descartadas. Dependências locais: Pillow e NumPy. A segunda rodada tem ambiente registrado em `ambiente_rodada2.txt`.

Os reparos ficam explícitos nos ajustes: corte de piso gerado, suporte tubular da prancheta, branco uniforme e vãos do encosto da cadeira, traseira e canaleta do quadro, azul-marinho da mochila e realce da textura colorida da caixa de som. Não há emissão de LED. Nenhum reparo altera os scripts ou a cena do jogo. Brutos e candidatas descartadas permanecem fora do repositório. O ventilador foi reprovado visualmente após duas tentativas; seus GLBs são apenas uma referência para comparação.

## Fluxo da leva do quarto (Blender no Colab)

Sessão `ia3d-quarto` (L4). Use `IA3D_SESSAO=ia3d-quarto python3 ferramentas/ia3d/lancar_colab.py <script>`. Itens e prompts em `pecas_quarto.json`; ajustes de escala, giro e reparos em `ajustes_quarto.json`.

1. **Preparar a VM:** `preparar_colab.py` (como acima), `colab restart-kernel`, e instalar o Blender na VM: `apt-get install libxi6 libxrender1 libxkbcommon0 libsm6 libxxf86vm1 libxfixes3 libgl1 libegl1 xz-utils`, baixar `https://download.blender.org/release/Blender5.2/blender-5.2.2-linux-x64.tar.xz` e extrair em `/content/blender` (cerca de 30 s).
2. **Imagens:** `lancar_colab.py gerar_imagens_quarto.py` (3 candidatas por item que usa FLUX; pôsteres e quadro em formato vertical/horizontal). Extras para segundas tentativas: `gerar_extras_quarto.py` com `extras_quarto.json`.
3. **3D:** envie `escolhas.json` (formato de `entradas/quarto/escolhas_tentativa0.json`) para `/content/ia3d/` e rode `lote_3d.py`; segunda tentativa com `repetir_3d.py`.
4. **Peças de parede:** no PC, `gerar_arte_procedural.py` (mapa do IBGE e bandeira) e `compor_cartazes.py` (títulos dos pôsteres em Pillow). Envie os PNG para `/content/arte/`.
5. **Finalizar na VM:** envie `finalizar_blender.py`, `pecas_parede_blender.py`, `ventilador_procedural.py`, `finalizar_vm.py`, `quantizar.py`, `tratar_textura.py` e `ajustes_quarto.json` para `/content/`, e rode `python3 /content/finalizar_vm.py /content/ajustes_quarto.json` em segundo plano. As prévias saem em Cycles na GPU (OptiX, `--previas-gpu`), com a mesma normalização de antes. Resultado em `/content/saida_quarto/{modelos,previas,tempos.json}`; empacote e baixe.
6. `colab stop -s ia3d-quarto` e confira com `colab sessions`.

Novidades dos scripts: `finalizar_blender.py` ganhou `--saida`, `--previas`, `--brutos`, `--previas-gpu`, `--escala-eixo xy` e `--altura-final` (peças achatadas), e `--antenas-roteador`. Não chame a opção de `--cycles`: o addon Cycles lê o `sys.argv` inteiro e recusa `--cycles` como ambíguo.

## Fluxo dos móveis do quarto (substituem os 9 do Kenney)

Sessão `ia3d-moveis` (L4). Brief, medidas e método de cada peça em `moveis_quarto.json`; prompts das texturas e referências em `moveis_quarto_flux.json`. Resultado em `game/assets/modelos/ia/moveis/` (GLB, `*_tela.json`, `LICENCAS.md`); prévias e comparações lado a lado com o Kenney em `previas/moveis/`. Nada é integrado na cena.

1. **Medir o Kenney (PC):** `blender -b --python ferramentas/ia3d/medir_kenney.py -- game/assets/modelos/kenney_furniture /tmp/ia3d-moveis-bruto/kenney_medidas.json`. Soma os bounds do glb, os transforms dos nós e a escala/posição do nó em `Quarto.tscn` (tabela dentro do script). As medidas efetivas e o centro da base de cada peça estão em `moveis_quarto.json`.
2. **VM:** `colab new -s ia3d-moveis --gpu L4`, `IA3D_SESSAO=ia3d-moveis python3 lancar_colab.py preparar_colab.py`, `restart-kernel`, e instalar o Blender como na leva do quarto.
3. **FLUX:** `lancar_colab.py gerar_imagens_moveis.py` (3 candidatas por entrada de `moveis_quarto_flux.json`: texturas 1024 px e referências para o TRELLIS 768 px). Duas referências TRELLIS (cama, livros) vão em `/content/ia3d/escolhas.json` (ver `entradas/moveis_escolhas_tentativa0.json`) e `lote_3d.py`; crie antes `/content/ia3d/<peça>/`.
4. **Texturas (PC):** copie as candidatas escolhidas para uma pasta como `tex_mdf_mesa.png`, `tex_mdf_estante.png`, `tex_plastico_preto.png`, `tex_papelao.png`, `tex_tampa_notebook.png`, `tex_lencol.png`, `tex_manta.png` e rode `python3 texturas_moveis.py <pasta> <saida>`. Gera os atlas com desgaste (riscos, manchas, anéis de copo, graxa; faixa de borda gasta nos 6% de cima) e as texturas procedurais pequenas (tela, teclas, deck do notebook, fita, fronha, capas dos livros, papel). Suba a pasta para `/content/texturas_moveis/`.
5. **Construir e comparar na VM:** envie `moveis_blender.py`, `comparar_kenney.py`, `finalizar_blender.py`, `finalizar_moveis_vm.py`, `quantizar.py`, `tratar_textura.py`, `moveis_quarto.json`, os Kenney em `/content/kenney/` e rode `python3 /content/finalizar_moveis_vm.py` em segundo plano. Cada peça sai do Blender em Cycles na GPU, com as medidas conferidas (±5% do Kenney) e as vistas frente, três-quartos e trás. A peça TRELLIS passa por `finalizar_blender.py --alvo-lap L,A,P` (escala por eixo para as medidas do Kenney, `--textura-px`).
6. Para refazer só as comparações com o Kenney: `python3 /content/finalizar_moveis_vm.py --so-comparar`. Baixe `/content/saida_moveis` (`modelos/`, `previas/`), `colab stop -s ia3d-moveis`, confira `colab sessions`, rode `python3 completar_telas.py` (acrescenta aos `*_tela.json` onde pôr o glb e o marcador da tela) e `python3 verificar_moveis.py` (triângulos, metallic 0, texturas, medidas e origem lidas do glTF). As prévias foram reduzidas a 256 cores para caber no repositório.

Eixos: no Blender a frente é -Y (vira +Z no glTF e no Godot, como no Kenney); origem no centro da base. Mapeamento de UV em metros, sem repetição; `texturas_moveis.py` descreve o atlas. Metallic 0 em todos os materiais.

## Conferidor de prontidão

`verificar_prontidao.py` confere qualquer GLB, de qualquer leva, antes de entrar na engine. Não depende de pasta nem de leva.

```
python3 ferramentas/ia3d/verificar_prontidao.py game/assets/modelos/ia/laboratorio
python3 ferramentas/ia3d/verificar_prontidao.py peca.glb outra.glb --max-tri 5000 --max-textura 1024 --json previas/prontidao.json
```

Para cada GLB informa medidas L×A×P com os transforms dos nós aplicados, triângulos, origem no centro da base, escala dos nós raiz, `metallic` e textura, nós de colisão (`-col`, `-colonly`, `-convcolonly`; só informa) e tamanho do arquivo. Padrões: aviso acima de 10000 triângulos e de 2048 px; ✘ quando passa de 2× o limite de triângulos, quando o arquivo não é lido ou quando a origem está a mais de 5 cm. Com ✘ o código de saída é 1. Uma pasta confere os `.glb` diretos dela. Usa só a biblioteca padrão, NumPy e Pillow.

## Painel do pipeline

`python3 ferramentas/painel_pipeline.py` acompanha os workers `agy -p` e `codex exec` (lidos em `/proc`), o estado dos relatórios e o Colab. Só biblioteca padrão, somente leitura: não envia sinais a processos nem altera worktrees ou sessões.

- Em um terminal o painel é interativo: `↑↓` ou `k j` selecionam o worker, `enter` ou `d` mostram o detalhe (cwd, comando, fonte da atividade), `p` pausa, `r` atualiza na hora (o Colab segue limitado a 1 consulta por 60 s), `+` e `-` mudam o intervalo em 5 s, `n` liga ou desliga as notificações, `?` mostra as teclas e `q` sai. A coleta roda em outra thread, então as teclas respondem mesmo durante a consulta ao Colab. Com `--uma-vez`, em pipe ou redirecionado, sai texto simples.
- O selo no topo resume o estado (`OK`, `ATENÇÃO` com worker ocioso a partir de metade do limite, `ALERTA`). Cada worker tem uma barra de ociosidade proporcional a `--parado-min`; o gasto do Colab aparece como barra contra o `--teto`; a seção de eventos lista os últimos alertas, resoluções e entradas e saídas de workers.
- `--sem-notificar`: começa sem `notify-send` nem bipe. `--registro` não grava a linha de comando dos workers (o prompt inteiro).
- `--worker NOME=RELATORIO[,ERRLOG]` (repetível): mostra se o worker terminou (relatório com bytes ou `exit=N` no errlog).
- `--saldo-inicial CU` e `--teto CU`: gasto do Colab e alerta acima do teto. `--parado-min 10` (padrão) define a trava; `--intervalo 15` (padrão); `--uma-vez` imprime uma vez; `--registro ARQUIVO.jsonl` grava uma linha por ciclo.
- A CLI do Colab roda no máximo a cada 60 s, com timeout de 30 s.
- Alertas: `POSSÍVEL TRAVA` (sem atividade além de `--parado-min` e CPU abaixo de 5%), `VM DO COLAB LIGADA SEM WORKER (gastando)`, gasto acima do teto e worker terminado. Cada transição vira `notify-send`; sem ele, sai um bipe.
- Limite: a atividade do agy vem do worktree e dos brutos, não das conversas (os `.db-wal` aparecem numa linha separada). Os brutos são compartilhados por todos os workers.

Exemplo: `python3 ferramentas/painel_pipeline.py --saldo-inicial 189.07 --teto 5 --worker quadro=/tmp/ia3d-quadro/relatorio.md,/tmp/ia3d-quadro/erro.log`

Sinais de atividade por worker: arquivos alterados no worktree, a pasta bruta do próprio worker (`manguinhos-argon-lab` → `/tmp/ia3d-argon-lab-bruto`; sem dono identificado, vale a mais recente de todas) e, no agy, a última chamada ao modelo no log do CLI que o processo mantém aberto. O `consumo*.json` do vigia de consumo não conta, porque é gravado a cada minuto mesmo com o worker parado; `--ignorar PADRAO` acrescenta outros.

Dois alertas cobrem a queda de VM de 17/10/2026, que passou despercebida: **SESSÃO SUMIU** (vermelho), quando a sessão que o prompt do worker manda criar (`new -s NOME`) já apareceu ativa e some com o worker vivo; e **nenhum arquivo novo** (amarelo), quando o worker passa `--sem-producao-min` minutos (padrão 15) sem produzir arquivo, mesmo com o modelo respondendo.
