# Planta da Sede da Guanabara Jr. na Urca

**Versão 1 · 18/10/2026 · especificação de cenário para o jogo.** Sala 204 do Instituto de Computação da Universidade Federal da Guanabara (UFGB), no campus Urca. Sede da empresa júnior de computação que presta serviços para a Fundação Manguinhos e para o Programa de Pós-Graduação em Informática (PPGI).

![Planta dimensionada da sede da Guanabara Jr.](planta.png)

[Abrir desenho vetorial](planta.svg) · [Coordenadas e elementos em JSON](planta.json) · [Inventário geral de modelos 3D](../INVENTARIO_3D.json)

## Cena navegável

A [cena SalaGuanabaraJr.tscn](../../game/cenas/poc/SalaGuanabaraJr.tscn) implementa o espaço administrativo e universitário da empresa júnior no Godot: piso de granilite claro com juntas a cada 40 cm, barrado verde institucional até 1,20 m, duas ilhas de mesas com quatro postos de desenvolvimento, mesa de reuniões para sprints, canto do café com frigobar, rack de servidores de backup, quadro branco com o Kanban de projetos e janela panorâmica de alumínio com vista direta para a enseada de Botafogo, o Morro da Urca e o Pão de Açúcar.

Para inspecionar diretamente a cena no Godot:

```sh
dotnet build game/Manguinhos.csproj
godot-mono --path game res://cenas/poc/SalaGuanabaraJr.tscn
```

Ao iniciar, a jogadora surge diante da porta aberta da sala ($x = +2,20\text{ m}, z = +2,00\text{ m}$), olhando em direção às bancadas e à janela dos fundos. Os postos de trabalho contam com computadores e notebooks executando o MouriscoOS, telefonia IP, canecas personalizadas, filtros de linha e plaquetas de patrimônio da UFGB.

O quadro branco na parede frontal registra o kanban real de projetos da lore:
- **A Fazer**: *Fundação Manguinhos: inventário dos switches do prédio 3* e *Backup do NAS da secretaria*.
- **Fazendo**: *Portal do PPGI: certificado vence dia 30* e *Reunião com a Fundação sexta 14h*.
- **Feito**: *Wi-Fi da sala 204 ✔*.

### Capturas da implementação

![Ilha de estações de trabalho e desenvolvimento](capturas/guanabara-estacoes.png)

[Mesa de reuniões e planejamento de sprints](capturas/guanabara-reuniao.png) · [Janela panorâmica com vista da Urca e Pão de Açúcar](capturas/guanabara-vista.png) · [Visão geral com quadro Kanban e canto do café](capturas/guanabara-geral.png)

Capturas em 1280 × 720 com renderizador de software OpenGL Compatibility. Destacam a vista externa da baía da Guanabara a 2,3 km de distância, a iluminação natural e o detalhamento do mobiliário de escritório.

## Distribuição

Sala corporativa e universitária de **6,00 × 5,00 m**, totalizando **30,00 m² de área bruta** e pé-direito de **2,80 m**. A área livre interna útil soma **27,14 m²**, descontadas as alvenarias de 12 cm.

| Ambiente / Setor | Dimensão interna livre | Área livre | Ocupação proposta |
|---|---|---:|---|
| 01 · Estações de trabalho | 3,40 × 2,10 m | 7,14 m² | Duas ilhas de duas mesas executivas (quatro postos: Dev 1 a Dev 4), monitores LCD, PCs doados, notebooks, cadeiras giratórias e telefonia IP. |
| 02 · Mesa de alinhamento | 2,40 × 1,80 m | 4,32 m² | Mesa de reunião oval de 1,80 × 0,90 m com quatro cadeiras e notebook de apresentação de projetos. |
| 03 · Convivência e café | 1,20 × 2,00 m | 2,40 m² | Frigobar, garrafa térmica de café, bebedouro de garrafão, caixinha de som de festa e espada-de-são-jorge. |
| 04 · Infraestrutura e backup | 1,20 × 2,00 m | 2,40 m² | Rack de parede com switch, servidor de backup em nobreak e estante de aço de quatro prateleiras com caixas de cabos RJ45 e manuais. |
| 05 · Gestão e arquivo | 1,60 × 2,00 m | 3,20 m² | Quadro branco Kanban de 1,90 m com post-its coloridos, armário de aço de contratos 2024-2027 e quadro de avisos de plantão. |

## Circulação e uso

O acesso se dá pela porta de madeira de **0,90 m** de vão situada na parede frontal direita ($x = +1,90\text{ m}, z = +2,50\text{ m}$), com placa indicativa "Sala 204 · Guanabara Jr.".

1. **Acesso à área de reuniões**: O corredor central com 1,40 m de vão livre conduz diretamente da porta até a mesa de reuniões e à janela panorâmica.
2. **Ergonomia dos postos**: As mesas de trabalho em ilha dispõem de 1,20 m livre de recuo para movimentação das cadeiras giratórias com rodízios.
3. **Acesso à infraestrutura**: O rack de parede e o servidor de backup ficam isolados na parede esquerda, permitindo manutenção técnica sem interferir na passagem dos estudantes.

## Arquitetura e presença institucional da universidade

O projeto arquitetônico captura a atmosfera de uma empresa júnior acadêmica em um campus federal litorâneo:
- **Piso e barrado**: Granilite claro com juntas metálicas de 40 cm; barrado em tom verde musgo até 1,20 m com filete escuro superior, padrão do campus da Urca da UFGB.
- **Janela de alumínio com basculantes**: Vão de 2,40 × 1,30 m com peitoril a 1,00 m e basculantes superiores inclinados a -25°.
- **Paisagem externa da Urca**: Modelagem tridimensional da Baía de Guanabara, Morro da Urca e Pão de Açúcar ([VistaUrca.cs](../../game/scripts/lugares/VistaUrca.cs)) posicionados a 2,3 km sobre o nível do mar, com névoa atmosférica de profundidade (perspectiva aérea azulada).
- **Cultura interna**: Garrafa térmica com aviso "quem tomar o último faz o próximo", caneca do Flamengo, vaso de cacto no peitoril, aviso de linha de ônibus "107 → Central / Metrô Botafogo", plaquetas metálicas de patrimônio da universidade e horário de plantão (seg-sex 9h-17h).

## Mobiliário e coordenadas para o Godot

O arquivo `planta.json` lista todas as 36 instâncias de modelos do acervo e periféricos integrados à sala.

A planta adota $X$ para a direita e $Z$ apontando para a porta de entrada. A transformação para o sistema de coordenadas do Godot (com origem no centro da sala) é:

```text
Godot.X = planta.X - 3.00
Godot.Y = altura_de_apoio
Godot.Z = planta.Z - 2.50
```

A rede interna da empresa júnior conecta-se à rede acadêmica da UFGB:
- **Rede local**: `10.20.4.0/24` (SSID: `GUANABARA-JR`)
- **Gateway e switch de bancada**: `10.20.4.1` (rack de parede na parede oeste)
- **Servidor de backup e NAS local**: `10.20.4.250`
- **Postos de desenvolvedores**: `10.20.4.10` a `10.20.4.14`

## Verificação e reprodução

Para reproduzir os arquivos técnicos:

```sh
python3 ferramentas/gerar_plantas_cenas.py
rsvg-convert docs/guanabara_jr/planta.svg -o docs/guanabara_jr/planta.png
```

Para inspecionar e validar a cena e suas interações no motor de testes:

```sh
godot-mono --path game res://cenas/poc/SalaGuanabaraJr.tscn
```
