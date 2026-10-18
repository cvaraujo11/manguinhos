# Planta da Gráfica Rápida do Bairro em Manguinhos

**Versão 1 · 18/10/2026 · especificação de cenário para o jogo.** Ponto de atendimento comercial e prestação de serviços no bairro de Manguinhos: uma antiga lan house convertida em copiadora e gráfica rápida, onde a protagonista atende chamados práticos de rede e manutenção de impressoras.

![Planta dimensionada da gráfica](planta.png)

[Abrir desenho vetorial](planta.svg) · [Coordenadas e elementos em JSON](planta.json) · [Inventário geral de modelos 3D](../INVENTARIO_3D.json)

## Cena navegável

A [cena Grafica.tscn](../../game/cenas/Grafica.tscn) implementa o espaço comercial completo no Godot: piso cerâmico bege típico de estabelecimentos suburbanos, ampla porta de enrolar recolhida no vão superior, balcão de atendimento com terminal PC, impressora multifuncional de grande porte, bancada de acabamento com encadernadora, guilhotina e plastificadora, estante de resmas de papel e vista frontal para a calçada e casario de Manguinhos.

Para acessar a gráfica durante a campanha:

```sh
dotnet build game/Manguinhos.csproj
godot-mono --path game
```

Abra o celular com **[C]** e selecione **Mapa → Gráfica do bairro**. Ao descer na calçada, entre pela porta de enrolar. Para inspecionar o cenário isoladamente:

```sh
godot-mono --path game res://cenas/Grafica.tscn
```

O ambiente traz os chamados comunitários de suporte do bairro:
- **Multifuncional a laser**: impressora atolada com folha presa no rolete tracionador; exige interagir com **[E]** para abrir a bandeja, remover o papel amassado e imprimir a folha de teste para validação.
- **Roteador da parede**: equipamento travado com as luzes congeladas e clientes reclamando da falta de sinal; exige reiniciar o aparelho na tomada para restabelecer a conectividade e apagar o aviso "SEM INTERNET HOJE".
- **PC do balcão**: abre a estação do **MouriscoOS** ([Estacao.cs](../../game/scripts/Estacao.cs)) configurada para a fila de impressão da copiadora e mensagens de fornecedores de insumos.

### Capturas da implementação

![Balcão de atendimento e PC da gráfica](capturas/grafica-balcao.png)

[Multifuncional laser e suprimentos](capturas/grafica-impressora.png) · [Bancada de acabamento e encadernação](capturas/grafica-acabamento.png) · [Fachada comercial e vista da rua](capturas/grafica-fachada.png)

Capturas em 1280 × 720 com renderizador OpenGL Compatibility. Revelam a iluminação natural vinda da rua, as caixas de toner e aparas de papel no chão e a cenografia comercial do subúrbio.

## Distribuição

Loja térrea de **5,00 × 4,50 m**, com **22,50 m² de área bruta** e pé-direito de **3,00 m**. Descontadas as alvenarias de 15 cm, a área livre interna soma **19,84 m²**.

| Ambiente / Setor | Dimensão interna livre | Área livre | Ocupação proposta |
|---|---|---:|---|
| 01 · Balcão e atendimento | 2,60 × 1,60 m | 4,16 m² | Balcão em L de fórmica, PC de atendimento com monitor LCD de 17", teclado, mouse, banqueta e maquininha de cartão. |
| 02 · Parque de impressão | 1,60 × 1,80 m | 2,88 m² | Impressora multifuncional profissional, filtro de linha, caixas de toner reserva e bandeja de saída de folhas. |
| 03 · Acabamento e encadernação | 1,60 × 2,20 m | 3,52 m² | Bancada de madeira, guilhotina de facão, encadernadora espiral, plastificadora térmica, cadeira e lixeira de aparas. |
| 04 · Estoque de papel | 1,40 × 0,60 m | 0,84 m² | Estante metálica de 5 prateleiras carregada com resmas A4, A3, papel cartão e envelopes. |
| 05 · Espera e entrada | 4,60 × 0,80 m | 3,68 m² | Circulação livre diante da porta de enrolar, bebedouro de garrafão, cadeira de espera para clientes e samambaia. |

## Circulação e uso

A chegada é nivelada diretamente a partir da calçada pública através de um vão comercial de **3,20 m** de largura livre ($z = +2,25\text{ m}$).

1. **Acesso do cliente**: A área frontal da loja oferece 1,80 m de recuo livre diante do balcão de atendimento, permitindo espera confortável e manobra de cadeirantes.
2. **Zona de operação interna**: A área atrás do balcão conecta sem barreiras o posto do operador, a multifuncional e a bancada de acabamento, permitindo que a atendente transite rapidamente entre impressão e guilhotina.
3. **Segurança e suprimentos**: A estante pesada de resmas fica posicionada na parede dos fundos, fora do fluxo direto de clientes.

## Arquitetura e presença do comércio popular

A identidade visual reflete o comércio de serviços da periferia do Rio:
- **Resquícios de lan house**: O piso em lajotas cerâmicas 40 × 40 cm e as marcas de canaletas plásticas nas paredes denunciam a ocupação anterior por dezenas de cabines de internet dos anos 2000.
- **Porta comercial**: Porta de enrolar de chapas de aço galvanizado recolhida em rolo no topo do vão ($y = 2,60\text{ m}$).
- **Fachada e entorno**: Acima do vão externo, letreiro em amarelo comercial com o texto em letras garrafais "GRÁFICA RÁPIDA · CÓPIAS · ENCADERNAÇÃO". Do lado de fora estende-se a calçada com poste de concreto, fiação em ramais aéreos e casas de alvenaria com caixas d'água azuis de polietileno.
- **Sinalização do balcão**: Cartaz artesanal plastificado com tabela de preços de cópias P&B e coloridas, adesivo "Aceitamos Pix e Cartão", aviso de prazo de pen drives esquecidos e garrafão de água mineral de 20 litros.

## Mobiliário e coordenadas para o Godot

O arquivo `planta.json` lista as 17 peças principais e periféricos que compõem a gráfica.

A planta 2D possui origem com $X$ para a direita e $Z$ apontando para a calçada/rua. A fórmula de transformação para o centro da cena no Godot é:

```text
Godot.X = planta.X - 2.50
Godot.Y = altura_de_apoio
Godot.Z = planta.Z - 2.25
```

A infraestrutura de rede da gráfica utiliza a seguinte configuração:
- **Rede comercial e clientes**: `192.168.10.0/24` (SSID: `GRAFICA-CLIENTES`)
- **Roteador Wi-Fi**: `192.168.10.1` (prateleira da parede direita)
- **PC do balcão**: `192.168.10.5`
- **Multifuncional de rede**: `192.168.10.20` (porta LPD/Raw 9100)

## Verificação e reprodução

Para reproduzir os arquivos técnicos:

```sh
python3 ferramentas/gerar_plantas_cenas.py
rsvg-convert docs/grafica/planta.svg -o docs/grafica/planta.png
```

Para validar a integridade dos chamados e testes unitários de impressão da gráfica:

```sh
dotnet test tests/Manguinhos.Motor.Testes/Manguinhos.Motor.Testes.csproj --filter TestesGrafica
```
