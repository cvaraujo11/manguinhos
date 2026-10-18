# Planta do Quarto da Protagonista em Manguinhos

**Versão 1 · 18/10/2026 · especificação de cenário para o jogo.** O quarto no subúrbio carioca marca o ponto de partida da campanha de *Manguinhos*: onde a protagonista estuda, monta seu homelab com peças usadas e acessa a rede comunitária e o Colégio Imperial.

![Planta dimensionada do quarto](planta.png)

[Abrir desenho vetorial](planta.svg) · [Coordenadas e elementos em JSON](planta.json) · [Inventário geral de modelos 3D](../INVENTARIO_3D.json)

## Cena navegável

A [cena Quarto.tscn](../../game/cenas/Quarto.tscn) implementa o cômodo residencial completo no Godot: os modelos de móveis em `assets/modelos/ia/moveis/`, os objetos cotidianos de `assets/modelos/ia/quarto/`, alvenaria com blocos de concreto aparentes sem reboco no fundo, shader de piso cerâmico, janela gradeada voltada para a laje vizinha e o Castelo Mourisco ao longe.

Para jogar a partir do quarto, compile e inicie pela raiz do repositório:

```sh
dotnet build game/Manguinhos.csproj
godot-mono --path game
```

Na partida normal, a protagonista acorda na cama e recebe as instruções do tutorial inicial ([Tutorial.cs](../../game/scripts/Tutorial.cs)). O monitor do computador de mesa responde à interação com **[E]** (ou mirando e clicando), abrindo a estação completa do **MouriscoOS** ([Estacao.cs](../../game/scripts/Estacao.cs)) em 640 × 400 pixels com terminal, editor de texto, leitor de chamados, papo simulado e navegador web.

Para inspecionar diretamente o cenário isolado:

```sh
godot-mono --path game res://cenas/Quarto.tscn
```

A bancada integra o gabinete bege com a tampa lateral aberta, permitindo ver os componentes internos (placa-mãe, cooler, placa de vídeo e fonte). O roteador doméstico fica na prateleira da parede do fundo, o notebook velho atua como servidor local sobre a estante baixa e o ventilador de coluna possui animação contínua de rotação das pás.

### Capturas da implementação

![Mesa de trabalho e homelab](capturas/quarto-mesa.png)

[Cama e uniforme escolar](capturas/quarto-cama.png) · [Janela gradeada e vista da laje](capturas/quarto-janela.png) · [Visão geral do cômodo](capturas/quarto-geral.png)

Capturas reais de validação a 1280 × 720 com renderizador de compatibilidade OpenGL. Demonstram a iluminação natural entrando pela janela esquerda, as texturas de blocos e cerâmica e a disposição ergonômica dos equipamentos.

## Distribuição

Quarto residencial térreo de **4,00 × 3,40 m**, totalizando **13,60 m² de área bruta** e **pé-direito de 2,60 m**. As paredes têm 10 cm de espessura, deixando **12,16 m² de área interna livre**.

| Ambiente | Dimensão interna livre | Área livre | Ocupação proposta |
|---|---|---:|---|
| 01 · Dormitório e Homelab | 3,80 × 3,20 m | 12,16 m² | Cama de solteiro, mesa MDF de estudo com PC completo, estante de livros, servidor notebook, prateleira com roteador, ventilador e armário/caixas. |

A área livre considera o espaço total descontadas as paredes perimetrais de bloco e reboco.

## Circulação e uso

A entrada do quarto é feita por uma porta de madeira de **0,80 m** de vão situada na parede frontal (lado sul da planta, $z = +1,70\text{ m}$ no Godot), conectando o quarto ao corredor interno da casa.

1. **Acesso à bancada de trabalho**: O corredor livre central de 1,30 m permite passagem desimpedida entre a porta e a cadeira de plástico da mesa de estudos.
2. **Posto de operação**: A mesa de MDF de 1,50 × 0.76 × 0,66 m acomoda o monitor LCD de 17", teclado, mouse, luminária articulada, caderno de anotações e caneca, com o gabinete aberto ao lado direito e tampa encostada na parede.
3. **Descanso e vestuário**: A cama de solteiro de 0,92 × 1,95 m ocupa a parede direita ($x = +1,45\text{ m}$), com o uniforme do colégio dobrado e a mochila escolar apoiada no chão aos pés da cama.
4. **Infraestrutura homelab**: A estante baixa na parede esquerda dos fundos suporta os livros técnicos e o notebook antigo reaproveitado como servidor residencial. O roteador Wi-Fi da operadora fica afixado em prateleira suspensa a 1,46 m de altura, com cabos descendo até a tomada.

## Arquitetura e presença do subúrbio

A cenografia traduz o cotidiano periférico de Manguinhos:
- **Alvenaria mista**: A parede do fundo exibe blocos de concreto cinza aparentes com junta de argamassa (shader procedural `blocos.gdshader`), refletindo uma obra em etapas; as demais paredes possuem reboco desgastado pintado em tom creme suave.
- **Piso cerâmico**: Placas quadradas de 40 × 40 cm com rejunte fino de 6 mm.
- **Janela e vista externa**: Janela com peitoril a 1,00 m e verga a 2,10 m, protegida por grade de ferro verde portão com barras a cada 15 cm. Pela janela avista-se a laje vizinha com caixa d'água azul de polietileno, pilares com ferro de espera para futuro segundo andar, varal com roupas estendidas, poste com transformador e fiação aérea e, no horizonte distante, a silhueta do Castelo Mourisco da Fiocruz.
- **Iluminação dinâmica**: O ciclo [LuzDoDia.cs](../../game/scripts/LuzDoDia.cs) ajusta o sol direcional e a claridade conforme a hora da rotina; à noite, o sol se apaga e a lâmpada incandescente do bocal central do teto acende automaticamente.

## Mobiliário e coordenadas para o Godot

O arquivo `planta.json` descreve todas as 18 peças presentes no quarto, com dimensões reais, orientação em graus e coordenadas de montagem.

A planta 2D usa $X$ crescendo para a direita e $Z$ crescendo para a frente (porta). A transformação para o sistema de coordenadas do Godot (com origem no centro do quarto) é:

```text
Godot.X = planta.X - 2.00
Godot.Y = altura_de_apoio
Godot.Z = planta.Z - 1.70
```

Os identificadores de rede residencial do homelab obedecem ao esquema:
- **PC da protagonista**: `192.168.1.10` (gateway `192.168.1.1`)
- **Servidor local (notebook)**: `192.168.1.100` (serviços SSH e repositório local)
- **Roteador doméstico**: `192.168.1.1` (SSID residencial `Mourisco-Home`)

## Verificação e reprodução

Para reproduzir os arquivos vetoriais e de dados a partir da raiz:

```sh
python3 ferramentas/gerar_plantas_cenas.py
rsvg-convert docs/quarto/planta.svg -o docs/quarto/planta.png
```

O script confere dimensões, colisões e rotas de circulação. Para rodar a bateria de testes automatizados do quarto e homelab:

```sh
dotnet test tests/Manguinhos.Motor.Testes/Manguinhos.Motor.Testes.csproj
```
