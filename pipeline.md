# Pipeline de peças 3D com IA (Colab + Google Drive)

Contexto para qualquer LLM que continue este trabalho em outro chat. Leia também `CLAUDE.md`, `docs/LORE.md` e `docs/IDENTIDADE_VISUAL.md`.

Atualizado em 17/10/2026. Status de cada parte marcado como **feito**, **em andamento** ou **planejado**.

## 1. Objetivo

Gerar props 3D realistas (interiores cariocas no padrão IT Specialist Simulator) para o jogo Godot 4.7 .NET em `game/`, sem modelar à mão. Primeira leva: 8 peças para a POC da sala da Guanabara Jr.

Peças retangulares simples (quadro, placas, prateleiras) saem melhor feitas à mão no Blender (`ferramentas/blender/pecas_cariocas.py`). A IA rende mais em formas orgânicas ou complexas (planta, mochila, cadeira).

## 2. Fluxo

```
prompt (pecas.json) → FLUX.1-schnell (3 candidatas por peça, PNG fundo branco)
  → escolha visual → TRELLIS (imagem → malha texturizada .glb)
  → Blender 5.2 headless (escala real, orientação, origem no chão, metallic=0)
  → game/assets/modelos/ia/<peca>.glb e <peca>_estilizada.glb (textura quantizada em até 12 cores)
  → prévias + LICENCAS.md
```

- **Licenças:** FLUX.1-schnell é Apache 2.0, TRELLIS é MIT, então ambos servem para uso comercial. Evitar Hunyuan3D-2: a licença exclui UE, Reino Unido e Coreia do Sul.
- **Tempo medido na L4:** cerca de 1 minuto de TRELLIS por peça, e cerca de 12 minutos de FLUX para 8 peças × 3 candidatas. A instalação do ambiente do zero leva uns 20 minutos e é o gargalo.

## 3. Onde está o código (em andamento)

- Os scripts estão em `ferramentas/ia3d/` na branch `ia3d-pecas`, worktree `/home/eu/Documentos/GitHub/manguinhos-ia3d`. A branch foi criada a partir de `poc-sala-guanabara-jr` e ainda não foi mergeada.
- O `LEIAME.md` da pasta descreve a ordem de execução.
- Arquivos principais:
  - `preparar_colab.py`: cria um venv isolado em `/content/ia3d-env` e fixa as revisões do TRELLIS e do FlexiCubes.
  - `gerar_imagens.py`: FLUX pelo espelho `Niansuh/FLUX.1-schnell`, com revisão fixada.
  - `gerar_3d.py`, `lote_3d.py` e `repetir_3d.py`: TRELLIS, com no máximo 2 tentativas por peça.
  - `finalizar_blender.py`, `quantizar.py` e `verificar_entregas.py`: o lado local.
  - `vigiar_consumo.py`: registra o saldo em `consumo.json` e desliga a VM se o gasto passar de 55 CU ou a sessão de 3 horas.
- Os arquivos brutos baixados da VM ficam em `/tmp/ia3d-bruto/`, que é temporário.

## 4. Colab CLI

```bash
colab usage                       # saldo e taxa. L4 = 1,54 CU/h (medido)
colab new -s NOME --gpu L4        # GPUs: T4, L4, G4, A100, H100
colab drivemount -s NOME          # monta o Google Drive em /content/drive
colab upload -s NOME local remoto
colab exec -s NOME -f script.py --timeout 3600
colab download -s NOME remoto local
colab restart-kernel -s NOME
colab sessions                    # confira que nada ficou ligado
colab stop -s NOME                # SEMPRE ao terminar
```

Pegadinhas já vistas:
- O `exec` pode estourar o timeout com o job já concluído. Antes de rodar de novo, tente `download` da saída.
- Rode jobs longos em segundo plano na VM, gravando em log, e consulte o log.
- numpy desalinhado após instalar dependências: resolve com `restart-kernel`.
- O transformers 5 quebra o DINOv2. Fixe `transformers>=4.48,<5`, `diffusers==0.35.2` e `huggingface-hub<1`.
- Um glTF sem `metallicFactor` aparece preto no Godot. O Blender precisa gravar metallic 0.
- Os glb do Kenney e os da IA têm transforms nos nós: meça no Godot percorrendo a hierarquia, não pelos vértices crus.

## 5. Cache no Google Drive (medido em 17/10: não compensa)

Medição numa L4 nova:
- venv completo com `preparar_colab.py`: 46 s;
- pesos do FLUX (34 GB, a cerca de 300 MB/s): 91 s;
- TRELLIS: 8 s;
- DINOv2: 25 s;
- u2net: 60 s.

Total: uns 4 minutos do zero. Restaurar 44 GB do Drive seria mais lento que isso. Os "20 minutos" da primeira leva eram o worker depurando, não a instalação. Para preparar uma VM nova, rode `preparar_colab.py` e depois um aquecimento que baixa os pesos.

O `colab drivemount` falhou 3 vezes (`mount failed`, timeout de 120 s). O acesso ao Drive funciona pelo rclone: remoto `gdrive:`, configurado no PC local, com a pasta `gdrive:manguinhos-ia3d/` criada. Use o Drive só para guardar resultados.

Plano original, mantido só como registro:

O objetivo é que uma VM nova fique pronta em poucos minutos, em vez de uns 20. O Colab não tem snapshot de VM, então o cache vai para o Drive, que tem 2 TB disponíveis.

1. `colab new -s cache --gpu L4` e depois `colab drivemount -s cache`. Na primeira vez pode pedir autorização no navegador, e quem clica é o usuário.
2. Rodar `preparar_colab.py` e baixar os pesos do FLUX e do TRELLIS.
3. Gravar em `/content/drive/MyDrive/manguinhos-ia3d/`:
   - `ia3d-env.tar` (o venv);
   - `hf-cache.tar` (`~/.cache/huggingface`);
   - `trellis.tar` (o repositório clonado);
   - `VERSOES.txt` com as revisões, a versão do CUDA e a do Python.
4. Para restaurar numa VM nova: `drivemount`, descompactar em `/content` (disco local, não rode direto do Drive) e apontar `HF_HOME` para o cache.
5. Medir o tempo da restauração e anotar aqui.
6. O cache invalida quando o Colab trocar a imagem base (CUDA ou Python). Se a restauração quebrar, recrie o cache pelo passo 2.

## 5b. Blender no Colab (decidido em 17/10, em andamento)

**Decisão do usuário:** a finalização no Blender (`finalizar_blender.py`: escala, orientação, metallic 0, variante estilizada, prévias) passa a rodar na VM do Colab, não no PC local.

**Motivo:** na primeira leva, o gargalo foi o Blender local. Ele rodou com renderização por software (`LIBGL_ALWAYS_SOFTWARE`) no Athlon 240GE, uma peça por vez, com 4 prévias EEVEE cada. Enquanto isso a L4 ficou ociosa: o lote inteiro gastou cerca de 1 CU, uns 40 minutos de GPU, contra mais de 1 hora de trabalho total. Na VM, o Blender roda sem tela e renderiza na GPU.

**Plano:**
1. Instalar o Blender 5.2 LTS (Linux x64) na VM, em `/content/blender`.
2. Rodar `finalizar_blender.py` na VM, com as prévias em Cycles na GPU (CUDA/OptiX), em vez de EEVEE por software.
3. Baixar para o PC só os `.glb` finais e os PNG das prévias.

**Alternativa registrada e não adotada:** existe acesso a VMs grandes pela CLI da IBM Cloud. Não entrou na pipeline porque o Colab resolve o gargalo sem conta, credenciais ou CLI nova. Reavaliar a IBM se:
- o Colab negar GPU;
- forem necessárias sessões de várias horas, para lotes de dezenas de peças;
- os créditos da IBM tiverem prazo para vencer.

## 6. Estado da primeira leva (em andamento)

| Peça | Status | Observação |
|---|---|---|
| mochila | boa | |
| espada_sao_jorge | boa | planta no vaso de barro |
| cadeira_plastico | aceitável | branca e muito lisa |
| carteira_formica | aceitável | prancheta na frente, deveria ficar do lado |
| gabinete_bege | corrigindo | saiu deitado (orientação) |
| quadro_verde | ruim | refazer à mão no Blender |
| ventilador_coluna, caixa_som_festa | pendentes | |

Gasto até a última conferência: 0,56 CU de 198,50. Teto do lote: 60 CU.

## 7. Regras para quem continuar

- Não faça push nem PR sem perguntar ao usuário. Commits pequenos, em português.
- Sempre `colab stop` e depois confira com `colab sessions`.
- Cada peça nova vai para `ferramentas/ia3d/pecas.json`, com altura real em metros e um prompt em inglês com fundo branco, sem texto nem marca.
- Registre a licença de cada modelo usado em `game/assets/modelos/ia/LICENCAS.md`.
- Visual: sem SDFGI, 60 FPS em 1080p numa RX 580. Mantenha as malhas leves; os glb atuais têm de 200 a 700 KB.
