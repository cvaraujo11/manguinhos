# Chamados do laboratório do Colégio Imperial (M3)

Oito peças na branch `ia3d-argon-lab`, em `/home/eu/Documentos/GitHub/manguinhos-argon-lab`, sem integração nas cenas ou scripts do jogo. Medidas, prompts, sementes, escolhas, triângulos e faces de encosto em `chamados_lab.json`. Modelos finais em `game/assets/modelos/ia/laboratorio/chamados/`; prévias e verificação em `ferramentas/ia3d/previas/chamados_lab/`; brutos em `/tmp/ia3d-argon-lab-bruto/`.

## Reprodução

Execute os comandos na raiz do repositório. O controlador `chamados_colab.py` usa sempre `--auth=oauth2` e a sessão exclusiva `ia3d-argon-lab`, sem interferir na sessão `ia3d-argon`.

1. Confira `colab --auth=oauth2 usage`, crie a sessão `colab --auth=oauth2 new -s ia3d-argon-lab --gpu L4` e monitore o consumo com `python3 ferramentas/ia3d/chamados_colab.py vigiar --saldo-inicial SALDO` (para em 10 CU; teto de 12 CU).
2. Envie com `python3 ferramentas/ia3d/chamados_colab.py enviar ARQUIVOS...`: `preparar_colab.py`, `preparar_laboratorio_vm.py`, `chamados_lab.json`, `pecas.json`, `gerar_imagens.py`, `gerar_imagens_chamados.py`, `preparar_texturas_sede.py`, `preparar_arte_chamados.py`, `produzir_chamados_vm.py`, `chamados_blender.py`, `laboratorio_blender.py`, `moveis_blender.py`, `moveis_sede_blender.py`, `finalizar_blender.py`, `finalizar_chamados_vm.py`, `trellis_chamados_vm.py`, `gerar_3d.py`, `folha_chamados_blender.py`, `empacotar_chamados.py`, `game/fontes/AdwaitaSans-Regular.ttf` e `game/assets/modelos/ia/laboratorio/gabinete_preto_antigo.glb`.
3. Rode `python3 ferramentas/ia3d/chamados_colab.py rodar preparar_laboratorio_vm.py --sistema` e em seguida `python3 ferramentas/ia3d/chamados_colab.py rodar produzir_chamados_vm.py --sistema`. O script aguarda a instalação do ambiente isolado e do Blender 5.2.2 LTS, gera as candidatas FLUX (`plastico_bege`, `kit_crimpagem`, `patch_cord_enrolado`), prepara as artes em Pillow e constrói/assa as seis peças geométricas (`ponto_acesso_teto`, `projetor_teto`, `tela_projecao`, `caixa_ferramentas`, `caixa_cabo_rede`, `hd_sata_avulso`).
4. Inspecione `/content/ia3d/chamados_lab/*_candidatas.jpg`, registre as sementes escolhidas em `chamados_lab.json` e execute `python3 ferramentas/ia3d/chamados_colab.py rodar trellis_chamados_vm.py --sistema`. O script faz até duas tentativas no TRELLIS por peça (`--tentativa 0` e `--tentativa 1`) e, se ambas falharem visualmente (fusão de peças ou placa de piso), finaliza com a reserva procedural (`--procedural`).
5. Rode `python3 ferramentas/ia3d/chamados_colab.py rodar folha_chamados_blender.py --blender` e depois `python3 ferramentas/ia3d/chamados_colab.py rodar empacotar_chamados.py --sistema`. Baixe `/content/chamados_entrega.tar.gz`, extraia os brutos em `/tmp/ia3d-argon-lab-bruto/`, copie os `.glb` para `game/assets/modelos/ia/laboratorio/chamados/` e as prévias para `ferramentas/ia3d/previas/chamados_lab/`.
6. Rode `python3 ferramentas/ia3d/rotular_chamados.py`, `python3 ferramentas/ia3d/verificar_chamados_lab.py` e `godot --headless --path game --import`.
7. Encerre a sessão com `colab --auth=oauth2 stop -s ia3d-argon-lab` e confirme com `colab --auth=oauth2 sessions` e `colab --auth=oauth2 usage`.

## Scripts criados (`*_chamados*`)

- `chamados_colab.py`: controlador de upload, execução em segundo plano, leitura de log e vigia de saldo na sessão `ia3d-argon-lab`.
- `gerar_imagens_chamados.py`: geração das candidatas FLUX.1-schnell (sem desgaste no prompt).
- `preparar_arte_chamados.py`: correção de iluminação da textura FLUX e criação das etiquetas e painéis em Pillow com `Adwaita Sans`.
- `chamados_blender.py`: construção procedural e importação/decimação TRELLIS das 8 peças, bake de desgaste em Cycles OptiX (variação de cor, Bevel nas bordas, manchas, riscos e AO), garantia de metallic 0, origem no centro da base, frente +Z e limite de triângulos (≤ 2.000 nas peças pequenas e ≤ 5.000 nas maiores).
- `finalizar_chamados_vm.py`: execução em lote do Blender na VM com logs por peça.
- `produzir_chamados_vm.py`: fila automatizada de FLUX, Pillow e finalização das peças procedurais.
- `trellis_chamados_vm.py`: execução controlada de até 2 tentativas TRELLIS para `kit_crimpagem` e `patch_cord_enrolado`, com reserva procedural.
- `folha_chamados_blender.py` e `rotular_chamados.py`: folha conjunta na mesma escala métrica com `gabinete_preto_antigo.glb` de referência e folha de detalhes.
- `empacotar_chamados.py`: empacotamento dos modelos, prévias e proveniência da VM.
- `verificar_chamados_lab.py`: validação completa dos 8 GLBs finais com transformações de nós aplicadas.

## Retomada

- A sessão original `ia3d-argon-lab` caiu às 16h15 durante a segunda tentativa do TRELLIS, antes do download dos GLBs das 6 peças procedurais (ficaram salvas em `/tmp/ia3d-argon-lab-bruto/` as candidatas FLUX, as prévias parciais e as prévias reprovadas da tentativa 0 do TRELLIS).
- `chamados_colab.py`: limite de parada automática do vigia reduzido de `10 CU` para `6 CU` na retomada (`gasto >= 6`).
- `kit_crimpagem` e `patch_cord_enrolado` seguem direto para a reserva procedural (`trellis_chamados_vm.py --procedural`), pois as duas tentativas de TRELLIS já foram consumidas (tentativa 0 reprovada por malha fundida/rasgada; tentativa 1 interrompida pela queda da VM).
- Download incremental após o lote das 6 procedurais e novamente após as 2 reservas procedurais e a folha conjunta, evitando perda caso a VM oscile.
