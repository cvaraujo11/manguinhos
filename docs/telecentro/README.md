# Planta do Telecentro da Fundação Manguinhos

**Versão 1 · 18/10/2026 · estudo de cenário para o jogo.** O usuário autorizou a construção da planta com referência nas imagens de `NAHM/`. As dimensões, a distribuição e a capacidade abaixo são a proposta produzida para essa etapa; não foram extraídas como medidas dos edifícios fotografados.

![Planta dimensionada do telecentro](planta.png)

[Abrir desenho vetorial](planta.svg) · [Coordenadas e elementos em JSON](planta.json) · [Acervo 3D e referências NAHM](../INVENTARIO_3D_TELECENTRO.md)

## Primeira cena navegável

A [cena Telecentro.tscn](../../game/cenas/Telecentro.tscn) monta esta distribuição no Godot: sete ambientes, os cem modelos da planta, janelas, arcos recortados, piso de mosaico, cobertura, sinalização e pequeno jardim. O celular inclui o destino **Telecentro · Fundação Manguinhos**, com funcionamento inicial de segunda a sábado, das **08h às 18h**. Esse horário é uma configuração desta primeira versão.

Para jogar a partir do quarto, compile e inicie pela raiz do repositório:

```sh
dotnet build game/Manguinhos.csproj
godot-mono --path game
```

Use **[C] → Mapa → Telecentro**. Dentro da sede, mire um monitor e pressione **[E]**. Os dez postos públicos, os dois da equipe e o da recepção abrem desktops próprios, com arquivos, aparência, conta e histórico do navegador persistentes. O mural e a identificação do rack também respondem à interação. O site `http://telecentro.sistemas` é parte da web simulada.

Para inspecionar só o cenário, a cena também abre diretamente:

```sh
godot-mono --path game res://cenas/Telecentro.tscn
```

A abertura direta é uma prévia: sem iniciar uma partida pelo quarto, o relógio e a gravação permanecem desativados, conforme o comportamento dos demais interiores. A continuidade de uma partida usa o mapa.

As portas internas estão recolhidas e os vãos permanecem abertos nesta versão. As louças são volumes de estudo. Impressora, kit, projetor e AP compõem o cenário; os episódios de impressão, manutenção e rede próprios do telecentro ainda não estão implementados. O símbolo da Empresa Pública é um desenho original, usado na sede e no rodapé dos três sistemas institucionais do navegador. A visita não concede vínculos acadêmicos, aprovação em seleção ou bolsa.

### Capturas da implementação

![Salão de acesso público no Godot](capturas/telecentro-sala.png)

[Galeria e arcos](capturas/telecentro-galeria.png) · [Oficina](capturas/telecentro-oficina.png) · [Fachada](capturas/telecentro-fachada.png) · [Sistema do telecentro e crédito da Empresa Pública](capturas/telecentro-navegador.png)

Capturas reais de validação a 960 × 540, usando OpenGL Compatibility em renderizador de software. Servem para conferir montagem, enquadramento e interface; não medem a taxa de quadros na RX 580. Os dois padrões de revestimento têm mipmaps para reduzir cintilação à distância.

## Distribuição

Pavilhão térreo de **18 × 12 m**, com **216 m² de área bruta**, pé-direito de **3,40 m** e piso contínuo na cota zero. As paredes externas têm 25 cm; as divisórias, 15 cm. A soma das áreas livres dos ambientes é **193,88 m²**, descontadas as paredes e considerando os limites internos indicados no JSON. A chegada nivelada representada diante da entrada fica fora dos 216 m² do edifício.

| Ambiente | Dimensão interna livre | Área livre | Ocupação proposta |
|---|---|---:|---|
| 01 · Acesso público | 7,55 × 7,00 m | 52,85 m² | Nove postos em três bancadas e um posto individual P10; projeção e AP de teto. |
| 02 · Oficina de redes | 7,55 × 4,35 m | 32,84 m² | Duas bancadas de manutenção com quatro cadeiras, mesa de práticas, kit de crimpagem, rack, nobreak e armário. |
| 03 · Extensão e pesquisa | 7,55 × 4,35 m | 32,84 m² | Dois postos E01/E02, mesa compartilhada com quatro lugares e estante para a equipe e as bolsistas. |
| 04 · Atendimento | 7,55 × 3,40 m | 25,67 m² | Um posto A01, balcão, mesa baixa complementar, impressora e resmas. |
| 05 · Convivência e café | 4,30 × 3,45 m | 14,84 m² | Espera, café, frigobar, água e espaço de leitura dos avisos. |
| S · Sanitário | 3,10 × 3,45 m | 10,70 m² | Reserva espacial com vaso e lavatório esquemáticos; essas duas peças não pertencem ao acervo atual. |
| G · Galeria interna | 2,10 × 11,50 m | 24,15 m² | Circulação principal entre a entrada e a saída de fundo, com acesso a todos os setores. |

As áreas apresentadas por ambiente são arredondadas separadamente; o total usa os valores sem arredondamento. A área livre inclui o espaço sob os móveis; não corresponde apenas à área de passagem.

## Circulação e uso

Quem chega pelo campus encontra uma entrada central de **1,60 m**, no mesmo nível do piso interno. O atendimento fica à direita e o salão de acesso público à esquerda, ambos visíveis pela galeria. A convivência fica junto à chegada; o sanitário é acessado por ela, sem passagem pelas salas de trabalho. Oficina e pesquisa ocupam o fundo, cada uma com acesso independente pela galeria. Há uma segunda saída de **1,20 m** no fundo.

O vão do salão tem 1,30 m; o de atendimento, 1,40 m; o de convivência, 1,30 m. Os três são abertos, com referência nos arcos das imagens. Oficina e equipe têm portas de correr de 1,10 m; o sanitário, de 1,00 m. Na planta, os vãos são linhas tracejadas. A cena representa os arcos em altura e as folhas recolhidas, sem ocupar o piso reservado à passagem.

No salão, a separação entre as duas colunas de bancadas é de **1,95 m**. Entre o limite das cadeiras da primeira fileira e os tampos da segunda há **1,40 m**. O posto P10 usa mesa MDF individual e não recebe cadeira fixa na proposta: preserva-se uma área circular de 1,50 m de diâmetro para aproximação e manobra. Há reservas iguais diante da mesa baixa de atendimento e dentro do sanitário. As reservas estão livres dos obstáculos desenhados; altura do vão sob os tampos, uso com pessoas e aproximação às louças ainda dependem da montagem detalhada.

A capacidade de **dez computadores públicos**, **dois da equipe** e **um de recepção** pertence à proposta v1. Os quatro assentos da oficina são para manutenção e aprendizagem com equipamentos trazidos às bancadas; não representam mais quatro PCs instalados. A mesa compartilhada de pesquisa tem quatro lugares sem computadores fixos.

## Arquitetura e presença das instituições

O [pavilhão térreo de tijolo da referência `18-45-14`](../../NAHM.md) orienta a fachada: corpo baixo, embasamento de pedra, cobertura cerâmica, caixilhos escuros e entrada central. A planta não reproduz sua distribuição real. O salão claro de `18-45-41` orienta as proporções de janelas altas e os arcos; as galerias de `01-35-24` e `18-45-55` orientam o piso geométrico e os barrados. A galeria proposta é interna, preservando uma ligação direta entre os ambientes sem degraus.

As janelas principais têm peitoril proposto de 1,05 m e verga de 2,95 m. A janela do sanitário é alta, com peitoril de 1,80 m e verga de 2,65 m. A escolha dos lados do desenho descreve a planta; não fixa uma orientação solar real do campus. Tijolo, creme, madeira, azul e ocre convivem com o mobiliário de trabalho e com os equipamentos usados já existentes.

Na chegada e na parede do café, o mural recebe oficinas abertas e oportunidades de extensão/pesquisa. A identificação do **Telecentro · Fundação Manguinhos** traz os vínculos com **Colégio Imperial**, **UFGB** e **Empresa Pública de Infraestrutura e Sustentação Tecnológica**, seguindo a lore. Esses conteúdos dão presença ao serviço comunitário na rotina do lugar. Os arcos e revestimentos têm uma primeira representação procedural própria.

## Mobiliário e coordenadas para o Godot

O arquivo `planta.json` contém **100 instâncias de modelos do acervo**, com caminho do GLB, função, ambiente, dimensões medidas, retângulo em planta, altura de apoio e rotação. Vaso e lavatório são dois volumes novos, registrados separadamente em `pecas_a_produzir`. Caixilhos, portas, arcos e paredes são descritos como elementos arquitetônicos; não são contados como modelos existentes.

A planta usa **X para a direita** e **Z em direção à entrada**, que fica na parte inferior da imagem. Para a cena, a origem fica no centro do edifício:

```text
Godot.X = planta.X - 9
Godot.Y = altura de apoio
Godot.Z = planta.Z - 6
```

As posições das peças indicam o **centro da base**, não necessariamente a origem bruta do GLB. Para instanciar, compensar `centro_base_m` do inventário ou usar o posicionamento pela base de `MontadorSala.Colocar`. A rotação Y usa graus e a mesma convenção do Godot: a frente do objeto é +Z em giro zero. A origem da planta e a transformação estão declaradas no JSON.

As mesas do salão e da oficina usam a bancada de 2,40 × 0,75 × 0,70 m; o posto individual, as mesas da equipe, o estudo compartilhado, o apoio sentado e o café usam a mesa MDF de 1,50 × 0,76 × 0,66 m. As cadeiras escolares de 692 triângulos permitem estudar a densidade antes de repetir as cadeiras azuis mais pesadas. As mesas baixas do conjunto `ia/sede` não foram usadas. O projetor e o AP têm a fixação alinhada ao pé-direito, com a altura total dos modelos considerada.

O escopo das máquinas é independente da geometria: P01–P10 são postos públicos, E01/E02 pertencem à equipe e A01 atende à recepção. Esses identificadores agora correspondem aos cadastros em [RedeTelecentro.cs](../../src/Manguinhos.Motor/RedeTelecentro.cs). A rede pública usa `10.42.10.0/24`; equipe e atendimento usam `10.42.20.0/24`. O acesso entre segmentos é recusado. A rede local não depende do roteador de casa nem do estado da gráfica. O contrato está em [Computadores e web](../COMPUTADORES_E_WEB.md).

O save de conteúdo `telecentro-1` migra `estacoes-1` e os conteúdos anteriores: acrescenta postos/arquivos ausentes e mantém as configurações já salvas. Alterar as notas do telecentro não invalida evidências do episódio de casa. A presença física na sede e os vínculos institucionais continuam sendo verificações diferentes.

## Verificação e reprodução

O [gerador](../../ferramentas/gerar_planta_telecentro.py) lê o inventário e verifica os limites de cada ambiente, o pé-direito, as interseções entre móveis no piso e a acomodação dos componentes dos computadores sobre os tampos. Também confere que as três reservas circulares ficam livres de obstáculos.

A conectividade foi verificada em grade de 10 cm, com o raio de 30 cm da cápsula de `Jogador.cs` mais 5 cm de folga. A entrada alcança todos os seis ambientes e a saída de fundo com as portas abertas. Os caminhos encontrados ficam em `rotas_verificadas`, no JSON. O teste Godot também percorre esses caminhos contra as colisões da cena real, confere a posição de aproximação e o alcance do raio dos treze monitores, abre cada desktop e verifica estado após sair/voltar e em outro processo. A taxa de quadros no hardware-alvo ainda exige medição própria.

Para reproduzir os arquivos na raiz do repositório:

```sh
python3 ferramentas/gerar_planta_telecentro.py
rsvg-convert docs/telecentro/planta.svg -o docs/telecentro/planta.png
```

O gerador usa a biblioteca padrão do Python; a exportação PNG usa `rsvg-convert`. SVG e JSON são determinísticos a partir do inventário e do gerador. O mesmo JSON é gravado em `game/assets/telecentro/planta.json`, lido pela cena. O monitor A01 foi orientado para a posição de trabalho da recepção durante a integração, mantendo desenho e cena sincronizados. Os padrões visuais próprios são reproduzidos com `python3 ferramentas/gerar_revestimentos_telecentro.py` (Pillow).

Execute `tests/Manguinhos.Desktop.Testes/verificar.sh` para a verificação integrada em cópia e perfil temporários. O script inclui navegação física e restauração do telecentro. A continuidade do trabalho é mantida no Callboard.
