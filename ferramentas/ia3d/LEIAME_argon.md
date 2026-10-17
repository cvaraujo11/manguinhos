# Quadro branco do laboratório — revisão de legibilidade (`ia3d-argon`)

Revisão isolada do `quadro_branco.glb` do laboratório do Colégio Imperial na branch `ia3d-argon`. Mantém os scripts originais intactos e adiciona variantes com o sufixo `_argon`.

## O que mudou em relação à versão anterior

1. **Arte do marcador (`preparar_arte_laboratorio_argon.py`):**
   - Desenhada num canvas métrico interno de `2312 × 1712 px` (`2 px = 1 mm` real na superfície útil de `1,156 × 0,856 m` do quadro) e reamostrada com `LANCZOS` para `1024 × 1024 px`.
   - Traços principais e hastes das letras calibrados entre **4,0 e 6,0 mm reais** (`8 a 12 px` no canvas métrico), com perturbação contínua de mão livre e variação de pressão/solvente de marcador de quadro branco.
   - Conteúdo: cabeçalho `LAB. INFORMÁTICA · COLÉGIO IMPERIAL`, data `17/10`, faixa `192.168.10.0/24` e máscara `255.255.255.0`, diagrama `WAN/INTERNET → MODEM/ROTEADOR (GATEWAY GW: 192.168.10.1) → SWITCH 24p (BANCADA FUNDO) → FILEIRAS 1, 2 e 3 de PCs`, bloco de teste (`ping 192.168.10.1`) e caixa de aviso em vermelho `NÃO DESLIGAR O SWITCH!`.
   - Resíduos de marcador apagado (cálculo binário de máscara e camadas de rede borrados sob passadas suaves de apagador) mantidos em baixo contraste (`alpha <= 26`) para não competir com o diagrama ativo.

2. **Empacotamento UV e bake (`laboratorio_blender_argon.py`):**
   - Na versão original, o `smart_project` + `average_islands_scale` destinava metade do atlas `1024 × 1024` às duas faces grandes da caixa de fundo (`marfim`), reduzindo a superfície frontal escrita a ~`536 × 397 px`.
   - `otimizar_uv_quadro()` reserva `[0.02, 0.98] × [0.25, 0.97]` (`983 × 737 px`, **3,4× mais pixels**) na camada `UV_bake` para a superfície frontal (`quadro`) e empacota a moldura de alumínio, cantoneiras, bandeja e verso na faixa inferior `[0.02, 0.98] × [0.02, 0.21]`. Isso preserva o contrato de textura `1024 × 1024 px` enquanto garante leitura nítida a 4 metros.
   - Além das vistas ortográficas padrão (`frente`, `tres_quartos`, `alta`), renderiza `quadro_branco_4m.png` com câmera em perspectiva (`FOV = 70°` vertical, idêntico ao `Jogador.cs`, resolução vertical `1080p`) posicionada a **4,0 metros reais** da face frontal do quadro, tanto para o modelo novo quanto para o antigo (`HEAD`).

3. **Controle de sessão e pós-processamento (`laboratorio_colab_argon.py`, `finalizar_laboratorio_vm_argon.py`, `rotular_laboratorio_argon.py`):**
   - `laboratorio_colab_argon.py`: usa exclusivamente a sessão `ia3d-argon` com `--auth=oauth2` e teto de segurança em `3,5 CU`.
   - `finalizar_laboratorio_vm_argon.py`: instala apenas o Blender 5.2.2 LTS (`preparar_laboratorio_vm.py --so-blender`), gera a arte em Pillow na VM, executa o bake/renders em Cycles OptiX na L4 e empacota `/content/quadro_argon_entrega.tar.gz`.
   - `rotular_laboratorio_argon.py`: converte as prévias para JPEG, monta `previas/laboratorio/quadro_branco_comparacao.jpg` (frente, 4 m e zoom 2× dos pixels a 4 m) e atualiza `detalhes.jpg`.

## Como reproduzir

```bash
colab --auth=oauth2 usage
colab --auth=oauth2 new -s ia3d-argon --gpu L4
git show HEAD:game/assets/modelos/ia/laboratorio/quadro_branco.glb > /tmp/quadro_branco_antigo.glb

python3 ferramentas/ia3d/laboratorio_colab_argon.py enviar \
  ferramentas/ia3d/preparar_laboratorio_vm.py \
  ferramentas/ia3d/laboratorio.json \
  ferramentas/ia3d/preparar_arte_laboratorio_argon.py \
  ferramentas/ia3d/finalizar_blender.py \
  ferramentas/ia3d/moveis_blender.py \
  ferramentas/ia3d/moveis_sede_blender.py \
  ferramentas/ia3d/laboratorio_blender_argon.py \
  ferramentas/ia3d/finalizar_laboratorio_vm_argon.py \
  /tmp/quadro_branco_antigo.glb

python3 ferramentas/ia3d/laboratorio_colab_argon.py rodar finalizar_laboratorio_vm_argon.py --sistema
python3 ferramentas/ia3d/laboratorio_colab_argon.py log finalizar_laboratorio_vm_argon.py

colab --auth=oauth2 download -s ia3d-argon /content/quadro_argon_entrega.tar.gz /tmp/quadro_argon_entrega.tar.gz
colab --auth=oauth2 stop -s ia3d-argon
colab --auth=oauth2 sessions
colab --auth=oauth2 usage

tar -xzf /tmp/quadro_argon_entrega.tar.gz -C /tmp
python3 ferramentas/ia3d/rotular_laboratorio_argon.py /tmp/saida_argon
godot --headless --path game --import
python3 ferramentas/ia3d/verificar_laboratorio.py
```
