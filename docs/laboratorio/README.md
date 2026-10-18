# Planta do Laboratório de Informática do Colégio Imperial

**Versão 1 · 18/10/2026 · especificação de cenário para o jogo.** Localizado no segundo andar do prédio histórico do campus Centro, o Laboratório 2 de Informática atende às turmas de ensino médio técnico e constitui o primeiro ambiente de estágio e manutenção da protagonista em *Manguinhos*.

![Planta dimensionada do laboratório](planta.png)

[Abrir desenho vetorial](planta.svg) · [Coordenadas e elementos em JSON](planta.json) · [Inventário geral de modelos 3D](../INVENTARIO_3D.json)

## Cena navegável

A [cena Laboratorio.tscn](../../game/cenas/Laboratorio.tscn) implementa o laboratório escolar completo no Godot: piso de granilite com juntas metálicas a cada 50 cm, paredes com barrado azul clássico até 1,20 m, três bancadas com nove computadores de alunos, posto docente com samambaia, quadro branco com diagrama de rede, tela retrátil de projeção, rack com switch e nobreak, e três janelas altas com vista panorâmica para o casario oitocentista do Centro do Rio.

Para abrir o laboratório a partir da rotina da campanha:

```sh
dotnet build game/Manguinhos.csproj
godot-mono --path game
```

Abra o celular com **[C]** e selecione **Mapa → Colégio Imperial**. Ao chegar, a jogadora surge no vão de entrada olhando em direção às bancadas e ao quadro. Para testar ou inspecionar o cenário isoladamente:

```sh
godot-mono --path game res://cenas/Laboratorio.tscn
```

Mirar qualquer monitor e pressionar **[E]** abre a estação do **MouriscoOS** ([Estacao.cs](../../game/scripts/Estacao.cs)). No laboratório acontecem os episódios de suporte técnico presencial:
- **PC 05 (posto 4)**: máquina que não inicia o sistema operacional; exige diagnosticar o disco rígido, pegar um HD de reserva no armário e realizar a substituição física.
- **PC 07 (posto 6)**: máquina sem acesso à rede; exige identificar o conector quebrado, utilizar o alicate de crimpagem e refazer a ponta do cabo azul.

### Capturas da implementação

![Bancadas dos alunos e monitores de 17 polegadas](capturas/laboratorio-bancadas.png)

[Mesa do professor e posto docente](capturas/laboratorio-professor.png) · [Janelas coloniais e vista do Centro](capturas/laboratorio-janelas.png) · [Visão geral a partir da entrada](capturas/laboratorio-geral.png)

Capturas em 1280 × 720 com renderizador de software OpenGL Compatibility. Destacam a iluminação difusa das calhas fluorescentes, a vista externa dos sobrados do Centro e a disposição das bancadas coletivas.

## Distribuição

Sala escolar de **6,40 × 8,40 m**, com **57,60 m² de área bruta** e pé-direito generoso de **3,40 m**. A área interna livre descontadas as alvenarias é de **53,76 m²**.

| Ambiente / Setor | Dimensão interna livre | Área livre | Ocupação proposta |
|---|---|---:|---|
| 01 · Bancadas de alunos | 4,20 × 5,80 m | 24,36 m² | Três bancadas de 2,40 m com nove postos de trabalho (PC 01 a PC 09), estabilizadores e nove cadeiras azuis. |
| 02 · Mesa do professor | 2,10 × 2,20 m | 4,62 m² | Mesa executiva, PC docente, cadeira giratória estofada, vaso de samambaia e documentos de aula. |
| 03 · Projeção e quadros | 3,00 × 1,50 m | 4,50 m² | Dois quadros brancos (diagrama da rede e recados de prova prática) e tela retrátil de projeção suspensa. |
| 04 · Infraestrutura e rede | 1,30 × 3,80 m | 4,94 m² | Rack de parede com switch gerenciável de 24 portas, nobreak, armário de aço para peças e ar-condicionado de janela. |
| 05 · Acesso e corredor | 1,30 × 1,70 m | 2,21 m² | Vão da porta para o corredor do segundo andar, extintor de incêndio, sinalização e lixeira. |

## Circulação e uso

A entrada se dá pela porta de madeira de **0,90 m** de vão situada na parede leste ($x = +3,20\text{ m}$), mantida entreaberta a 75° para o corredor.

1. **Circulação principal**: O corredor de circulação com largura livre superior a 1,50 m entre a parede direita e as bancadas garante acesso fluido a todas as fileiras e à mesa docente.
2. **Espaçamento entre fileiras**: Entre as fileiras de bancadas há 1,40 m de distância livre, permitindo que os alunos se levantem sem colidir com as cadeiras da fileira de trás.
3. **Reserva para cadeirantes**: Diante do posto docente e nas extremidades das bancadas há raio de giro de 1,50 m livre de obstáculos para aproximação em cadeira de rodas.
4. **Visibilidade do quadro**: Todos os 9 postos de alunos possuem linha de visada desobstruída para a tela de projeção e para os quadros de anotações da parede frontal.

## Arquitetura e presença das instituições

O projeto reproduz a identidade de uma escola pública centenária de tradição técnica:
- **Cantaria e alvenaria**: A parede externa esquerda possui 30 cm de espessura em cantaria de gnaisse, típica de edifícios do século XIX, contrastando com as divisórias internas de 15 cm.
- **Acabamento escolar**: Piso em granilite claro com juntas metálicas de dilatação a cada 50 cm; paredes com pintura a óleo cinza-azulada (barrado lavável) até a altura de 1,20 m e látex creme no restante do pé-direito.
- **Janelas monumentais**: Três janelas de duas folhas envidraçadas com bandeira superior fixa e guarnições de madeira branca (peitoril a 0,95 m e verga a 2,95 m). Pelas janelas avista-se a Rua Larga com calçadas de pedras portuguesas, sobrado imperial revestido em azulejos azuis e brancos com sacadas de ferro trabalhado, edifício eclético da Belle Époque e edifícios altos do Centro financeiro.
- **Sinalização do Colégio Imperial**: Placas de acrílico azul com logotipo institucional ("PATRIMÔNIO CI 022xx"), quadro com horário do laboratório, avisos de regras de convivência e extintor pressurizado de água/CO₂.

## Mobiliário e coordenadas para o Godot

O arquivo `planta.json` contém as 61 instâncias do acervo 3D que compõem o cenário do laboratório.

A planta 2D adota $X$ para a direita e $Z$ em direção à porta do corredor. A conversão para coordenadas 3D do Godot (com origem no centro da sala) utiliza:

```text
Godot.X = planta.X - 3.20
Godot.Y = altura_de_apoio
Godot.Z = planta.Z - 4.20
```

Os computadores e a rede escolar estão cadastrados conforme o contrato de infraestrutura:
- **Rede do laboratório**: `192.168.0.0/24` (SSID Wi-Fi: `COLEGIO-LAB-DOCENTE`)
- **Gateway e switch central**: `192.168.0.1` (rack de parede na parede direita)
- **Postos de alunos**: `192.168.0.11` a `192.168.0.19` (PCs 01 a 09)
- **Posto do professor**: `192.168.0.2`

## Verificação e reprodução

Para reproduzir os arquivos técnicos:

```sh
python3 ferramentas/gerar_plantas_cenas.py
rsvg-convert docs/laboratorio/planta.svg -o docs/laboratorio/planta.png
```

Para executar as rotinas de teste automatizado de física, chamada de rede e persistência no laboratório:

```sh
dotnet test tests/Manguinhos.Desktop.Testes/Manguinhos.Desktop.Testes.csproj
```
