# Gráfica rápida de Manguinhos

Dez peças na branch `codex/ia3d-grafica`, sem integração nas cenas. Medidas, sementes, prompts, escolhas e avaliações em `grafica.json`. A samambaia nova também substitui o GLB do laboratório.

## Reprodução

Execute os comandos locais na raiz do repositório. `grafica_colab.py` usa OAuth2 e a sessão exclusiva `ia3d-codex`; não o use para sessões alheias.

1. Confira `colab --auth=oauth2 usage`, crie `colab --auth=oauth2 new -s ia3d-codex --gpu L4` e inicie `python ferramentas/ia3d/grafica_colab.py vigiar --saldo-inicial SALDO`. O vigia consulta o saldo a cada minuto e encerra a sessão em 10 CU; teto do brief: 12 CU.
2. Envie com `python ferramentas/ia3d/grafica_colab.py enviar ARQUIVOS...`: `preparar_colab.py`, `preparar_laboratorio_vm.py`, `grafica.json`, `pecas.json`, `gerar_imagens.py`, `gerar_imagens_grafica.py`, `preparar_arte_grafica.py`, `produzir_grafica_vm.py`, `grafica_blender.py`, `laboratorio_blender.py`, `moveis_blender.py`, `moveis_sede_blender.py`, `finalizar_blender.py`, `finalizar_grafica_vm.py`, `banqueta_grafica_vm.py`, `gerar_3d.py`, `folha_grafica_blender.py`, `empacotar_grafica.py` e o caminho absoluto de `game/fontes/AdwaitaSans-Regular.ttf`. Os arquivos ficam diretamente em `/content/`.
3. Rode `python ferramentas/ia3d/grafica_colab.py rodar preparar_laboratorio_vm.py --sistema`. O preparador existente instala Python 3.11/Torch 2.6 cu124, revisões fixadas de TRELLIS/FlexiCubes e Blender 5.2.2 oficial com SHA-256 conferido. O download usa User-Agent. Depois rode `produzir_grafica_vm.py --sistema` pelo mesmo controlador. Ele espera o marcador de preparação, gera arte Pillow, três referências FLUX e nove procedurais. O manifesto `pecas.json` é necessário ao importador FLUX original, embora suas peças não sejam geradas.
4. Baixe `/content/ia3d/grafica/cadeira_balcao_candidatas.jpg`, escolha visualmente e registre `flux.cadeira_balcao.escolha.seed` em `grafica.json`. Reenvie o manifesto e rode `banqueta_grafica_vm.py --sistema`. O script registra cada chamada antes de executá-la, inclusive erros; no máximo duas chamadas TRELLIS. A primeira tentativa tecnicamente concluída precisa de revisão visual. Só se a tentativa 0 tiver sido rejeitada e a 1 ainda não tiver sido consumida, use `--args --repetir`. Após duas rejeições, use `--args --procedural`. O desgaste não entra no prompt.
5. Revise os PNGs em `/content/saida_grafica/previas/`. Alterações procedurais usam `finalizar_grafica_vm.py --sistema --args NOME...`; o manifesto da VM registra a entrada TRELLIS escolhida. `grafica_colab.py log SCRIPT` baixa o log pela API de arquivos. Após timeout, confira arquivos e log antes de relançar. Reinicie o kernel somente após confirmar que não há job ativo dependente dele.
6. Rode `folha_grafica_blender.py --blender`, depois `empacotar_grafica.py --sistema`. Baixe `/content/grafica_entrega.tar.gz` e copie `modelos/`, `previas/` e `entradas/` para os diretórios correspondentes no repositório. Copie a samambaia também para `game/assets/modelos/ia/laboratorio/`. Rode `python ferramentas/ia3d/rotular_grafica.py` e `python ferramentas/ia3d/verificar_grafica.py`.
7. Encerre com `colab --auth=oauth2 stop -s ia3d-codex`, confira `colab --auth=oauth2 sessions` e `colab --auth=oauth2 usage`; registre saldo final e duração.

## Construção e contrato

O gerador importa o bake, normalização e importador TRELLIS de `laboratorio_blender.py`, as primitivas/UV/estúdio de `moveis_sede_blender.py` e o exportador de `moveis_blender.py`. Não requer novos pacotes no jogo. Bordas, manchas, riscos e AO são assados em cor; metallic 0, texturas 1024². Origem no centro da base, frente +Z glTF, escala 1 e medidas em metros. O cartaz tem espessura definida de 2 mm; o brief fixa apenas largura e altura.

Na banqueta, a tentativa TRELLIS 0 duplicou as pernas. O gerador conserva o assento macio, fecha seu corte inferior e substitui a estrutura por quatro pernas e quatro apoios procedurais. Houve uma chamada TRELLIS; não foi necessária uma segunda para repetir o problema de peças finas. A imagem rejeitada da estrutura original permanece em `entradas/grafica/rejeitadas/`.

A samambaia usa 20 frondes curvas, 48 pinas por fronde, lâminas lanceoladas com recortes e nervura em relevo. Não usa cartões com transparência: o vazio entre pinas existe na malha. O vaso recebe desgaste; folhas preservam tons verdes. A fonte Adwaita Sans já pertence ao repositório e só é rasterizada na arte, sem embutir o TTF nos GLBs.

O verificador lê o GLB final e aplica a hierarquia de nós: medidas ±5%, base zero, centro X/Z, escala 1, metallic 0, UV/normais, texturas embutidas 1024² e menos de 10 mil triângulos. A revisão visual usa frente, três-quartos, vista alta e folha conjunta na mesma escala. Isso não mede desempenho na RX 580.
