# Laboratório do Colégio Imperial

Leva isolada da branch `codex/ia3d-laboratorio`. Brief, medidas, prompts, sementes, escolhas e avaliações em `laboratorio.json`. Modelos em `game/assets/modelos/ia/laboratorio/`; prévias e verificação em `previas/laboratorio/`. Não integra as peças no jogo.

Nos passos abaixo, `laboratorio_colab.py ...` abrevia `python3 ferramentas/ia3d/laboratorio_colab.py ...`, executado na raiz do repositório.

## Reproduzir

1. Confira `colab --auth=oauth2 usage` e crie a própria sessão: `colab --auth=oauth2 new -s ia3d-codex --gpu L4`. O controlador `laboratorio_colab.py` sempre usa esse nome e OAuth2. Nunca o use para encerrar sessões alheias. Rode `python3 ferramentas/ia3d/laboratorio_colab.py vigiar --saldo-inicial SALDO` em um processo à parte; ele consulta o saldo a cada minuto e encerra a sessão em 8 CU.
2. Envie `preparar_colab.py`, `preparar_laboratorio_vm.py`, `laboratorio.json`, `pecas.json`, `gerar_imagens.py` e `gerar_imagens_laboratorio.py` usando `laboratorio_colab.py enviar ARQUIVOS...`. Execute `laboratorio_colab.py rodar preparar_laboratorio_vm.py --sistema`. A instalação usa Python 3.11, Torch 2.6/cu124 e as revisões fixadas no preparador original. O Blender é o 5.2.2 LTS; o download oficial precisa do cabeçalho User-Agent indicado no script. Aguarde o marcador no log e reinicie o kernel.
3. Execute `laboratorio_colab.py rodar gerar_imagens_laboratorio.py`. Os prompts não pedem desgaste. Confira as três candidatas de cada entrada e o `flux.json`. As escolhas desta entrega estão em `entradas/laboratorio/escolhas_tentativa0.json` e `laboratorio.json`.
4. Envie `gerar_3d.py`, `lote_3d.py`, `repetir_3d.py` e as escolhas; copie o JSON para `/content/ia3d/escolhas.json` e crie as pastas das duas peças. Rode `lote_3d.py`. Ele faz até duas tentativas. `repetir_3d.py` serve apenas à segunda tentativa visual, se a primeira concluiu mas foi rejeitada. Nunca faça uma terceira; use a reserva procedural implementada em `laboratorio_blender.py`.
5. Envie `preparar_texturas_sede.py` e `preparar_arte_laboratorio.py`; rode o segundo com o seed da fórmica escolhida. As artes do quadro e do patrimônio são próprias, feitas em Pillow; a fórmica reaproveita a correção de iluminação da sede.
6. Envie `moveis_blender.py`, `moveis_sede_blender.py`, `finalizar_blender.py`, `laboratorio_blender.py`, `finalizar_laboratorio_vm.py` e `folha_laboratorio_blender.py`. Rode `finalizar_laboratorio_vm.py` com o Python do sistema. O gerador importa os dois construtores existentes, aplica as medidas do brief, assa desgaste em Cycles OptiX e exporta o atlas final. A tela e os LEDs têm materiais próprios; só os LEDs emitem luz.
7. Rode `laboratorio_colab.py rodar folha_laboratorio_blender.py --blender`. Envie e execute `empacotar_laboratorio.py`; baixe `/content/laboratorio_entrega.tar.gz`. Copie `modelos/`, `previas/` e `entradas/` para suas pastas no repositório. Rode `rotular_laboratorio.py` e `verificar_laboratorio.py` localmente. Este último aplica as transformações dos nós do glTF e exige o contrato completo, inclusive diagonal de 17 polegadas e razão 4:3 da tela.
8. Ao terminar: `colab --auth=oauth2 stop -s ia3d-codex`, `colab --auth=oauth2 sessions` e `colab --auth=oauth2 usage`. Registre saldo final e duração.

`laboratorio_colab.py log SCRIPT` baixa o arquivo de log pela API de arquivos: não depende de uma nova execução no kernel. Se um comando expirar, confira log e arquivos antes de repetir.

## Encaixe

L×A×P sempre em metros, frente +Z do glTF, origem no centro da base, escala 1. A espessura do quadro, ausente no brief, foi definida em 6 cm incluindo a bandeja. O arquivo `monitor_lcd_17_tela.json` descreve o centro, a normal e a área visível da tela, sem posições de cenas do jogo.

O desgaste é assado em cor: bordas via Bevel, manchas e riscos por ruído, sujeira via AO, ferrugem pontual no aço. Não requer shader extra em tempo de execução. A validação dos assets não mede FPS na RX 580.
