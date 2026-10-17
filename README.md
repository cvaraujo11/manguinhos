# Manguinhos

Simulador de carreira em infraestrutura de TI para PC. Você começa num homelab em Manguinhos, no Rio de Janeiro, atendendo os primeiros clientes do bairro, e a história segue para uma startup e para a infraestrutura de uma empresa pública.

Feito em **Godot 4 (.NET/C#)**. O escopo está em [docs/ESCOPO.md](docs/ESCOPO.md); os documentos do Game NODO que deram origem ao projeto estão em [docs/referencia/](docs/referencia/).

## Organização

| Pasta | Conteúdo |
|---|---|
| `src/Manguinhos.Motor/` | Regras da simulação em C# puro, sem Godot: máquinas, arquivos, rede, DNS, serviço, evidências e etapas do episódio. |
| `tests/Manguinhos.Motor.Testes/` | Testes do motor, num executável sem pacotes externos. |
| `game/` | Projeto Godot 4: o quarto em 3D, o jogador em primeira pessoa e a estação NODO na tela do computador. |
| `docs/` | Escopo atual e documentos de referência do Game NODO. |

## Rodar os testes do motor

Precisa do .NET 8 SDK.

```sh
dotnet run --project tests/Manguinhos.Motor.Testes
```

## Abrir o jogo

1. Instale o **Godot 4.5 ou mais novo, versão .NET**, e o .NET 8 SDK.
2. No Godot, importe `game/project.godot`.
3. Clique em **Build** (canto superior direito) e depois em **Run** (F5).

Controles: WASD ou setas para andar, mouse para olhar, **E** para interagir (computador, roteador), **C** para o celular, **Esc** para levantar da cadeira ou guardar o celular. O jogo abre com o tutorial de abertura ([docs/PRIMEIROS_PASSOS.md](docs/PRIMEIROS_PASSOS.md)), que pode ser pulado na tela inicial.

Se o seu Godot for mais novo que 4.5, ajuste a versão em `game/Manguinhos.csproj` (`Godot.NET.Sdk/x.y.z`) para a versão instalada.

## Estado atual

O quarto do protagonista é montado em código, em low-poly, com a paleta de [docs/IDENTIDADE_VISUAL.md](docs/IDENTIDADE_VISUAL.md) (`game/scripts/MontagemQuarto.cs`): parede de bloco aparente, janela com grade e vista da laje vizinha, mesa de tábua sobre cavaletes, PC com a tampa aberta, roteador, notebook servidor e luz do dia. O episódio “Um serviço para chamar de seu” é jogável pelo terminal da estação. Ainda não há save, Arquivos/Rede/Workspace visuais nem modelos importados de kits (o quarto usa só primitivas e um shader de blocos).
