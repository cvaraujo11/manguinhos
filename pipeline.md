# Pipeline de peças 3D com IA (VM e Colab)

Contexto para qualquer LLM que continue este trabalho em outro chat. Leia também `CLAUDE.md`, `docs/LORE.md` e `docs/IDENTIDADE_VISUAL.md`.

Atualizado em 18/10/2026, com o ambiente de IA instalado na VM manguinhos. O histórico das seis levas no Colab permanece abaixo. Status de cada parte marcado como **feito**, **em andamento** ou **planejado**.

## Ambiente disponível na VM manguinhos (feito em 18/10)

A VM atual já tem o ambiente de produção de assets instalado. O fluxo pode ser executado nela, sem abrir uma sessão do Colab. As seções de Colab abaixo documentam as levas anteriores e continuam como alternativa; os tempos e custos medidos na L4 não são medições das L40S.

**Hardware consultado na VM:** 48 vCPUs Intel Xeon Sapphire Rapids, 236 GiB de RAM e duas NVIDIA L40S, cada uma com 44,39 GiB de VRAM reportados pelo PyTorch. Disco provisionado de 250 GiB, com cerca de 219 GiB livres nesta consulta. A memória das GPUs é separada: distribuir trabalho entre elas depende do script.

**Versões conferidas em 18/10:**

| Componente | Instalação / versão |
|---|---|
| Python isolado | `~/ia3d-env/bin/python` |
| PyTorch | `2.6.0+cu124`, CUDA 12.4, acesso confirmado às duas GPUs |
| xformers | `0.0.29.post3` |
| Diffusers | `0.35.2` |
| NVIDIA Warp | `1.18.0` |
| spconv | pacote `spconv-cu120`, versão `2.3.6` |
| Kaolin | `0.18.0` |
| TRELLIS | repositório em `~/TRELLIS` |
| Blender | `5.2.2 LTS`, executável em `/usr/local/bin/blender` |

O relatório de instalação fornecido pelo usuário registra TRELLIS, Warp, spconv e FlexiCubes/Kaolin inicializados e validados em `cuda:0` e `cuda:1`. A conferência deste documento verificou versões, diretórios e detecção CUDA; ainda não executou uma geração completa nem um bake para medir desempenho nesta VM. Pesos dos modelos, caminhos dos scripts e seleção da GPU devem ser conferidos antes do primeiro lote.

O alias `py-ia3d` está configurado no `~/.bashrc`. Para scripts e terminais que não carreguem aliases, use o caminho explícito:

```bash
~/ia3d-env/bin/python ferramentas/ia3d/SEU_SCRIPT.py
blender --background --python ferramentas/ia3d/SEU_SCRIPT_BLENDER.py
```

Os nomes acima são exemplos: escolha o script da leva e confira seus argumentos e caminhos. Os scripts antigos podem assumir `/content` ou transferência pelo Colab e precisam ser adaptados antes de rodar nesta VM. Não rode `preparar_colab.py` sobre o ambiente já instalado. Para uma execução que deva enxergar só uma GPU, defina `CUDA_VISIBLE_DEVICES=0` ou `1` no comando; a GPU escolhida passa a aparecer como `cuda:0` dentro daquele processo.

O hardware da VM acelera a produção; a meta do jogo continua sendo 60 FPS em 1080p numa RX 580, com os limites de malha e textura da seção 7. Não há nova geração, aprovação visual ou alteração de assets implícita na instalação do ambiente.

**Primeiro teste local realizado em 18/10:** referências FLUX do gabinete aberto, com duas rodadas de três imagens. A primeira preparação levou 763,92 s incluindo download; com cache, a rodada completa levou 48,84 s, sendo 12–14 s por imagem. Pico observado de 9,48 GiB na GPU 0, usando NF4 e CPU offload. A candidata 2 da revisão é recomendada para experimentar TRELLIS, com aprovação do usuário pendente; reconstrução e bake ainda não executados. [Comparação, limitações e medições](ferramentas/ia3d/previas/gabinete_vm/RELATORIO.md). Runner: `ferramentas/ia3d/testar_gabinete_vm.py`; configuração: `ferramentas/ia3d/gabinete_vm.json`.

## 1. Objetivo

Gerar props 3D realistas (interiores cariocas no padrão IT Specialist Simulator) para o jogo Godot 4.7 .NET em `game/`, sem modelar à mão. Já foram feitas seis levas (seção 6): 41 peças nas quatro primeiras, 7 no laboratório e 10 na gráfica. O quarto e a sede da Guanabara Jr. não usam mais nenhum modelo do Kenney.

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
- **Proposta, ainda não aplicada: colisão no Blender.** O Godot já gera LOD na importação, então LOD feito no Blender não traz ganho. O ganho está na colisão. Um objeto com sufixo `-colonly` vira só colisão no import do Godot, e `-convcolonly` faz o mesmo com uma malha convexa. Uma malha simples (caixa ou poucos polígonos) baratea física e raycast na RX 580. Nas peças grandes (mesas, bancadas, estantes, armários), o script do Blender exportaria junto um `NOME-colonly` em caixa.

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

## 4b. Acompanhar e conferir

As duas ferramentas abaixo entram na `main` junto com o M3.

- `ferramentas/ia3d/verificar_prontidao.py`: conferidor genérico de GLB. Mede medidas, triângulos, origem, metallic, textura e colisão. Uso: `python3 ferramentas/ia3d/verificar_prontidao.py PASTA...`
- `ferramentas/painel_pipeline.py`: painel de terminal com workers vivos, última atividade, saldo do Colab e alertas de trava e de VM ligada sem worker. Uso: `python3 ferramentas/painel_pipeline.py --saldo-inicial SALDO`

## 5. Cache no Google Drive (medido em 17/10: não compensa)

Medição numa L4 nova:
- venv completo com `preparar_colab.py`: 46 s;
- pesos do FLUX (34 GB, a cerca de 300 MB/s): 91 s;
- TRELLIS: 8 s;
- DINOv2: 25 s;
- u2net: 60 s.

Total: uns 4 minutos do zero. Restaurar 44 GB do Drive seria mais lento que isso. Os "20 minutos" da primeira leva eram o worker depurando, não a instalação. Hoje o Gemini 4 Argon (CLI `agy`) está sendo testado como worker no mesmo fluxo. Ainda não há conclusão. Para preparar uma VM nova, rode `preparar_colab.py` e depois um aquecimento que baixa os pesos.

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

## 6. Levas feitas (todas na `main`; 5 pelo PR #15 e 6 pelo PR #18)

| Leva | Peças | Método | Gasto | Resultado |
|---|---|---|---|---|
| 1. Sala da Guanabara Jr. | 8 | FLUX → TRELLIS, Blender local | 2,26 CU | 5 boas, 2 com ressalva (cadeira e gabinete), ventilador reprovado |
| 2. Itens do quarto | 11 | 5 de parede sem TRELLIS, 6 com TRELLIS, Blender na VM | 2,03 CU | Todas as de parede boas; ventilador de mesa refeito de forma procedural |
| 3. Móveis do quarto | 9 (+1 alternativa) | procedural + texturas FLUX | cerca de 1,6 CU | Boas, exceto o mouse ("ovo") e a estante com manchas de nuvem |
| 4. Móveis da sede | 12 | 9 procedurais, 3 com TRELLIS | cerca de 1,7 CU | Boas; frigobar bege demais, mesa de reunião genérica |
| 5. Laboratório do Colégio Imperial (Codex, PR #15) | 7 | procedural e plano; cadeira com 2 TRELLIS; samambaia procedural após 2 TRELLIS rejeitados | 1,15 CU | 7 de 7 no verificador; cadeira e samambaia com ressalva |
| 6. Gráfica rápida (Codex, PR #18) | 10 | procedural e plano; assento da cadeira com 1 TRELLIS, pernas procedurais | 0,63 CU | 10 de 10 no verificador; cadeira e samambaia com ressalva |

- **Gasto total:** 9,43 CU de 198,50, com saldo de 189,07 ao fim da gráfica. Cada leva teve teto de 15 CU, ou de 60 na primeira; as duas do Codex pediram 10 e 12 CU. Nenhuma passou de 2,3 CU.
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
8. **Verificador próprio por leva.**
   - `verificar_laboratorio.py` (7 de 7) e `verificar_grafica.py` (10 de 10) leem os GLB finais e aplicam a hierarquia dos nós. Conferem medidas, base na origem, escala 1, metallic 0, textura, triângulos e normais. No monitor, também a normal da tela e a diagonal de 17 polegadas.
   - Exit code 0 não basta. O relatório separa processo concluído de aprovação visual, e a aprovação fica no manifesto.
9. **Vigia de consumo que encerra a sessão.**
   - Um processo à parte consulta o saldo a cada minuto e para a sessão ao passar do limite: 8 CU no laboratório, 10 CU na gráfica.
   - Depois, `stop`, `sessions` e `usage` confirmam que nada ficou ligado. Cada agente usou a própria sessão, `ia3d-codex`.
10. **Reserva procedural depois de duas tentativas TRELLIS.**
   - A samambaia do laboratório teve duas tentativas, e as duas foram rejeitadas na vista, embora ambas tivessem exit code 0. A peça final é procedural, com 28 frondes.
   - A samambaia refeita na gráfica (commit `dc15b8a`) tem 9.480 triângulos, ainda abaixo do limite de 10 mil. Ela substituiu a do laboratório. O relatório do laboratório ainda diz 6.520.
   - O gerador da gráfica faz no máximo duas chamadas TRELLIS e registra cada uma antes de executar, inclusive as que dão erro.
11. **Desgaste ajustado ao tamanho da peça.**
   - O desgaste fica assado na cor. Os parâmetros da sede riscavam gabinetes pequenos, e o primeiro balcão da gráfica teve riscos longos demais.
   - Na gráfica, a máscara de uso virou marcas locais, e o tampo ganhou lascas pontuais.
12. **Método híbrido na mesma peça.**
   - A cadeira de balcão usa TRELLIS só no assento macio. As pernas e os apoios são procedurais.
   - A primeira tentativa do TRELLIS tinha duplicado as pernas, e a estrutura foi refeita à mão no Blender.
13. **Blender e envio de arquivos.**
   - O download oficial do Blender retornou 403 com urllib. Funcionou com requests e um User-Agent de navegador. O pacote tem SHA-256 fixado.
   - Scripts vão pela API de arquivos, sem `exec` só para extrair. Após timeout, confira log e arquivos antes de repetir. Reinicie o kernel só quando nenhum job depender dele.
   - Logs ganham nome próprio por execução. Duas finalizações concorrentes dividiram o mesmo resumo de tempos.
14. **Tempo.**
   - Laboratório: 48 min 43 s do início até a validação local, com a VM desligada. Gráfica: 29 min 12 s até o mesmo ponto, e 32 min 49 s até abrir o PR.
   - A primeira execução do Blender é a mais lenta. A bancada 2048 px levou 145 s, e o primeiro balcão, 169,5 s. As revisões seguintes ficaram entre 12 e 35 s.

O que não funcionou:
- `colab drivemount`;
- cache no Drive (não compensa);
- TRELLIS para retângulos, grades, vidro transparente, livros, folhagem fina e pernas de cadeira (fundem ou duplicam);
- copiar medidas irreais do Kenney sem questionar.

## 7. Regras para quem continuar

### Leva da casa na VM (18/10/2026, ainda sem commit)

Dez GLBs em `game/assets/modelos/ia/casa/`: nove procedurais no Blender e sofá FLUX → TRELLIS → Blender. Trinta referências FLUX (três por item), todas preservadas em `ferramentas/ia3d/entradas/casa/`. O sofá usou a seed FLUX 18110021 e uma chamada TRELLIS (tentativa 0, seed 81000), seguido de bake de estampa floral procedural. Os dez assets passaram no verificador técnico; a revisão visual do usuário está pendente. A cena experimental `Casa.tscn` usa os modelos e foi construída com três subagentes Luna a pedido do usuário. [Manifesto](ferramentas/ia3d/casa.json), [relatório e prévias](ferramentas/ia3d/previas/casa/RELATORIO.md), [documentação da casa](docs/casa/README.md).

### Regras gerais

- Não faça push nem PR sem perguntar ao usuário. Commits pequenos, em português.
- Quando usar Colab, sempre `colab stop` e depois confira com `colab sessions`. Essa regra não encerra a VM manguinhos.
- Cada peça nova vai para o JSON da leva, com medidas reais em metros, método (procedural, TRELLIS ou parede), prompt em inglês com fundo branco, sem texto nem marca, e o que importa nos primeiros 77 tokens, porque o CLIP corta o resto.
- Para trocar um modelo existente, meça o tamanho efetivo dele na cena primeiro e gere com origem no centro da base, frente em +Z e escala 1. Questione medidas irreais antes de copiar.
- Agentes em paralelo: worktree, branch, sessão do Colab e pasta de saída separados, teto de CU por agente e `colab stop` só da própria sessão.
- Registre a licença de cada modelo usado em `game/assets/modelos/ia/LICENCAS.md`.
- Visual: sem SDFGI, 60 FPS em 1080p numa RX 580. Mantenha as malhas leves: abaixo de 10 mil triângulos, com textura de 1024 px (2048 só nos móveis grandes).
- TRELLIS: no máximo duas chamadas por peça. Depois de duas rejeições, use a reserva procedural.
