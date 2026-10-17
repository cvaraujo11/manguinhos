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

Feito no PR #7 (Furniture Kit 2.0, pasta `Models/GLTF format/` do zip).

## Etapa 2, parte 2: resto do quarto

Mesmo pacote e mesma pasta do zip (`Models/GLTF format/`), nomes conferidos pelo Claudio no zip 2.0.
Destino de todos: `game/assets/modelos/kenney_furniture/<arquivo>`.

| Arquivo | Nó na `Quarto.tscn` | Medida alvo (L × A × P, m) | Posição do nó na cena |
|---|---|---|---|
| `bedSingle.glb` | `Cama/Modelo` | 0,92 × 0,55 × 1,95 (cabeceira em −z, na parede do fundo) | cama em (1,53; 0; 0,62) |
| `bookcaseOpenLow.glb` | `Estante/Modelo` | 0,50 × 0,62 × 0,34 | estante em (−1,40; 0; −1,50) |
| `books.glb` | `Estante/Livros` | cerca de 0,25 × 0,20 × 0,20, na prateleira do meio (y 0,32) | base em y 0,32 da estante |
| `cardboardBoxClosed.glb` | `Estante/CaixaPapelao` | 0,30 × 0,22 × 0,26, no vão de baixo (y 0,02) | base em y 0,02 da estante |
| `laptop.glb` | `Servidor/Modelo` | 0,34 × 0,24 × 0,26 (tampa aberta, tela para +z) | servidor em (−1,40; 0,62; −1,45), sobre a estante |

Como acertar cada `Modelo` (os modelos do kit têm origem no canto: x de 0 a L, y de 0 a A, z de −P a 0, frente em +z):
- escala por eixo = medida alvo ÷ medida nativa do `.glb` (a parte 1 usou escala uniforme no monitor; use uniforme
  sempre que a proporção do modelo já for próxima da alvo, para não achatar);
- posição = (−L/2; 0; +P/2) da medida alvo. Esses deslocamentos já estão na cena; só a escala ficou em 1.
- Não mudar a posição, a colisão nem o nome dos nós `Cama`, `Estante` e `Servidor`. `Servidor` continua filho
  direto da raiz, com a mesma colisão; a meta de interação é posta pelo `Quarto.cs`.
- `Servidor/TextoTela` (o "fedora server / uptime" em verde) vai para a frente da tela do notebook, inclinado
  como a tampa do modelo.
- O uniforme dobrado continua em primitiva (`MontagemQuarto.CriarUniformeEMochila`, y 0,495). Se o colchão do
  modelo ficar em outra altura, avise na conversa em vez de mexer no script.

Continuam em primitivas (guia visual 9.1): gabinete bege de tampa aberta, cadeira de plástico, roteador,
ventilador de pé e vista da janela.

## Passos no PC (valem para as duas partes)

1. Baixar o zip da página acima e copiar só os quatro `.glb` para `game/assets/modelos/kenney_furniture/`.
2. Abrir o projeto no editor (ou `godot --path game --headless --editor --quit`) para gerar os `.glb.import`.
3. Na `Quarto.tscn`, ajustar só `transform` (escala e giro) dos nós `Modelo`, `Teclado` e `Mouse` até a
   caixa de cada um bater com a medida alvo. Base no chão do nó pai, frente virada para +z (para o quarto).
   Não mudar posição, colisão nem nome dos nós `Mesa`, `Monitor` e `Monitor/Tela`.
4. Mover o marcador `Monitor/Tela` para o centro da área visível da tela do modelo, um pouco à frente dela,
   e acertar a meta `tamanho` (largura e altura da tela em metros).
5. Rodar o jogo em Forward+, tirar capturas (mesa; cama; estante com o notebook) e anotar o FPS (`--print-fps`).
6. `dotnet build game/Manguinhos.csproj -warnaserror` e `dotnet run --project tests/Manguinhos.Motor.Testes`,
   depois commit dos `.glb`, `.glb.import` e da `Quarto.tscn` na branch do PR.

