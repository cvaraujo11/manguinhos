# Móveis da sede da Guanabara Jr. (leva `_sede`)

Troca os 12 móveis do Kenney exclusivos de `game/scripts/poc/SalaGuanabaraJr.cs` por peças realistas, gastas e baratas. Só gera assets em `game/assets/modelos/ia/sede/`; não integra nada na cena. Não altera o `LEIAME.md` nem os scripts da leva anterior: tudo aqui tem o sufixo `_sede`, ou é arquivo novo.

Medidas, prompts, seeds, método, avaliação e problemas de cada peça: `moveis_sede.json`. Prévias e comparações lado a lado com o Kenney (mesma câmera, Kenney à esquerda na escala do jogo, peça nova à direita em escala 1): `previas/sede/`. Entradas escolhidas (imagens, texturas, JSON de proveniência do TRELLIS): `entradas/sede/`.

## Medidas

O jogo coloca os modelos com `Colocar(...)`, que ancora o centro da caixa em x e z e a base em y, então a peça nova só precisa de origem no centro da base, frente em +Z do glTF e escala 1. O alvo de cada peça é o bounds do glb do Kenney (somando os transforms dos nós) vezes a escala do `Colocar` (1,75; 0,9 × 1,75 na caixa; 1 na lixeira). As medidas foram conferidas com o mesmo cálculo de `Medir()` em `godot --headless`: desvio máximo de 0,2% nos três eixos (tabela no relatório e em `moveis_sede.json`, campo `medidas_godot_LxAxP_m`). As medidas do Kenney vêm de peças a 1,75x que não são realistas (mesa de 0,67 m, cadeira fixa de 0,35 m, "caixinha" de som de 0,52 m); a decisão do brief foi manter o encaixe.

## Método por peça

- **Procedurais (9):** `moveis_sede_blender.py`. Geometria em caixas, cilindros, tubos e toros, ajustada por eixo ao alvo (correção típica abaixo de 5%); UV Smart; bake Cycles de COR com textura FLUX em projeção de caixa, manchas, riscos, ferrugem, borda lascada (nó Bevel) e sujeira (AO); um único material Principled com metallic 0; GLB com textura JPEG (2048 px nas peças grandes, 1024 nas demais).
- **TRELLIS (3):** FLUX → TRELLIS (`lote_3d.py`, `repetir_3d.py`) → `finalizar_blender_sede.py`, cópia do `finalizar_blender.py` com `--alvo L A P` (escala por eixo) e `--alargar-base D` (escala radial da base, usada no cabideiro). Variante `_estilizada` (12 cores) só para essas peças.

## Como repetir

1. `colab usage`; `colab new -s ia3d-sede --gpu L4`; `python3 ferramentas/ia3d/lancar_colab_sede.py preparar_colab.py --python sistema`; aguarde `/content/preparacao_ok` e rode `colab restart-kernel -s ia3d-sede`. Blender 5.2.2 na VM como no `LEIAME.md` (`/content/blender`).
2. Imagens: `lancar_colab_sede.py gerar_imagens_sede.py` (8 texturas × 2 e 4 peças × 3, a partir de `moveis_sede.json`) e `gerar_extras_sede.py` (segundas tentativas de `extras_sede.json`). Escolhas visuais em `moveis_sede.json`.
3. Texturas: `python3 ferramentas/ia3d/preparar_texturas_sede.py ENTRADA SAIDA` (recorte, remoção do gradiente de luz, emenda sem costura, 1024 px). As prontas estão em `entradas/sede/texturas/`; envie-as para `/content/texturas/`.
4. 3D: monte `/content/ia3d/escolhas.json` (formato do `LEIAME.md`) e rode `lote_3d.py`; segunda tentativa com `repetir_3d.py`.
5. Finalizar na VM: envie `moveis_sede_blender.py`, `moveis_sede.json`, `finalizar_blender_sede.py`, `finalizar_blender.py`, `finalizar_vm_sede.py`, `quantizar.py`, `tratar_textura.py`, `ajustes_sede.json`, `comparar_sede.py`, `comparar_vm_sede.py` e os 12 glb do Kenney (`/content/kenney/`); rode `python3 /content/finalizar_vm_sede.py /content/ajustes_sede.json [peças]` e depois `comparar_vm_sede.py`. Cerca de 15 s por peça na L4.
6. No PC: `python3 ferramentas/ia3d/rotular_previas_sede.py ferramentas/ia3d/previas/sede` (converte para JPEG e rotula as comparações). Copie os glb para `game/assets/modelos/ia/sede/` e rode `godot --headless --path game --import`.
7. `colab stop -s ia3d-sede` e confira com `colab sessions`.

`lancar_colab_sede.py SCRIPT [--python sistema|ambiente] [--extra ARQ] [--args ...]` envia o script e as dependências conhecidas e o roda em segundo plano, com log em `/content/<script>.log`.

## Armadilhas

- `colab exec` e `colab upload` travam de vez em quando por vários minutos (uma vez a conexão caiu: "Connection was lost"). Use `timeout` no shell e confirme pelo log antes de repetir; os jobs na VM seguem rodando.
- O `gerar_3d.py` só dá duas tentativas por peça; imagens novas para a segunda precisam entrar em `/content/ia3d/escolhas.json` antes do `repetir_3d.py`.
- O TRELLIS não faz vidro transparente: o jarro de vidro virou lata cinza rasgada, e só funcionou com vidro fosco leitoso.
- O CLIP do FLUX corta o prompt em 77 tokens; o fim (as listas de "no text, no logo") nem sempre chega. Os prompts põem o que importa no começo.
- O FLUX schnell devolve superfícies limpas demais: o desgaste vem do shader de bake, não do prompt.
