# Modelos a baixar no PC

A nuvem não baixa assets. A sessão local do Claude Code no PC do Claudio baixa os arquivos abaixo,
importa no Godot 4.7.2, ajusta escala e giro na `cenas/Quarto.tscn` e faz o commit na mesma branch,
com os `.glb` e os `.glb.import` gerados pelo editor.

## Etapa 2, parte 1: canto da mesa

Pacote: **Kenney Furniture Kit** (CC0), https://kenney.nl/assets/furniture-kit

| Arquivo no zip (pasta de GLTF/GLB) | Destino no repositório | Nó na `Quarto.tscn` | Medida alvo (L × A × P, m) |
|---|---|---|---|
| `table.glb` | `game/assets/modelos/kenney_furniture/table.glb` | `Mesa/Modelo` | 1,50 × 0,76 × 0,66 |
| `computerScreen.glb` | `game/assets/modelos/kenney_furniture/computerScreen.glb` | `Monitor/Modelo` | 0,58 × 0,42 (tela) + pé até o tampo |
| `computerKeyboard.glb` | `game/assets/modelos/kenney_furniture/computerKeyboard.glb` | `Teclado` | 0,44 × 0,02 × 0,15 |
| `computerMouse.glb` | `game/assets/modelos/kenney_furniture/computerMouse.glb` | `Mouse` | 0,06 × 0,03 × 0,10 |

Os nomes dos arquivos são os do kit 1.0 como foram lembrados, sem ver o zip. Confira com `unzip -l`;
se um nome for diferente, use o do zip e corrija só o `path` do `ext_resource` na `Quarto.tscn`.

## Passos no PC

1. Baixar o zip da página acima e copiar só os quatro `.glb` para `game/assets/modelos/kenney_furniture/`.
2. Abrir o projeto no editor (ou `godot --path game --headless --editor --quit`) para gerar os `.glb.import`.
3. Na `Quarto.tscn`, ajustar só `transform` (escala e giro) dos nós `Modelo`, `Teclado` e `Mouse` até a
   caixa de cada um bater com a medida alvo. Base no chão do nó pai, frente virada para +z (para o quarto).
   Não mudar posição, colisão nem nome dos nós `Mesa`, `Monitor` e `Monitor/Tela`.
4. Mover o marcador `Monitor/Tela` para o centro da área visível da tela do modelo, um pouco à frente dela,
   e acertar a meta `tamanho` (largura e altura da tela em metros).
5. Rodar o jogo, tirar captura da mesa a partir da cadeira e anotar o FPS (`--print-fps`).
6. `dotnet build game/Manguinhos.csproj -warnaserror` e `dotnet run --project tests/Manguinhos.Motor.Testes`,
   depois commit dos `.glb`, `.glb.import` e da `Quarto.tscn` na branch do PR.

O gabinete e a cadeira continuam em primitivas nesta parte: o gabinete bege de tampa aberta e a cadeira
de plástico branca são do guia visual (9.1) e não há modelo CC0 conferido para eles.
