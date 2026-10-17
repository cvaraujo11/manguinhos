# Créditos e licenças dos assets

Cada asset externo entra aqui com origem, autor e licença (docs/IDENTIDADE_VISUAL.md, seção 4).

| Asset | Onde é usado | Origem | Licença |
|---|---|---|---|
| Furniture Kit 2.0: `table.glb`, `computerScreen.glb`, `computerKeyboard.glb`, `computerMouse.glb`, `bedSingle.glb`, `bookcaseOpenLow.glb`, `books.glb`, `cardboardBoxClosed.glb`, `laptop.glb` (`modelos/kenney_furniture/`) | Mesa, monitor, teclado, mouse, cama, estante, livros, caixa de papelão e notebook-servidor do quarto (`cenas/Quarto.tscn`) | Kenney, https://kenney.nl/assets/furniture-kit | CC0 1.0 |
| Adwaita Sans e Adwaita Mono 51.0 (`game/fontes/`) | Interface e terminal da tela do PC (`scripts/Estacao.cs`, `scripts/Janela.cs`) | GNOME, https://gitlab.gnome.org/GNOME/adwaita-fonts | SIL OFL 1.1 (`game/fontes/LICENSE.txt`) |
| Ícones simbólicos do icon-development-kit (`game/icones/`) | Painel, dash e janelas da tela do PC | GNOME, https://gitlab.gnome.org/Teams/Design/icon-development-kit | CC0 1.0 |
| Ícones simbólicos do icon-development-kit, commit `e5857f6d`: `wrench`, `mail-unread`, `map`, `calendar` (`game/icones/`), mais o `chat-bubble` já embarcado | Ícones dos apps do celular e dos avisos na borda (`scripts/Celular.cs`, `scripts/celular/`) | GNOME (Jakub Steiner), https://gitlab.gnome.org/Teams/Design/icon-development-kit | CC0 1.0; mesma alteração da linha acima (preto virou branco) |

O resto do quarto (`scripts/MontagemQuarto.cs`) é montado com primitivas do Godot, e o padrão de bloco cerâmico e de piso é um shader feito para o jogo (`shaders/blocos.gdshader`). A lista do que baixar fica em `modelos/BAIXAR.md`.
