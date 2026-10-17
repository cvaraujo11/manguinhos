# Pipeline de peças 3D com IA (Colab)

Contexto para qualquer LLM que continue este trabalho em outro chat. Leia também `CLAUDE.md`, `docs/LORE.md` e `docs/IDENTIDADE_VISUAL.md`.

Atualizado em 17/10/2026, depois das quatro levas. Status de cada parte marcado como **feito**, **em andamento** ou **planejado**.

## 1. Objetivo

Gerar props 3D realistas (interiores cariocas no padrão IT Specialist Simulator) para o jogo Godot 4.7 .NET em `game/`, sem modelar à mão. Já foram feitas quatro levas (seção 6): 41 peças, e o quarto e a sede da Guanabara Jr. não usam mais nenhum modelo do Kenney.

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
- **Tempo medido na L4:** cerca de 1 minuto de TRELLIS por peça, e cerca de 12 minutos de FLUX para 8 peças × 3 candidatas. A instalação do ambiente do zero leva uns 4 minutos (seção 5). A finalização no Blender da VM leva de 8 a 15 s por peça (seção 5b).

## 3. Onde está o código (feito, na `main`)

- Scripts em `ferramentas/ia3d/`. O `LEIAME.md` descreve o fluxo das levas 1 a 3, e o `LEIAME_sede.md` o da leva da sede (scripts com sufixo `_sede`).
- Peças, prompts, seeds, medidas e avaliações: `pecas.json` (leva 1), `pecas_quarto.json`, `moveis_quarto.json` e `moveis_sede.json`.
- Modelos em `game/assets/modelos/ia/` (leva 1), `ia/quarto/`, `ia/moveis/` e `ia/sede/`, cada pasta com o seu `LICENCAS.md`.
- Prévias e comparações lado a lado com o Kenney em `ferramentas/ia3d/previas/{quarto,moveis,sede}/`.
- Integração no jogo: `game/cenas/Quarto.tscn`, `game/scripts/MontagemQuarto.cs` (`CriarParedesEObjetosDeIa`) e `game/scripts/poc/SalaGuanabaraJr.cs`.
- Scripts principais: `preparar_colab.py` (venv e revisões fixadas), `gerar_imagens*.py` (FLUX), `lote_3d.py` e `repetir_3d.py` (TRELLIS), `finalizar_blender.py` e `finalizar_vm.py` (Blender na VM), `moveis_blender.py` e `moveis_sede_blender.py` (móveis procedurais), `lancar_colab.py` (envia e roda em segundo plano), `medir_kenney.py` e `verificar_moveis.py` (medidas e conferência).
- Os brutos baixados da VM ficam em `/tmp/ia3d-*-bruto/`, que é temporário.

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

## 5b. Blender no Colab (feito em 17/10)

**Decisão do usuário:** a finalização no Blender (`finalizar_blender.py`: escala, orientação, metallic 0, variante estilizada, prévias) passa a rodar na VM do Colab, não no PC local.

**Motivo:** na primeira leva, o gargalo foi o Blender local. Ele rodou com renderização por software (`LIBGL_ALWAYS_SOFTWARE`) no Athlon 240GE, uma peça por vez, com 4 prévias EEVEE cada. Enquanto isso a L4 ficou ociosa: o lote inteiro gastou cerca de 1 CU, uns 40 minutos de GPU, contra mais de 1 hora de trabalho total. Na VM, o Blender roda sem tela e renderiza na GPU.

**Resultado medido:**
- o Blender 5.2 LTS instala na VM em `/content/blender` em cerca de 30 s;
- as prévias saem em Cycles OptiX na L4;
- a finalização leva de 13 a 15 s por peça 3D e de 8 a 9 s por peça de parede;
- o PC baixa só os `.glb` e as prévias.

No Athlon, cada peça levava minutos.

**Alternativa registrada e não adotada:** existe acesso a VMs grandes pela CLI da IBM Cloud. Não entrou na pipeline porque o Colab resolve o gargalo sem conta, credenciais ou CLI nova. Reavaliar a IBM se:
- o Colab negar GPU;
- forem necessárias sessões de várias horas, para lotes de dezenas de peças;
- os créditos da IBM tiverem prazo para vencer.

## 6. Levas feitas (todas na `main`)

| Leva | Peças | Método | Gasto | Resultado |
|---|---|---|---|---|
| 1. Sala da Guanabara Jr. | 8 | FLUX → TRELLIS, Blender local | 2,26 CU | 5 boas, 2 com ressalva (cadeira e gabinete), ventilador reprovado |
| 2. Itens do quarto | 11 | 5 de parede sem TRELLIS, 6 com TRELLIS, Blender na VM | 2,03 CU | Todas as de parede boas; ventilador de mesa refeito de forma procedural |
| 3. Móveis do quarto | 9 (+1 alternativa) | procedural + texturas FLUX | cerca de 1,6 CU | Boas, exceto o mouse ("ovo") e a estante com manchas de nuvem |
| 4. Móveis da sede | 12 | 9 procedurais, 3 com TRELLIS | cerca de 1,7 CU | Boas; frigobar bege demais, mesa de reunião genérica |

- **Gasto total:** 7,65 CU de 198,50, com saldo de 190,85 em 17/10. Cada leva teve teto de 15 CU, ou de 60 na primeira, e nenhuma passou de 2,3.
- **Pendente:** as mesas e cadeiras da sede herdaram a altura do Kenney (mesa de 67 cm, cadeira fixa de 35 cm) e ficam baixas ao lado da cadeira giratória.
- **Pendente:** o ventilador de mesa do quarto não foi colocado, porque o ventilador de coluna procedural já gira.
- **Prova:** os pôsteres das bandas e a bandeira do Botafogo estão marcados como "só para prova" no `LICENCAS.md`. Não vão para a versão vendida sem licença.

## 6b. O que deu certo e por quê

1. **Escolher o método pela forma da peça.**
   - O TRELLIS reconstrói a partir de uma imagem só, sem medida exata. Peças finas (grade, antena, pernas) derretem, e retângulos saem tortos.
   - Os procedurais no Blender acertam a medida com desvio de até 0,2%. A IA entra só na textura (FLUX) e nas formas orgânicas (planta, cabideiro com casaco, cadeira de plástico).
   - Regra: retangular é procedural; orgânico ou macio vai pelo TRELLIS; peça plana de parede é uma imagem num plano.
2. **Contrato de encaixe definido antes de gerar.**
   - Cada peça foi medida no lugar onde entra no jogo: bounds do glb com os transforms dos nós, vezes a escala usada na cena.
   - O contrato: origem no centro da base, frente em +Z e escala 1.
   - Por isso a troca dos 21 móveis nas duas cenas foi mecânica: mudou o caminho, a posição veio do JSON, e nada precisou de ajuste fino. Os JSON das telas (`*_tela.json`) também deram o marcador do monitor pronto.
3. **Desgaste feito no bake, não pedido no prompt.**
   - O FLUX schnell entrega superfícies limpas. O desgaste que convence vem do shader de bake: bordas lascadas por Bevel, sujeira por AO, manchas e ferrugem.
   - É isso que tira o ar de "catálogo de loja".
4. **Contornos e textos sem IA.**
   - O mapa usa a malha do IBGE, a bandeira é procedural com as proporções oficiais e os títulos dos pôsteres foram escritos com Pillow.
   - Assim o texto sai legível, a forma sai certa e a origem de cada elemento fica registrada.
   - A IA ficou só com a arte de fundo, que é onde ela é boa.
5. **Blender e GPU na mesma VM.**
   - O gargalo da leva 1 era o vaivém com o Athlon.
   - Com tudo na L4, o tempo de GPU passou a ser trabalho, não espera.
6. **Agentes em paralelo sem conflito.**
   - Cada agente teve worktree, branch, sessão do Colab, pasta de saída e sufixo de scripts próprios.
   - Os dois rodaram ao mesmo tempo e o merge foi um fast-forward, sem nenhum conflito.
7. **Comparação lado a lado com o Kenney, na mesma escala.**
   - A revisão visual das 21 peças coube em duas folhas de imagem.
   - Erros de proporção aparecem antes de entrar no jogo.

O que não funcionou:
- `colab drivemount`;
- cache no Drive (não compensa);
- TRELLIS para retângulos, grades, vidro transparente e livros (fundem num bloco);
- copiar medidas irreais do Kenney sem questionar.

## 7. Regras para quem continuar

- Não faça push nem PR sem perguntar ao usuário. Commits pequenos, em português.
- Sempre `colab stop` e depois confira com `colab sessions`.
- Cada peça nova vai para o JSON da leva, com medidas reais em metros, método (procedural, TRELLIS ou parede), prompt em inglês com fundo branco, sem texto nem marca, e o que importa nos primeiros 77 tokens, porque o CLIP corta o resto.
- Para trocar um modelo existente, meça o tamanho efetivo dele na cena primeiro e gere com origem no centro da base, frente em +Z e escala 1. Questione medidas irreais antes de copiar.
- Agentes em paralelo: worktree, branch, sessão do Colab e pasta de saída separados, teto de CU por agente e `colab stop` só da própria sessão.
- Registre a licença de cada modelo usado em `game/assets/modelos/ia/LICENCAS.md`.
- Visual: sem SDFGI, 60 FPS em 1080p numa RX 580. Mantenha as malhas leves: abaixo de 10 mil triângulos, com textura de 1024 px (2048 só nos móveis grandes).
