# Casa — primeira leva de dez ativos

Produção em 18/10/2026 na VM manguinhos. **Dez GLBs gerados e aprovados pelo verificador técnico; revisão visual do usuário pendente.** A montagem dos cômodos é uma cena experimental, separada da campanha.

![Dez ativos finais](painel_ativos.png)

## Métodos e procedência

- **Nove peças rígidas:** geometria e atlas procedurais próprios em Blender 5.2.2. Fogão/botijão, rack/CRT e lavatório/armário mantêm componentes separados. O tanque tem duas cubas abertas e relevo geométrico; os disjuntores, canaletas, mangueiras e nervuras são geometria, não detalhes reconstruídos de uma foto.
- **Sofá:** FLUX seed 18110021 → TRELLIS seed 81000, tentativa 0 → Blender. A reconstrução preservou dois assentos, braços, pés e manta, mas perdeu a estampa da referência. Uma estampa floral procedural própria foi aplicada e assada em atlas de 1024 px na finalização. Há uma única reconstrução TRELLIS; os ajustes de material não são novas tentativas.
- Foram geradas **30 referências FLUX**, três por item, com prompts de 51–61 tokens CLIP. Imagens e configurações estão em `../../entradas/casa/`. Elas servem à exploração visual; não são origem da geometria dos nove modelos procedurais.
- Licenças e revisões dos modelos estão em `game/assets/modelos/ia/casa/LICENCAS.md`, na raiz do repositório. O manifesto de produção é `ferramentas/ia3d/casa.json`.

## Medições na VM

FLUX na GPU 0: carga com cache de 9,04 s; 341,08 s somando a geração e gravação das 30 imagens; 346,58 s incluindo a montagem das folhas e registros, após a carga. O pico alocado pelo PyTorch foi 8,94 GiB. Transformador NF4, cálculo bfloat16, CPU offload, quatro passos e resolução de 768 px.

TRELLIS na GPU 1: 118,32 s para a primeira reconstrução do sofá, incluindo preparação e download de DINOv2/u2net. Os pesos principais do TRELLIS foram antecipados em outro processo; esse tempo não está incluído no número. O decodificador produziu 821.192 triângulos, simplificados para 20 mil no bruto e 9 mil no GLB final. Nenhuma sessão do Colab foi usada.

O Blender finalizou os rígidos e produziu as prévias em Cycles/OptiX. O sofá também passou por bake da estampa e render na GPU. Logs de construção e dados por peça ficam nesta pasta; tempos de inferência não são benchmark de FPS do jogo.

## Validação técnica

`verificacao.json` registra dez peças com status `ok`: medidas conforme contrato, origem no centro da base (desvio máximo de aproximadamente 1 mm), escala 1, metallic 0 e texturas de 1024 px. A maior malha é o sofá, com 9 mil triângulos; os demais ficam entre 544 e 3.348. As dez peças somam 26.796 triângulos.

Os GLBs não embutem colisões com sufixo Godot. A montagem da casa usa caixas simplificadas; o lavatório bloqueia apenas o volume inferior da pia, sem transformar o espaço entre cuba e armário em parede invisível. Chuveiro e quadro não acrescentam bloqueios ao corredor.

O build final do projeto passou com **zero avisos e zero erros**. As cinco rotas entre os cômodos passaram em **24 segmentos nos dois sentidos, sem bloqueios**, com a cápsula real e colisões ativas; dados em `rotas.json`. Um teste separado enviou movimento contínuo desde a cozinha, atravessou a passagem, subiu a rampa e saiu sobre a laje: posição final `(-1.578, 2.751, 2.949)`, com apoio no piso. Os verificadores estão em `tests/Manguinhos.Casa.Testes/`, na raiz do repositório.

## Cena para revisar

`game/cenas/Casa.tscn` monta estrutura, cozinha, sala, banheiro, serviço, corredor, quarto provisório e laje. Três subagentes Luna trabalharam na estrutura e nos dois grupos de ambientes, conforme pedido do usuário; o agente principal gerou os assets e revisou a integração.

As capturas estão em `docs/casa/capturas/`. A cena é cenográfica: os bônus de café e diagnósticos descritos no documento da casa ainda são propostas. O quarto da campanha não foi substituído pelo quarto provisório.

```bash
dotnet build game/Manguinhos.csproj
godot --path game --scene res://cenas/Casa.tscn
```

## Limitações visuais e arquitetônicas

Esta é uma primeira versão para conferir escala e circulação. Os materiais dos rígidos são simples; precisam de revisão artística de desgaste, variação e acabamento. As prévias de estúdio são mais claras que a iluminação da cena. O espelho não tem reflexão planar dinâmica e a TV não está ligada a uma interface.

A escada é reta e compacta, experimental, com degraus visuais e uma rampa contínua de colisão para o jogador. O acesso ao serviço passou a ser um vão aberto de 1,75 m, registrado no JSON: a faixa oeste permite entrar no piso sem subir, e a leste alinha com a escada. O README antigo tinha dimensões diferentes do JSON; a documentação agora adota os retângulos do JSON e explicita a divergência no total da área útil. A planta PNG anterior ainda precisa ser regenerada para mostrar o vão ampliado.

## Reproduzir a produção

```bash
CUDA_VISIBLE_DEVICES=0 ~/ia3d-env/bin/python ferramentas/ia3d/gerar_referencias_casa_vm.py --saida PASTA_NOVA
CUDA_VISIBLE_DEVICES=1 blender --background --python ferramentas/ia3d/construir_casa_blender.py
```

Para o sofá, grave `escolhas.json` na pasta da rodada, apontando para a imagem escolhida, e use `IA3D_RAIZ=PASTA_NOVA TRELLIS_RAIZ=$HOME/TRELLIS` no comando `~/ia3d-env/bin/python ferramentas/ia3d/gerar_3d.py sofa_2lugares_estampado --tentativa 0`. Depois execute `blender --background --python ferramentas/ia3d/finalizar_sofa_casa.py -- CAMINHO/original_0.glb`. A finalização exporta a peça e faz o bake da estampa sem criar uma variante adicional.

Use `~/ia3d-env/bin/python ferramentas/ia3d/verificar_prontidao.py game/assets/modelos/ia/casa` para conferir os GLBs. A verificação técnica não substitui a revisão visual das prévias e da cena.
