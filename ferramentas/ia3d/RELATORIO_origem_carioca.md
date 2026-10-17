# Origem das peças cariocas: relatório

Medição: `python3 ferramentas/ia3d/medir_origem.py` (grava `ferramentas/ia3d/previas/carioca/origem.json`).
Deslocamento = origem (0,0,0) menos o centro da base da caixa (centro em x e z, mínimo em y), em metros.

## Resumo

Nenhuma peça precisa de correção hoje. Todas as seis peças acima de 15 cm são colocadas pelo `MontadorSala.Colocar`,
que ancora pelos limites medidos (`Medir`), e não pela origem do GLB. O `vista_urca` é o único colocado com
`Instanciar`, sem âncora, e a origem dele é de propósito: fica na linha do mar, embaixo do Pão de Açúcar.
Não alterei nenhum GLB nem nenhum arquivo de `game/`.

O conferidor `ferramentas/ia3d/verificar_prontidao.py` não existe nesta branch (`worktree-agent-a074c65ef83ae0382`).
Os seis itens foram escolhidos por mim com o critério "deslocamento acima de 15 cm", que dá exatamente as seis
peças do achado. O valor de `vista_urca` no achado (39,5 m) não bate com a medição: o GLB dá 395 m. Não consegui
reproduzir os 39,5 m.

## Tabela

| Peça | Deslocamento (origem - centro da base) | Onde é usada | Compensado? | Ação proposta |
|---|---|---|---|---|
| `rack_parede` | 0,31 m (0,21 m em x/z, 0,23 m em y); origem na face da parede, por projeto | `Laboratorio.cs:468` (naBase false, centro y=1,9); `SalaGuanabaraJr.cs:255` (naBase false, y=1,75) | Sim. `Colocar` ancora no centro da caixa em x, z e y com `naBase: false` | Nenhuma |
| `ventilador_parede` | 0,30 m (0,20 m em z, 0,22 m em y); origem na placa da parede, por projeto | `Laboratorio.cs:483` (naBase false); `Grafica.cs:297` (naBase false); `SalaGuanabaraJr.cs:262` (naBase false) | Sim, pelo mesmo motivo | Nenhuma |
| `vista_urca` | 395 m em y (a origem fica no nível do mar, 395 m acima do ponto mais baixo da caixa); caixa 6000 x 790 x 6000 m | `SalaGuanabaraJr.cs:192` com `Instanciar` (sem âncora), em (-760, -8, -2300), rotação 180° em y | Não aplica âncora, mas a origem é a intenção: é o ponto do nível do mar sob o Pão de Açúcar. Sem erro visível | Nenhuma no GLB. Opcional: corrigir o comentário "escala real reduzida" (é 1:1 a 2,3 km) |
| `ar_condicionado_janela` | 0,21 m em y; origem no centro da caixa, "atravessa a parede" (comentário do Blender) | `Laboratorio.cs:480` (naBase false, y=2,5); `SalaGuanabaraJr.cs:260` (naBase false, y=2,0) | Sim, pelo centro da caixa com `naBase: false` | Nenhuma |
| `filtro_linha` | 0,20 m em x; origem no corpo, o cabo sai para +x | `Grafica.cs:257` (rot 0); `SalaGuanabaraJr.cs:228` (rot 90) | Sim. Ancora no centro em x e z e no fundo em y (naBase padrão) | Nenhuma |
| `relogio_parede` | 0,16 m em y; origem perto da face da parede | `Laboratorio.cs:454` (naBase false, y=2,75); `Grafica.cs:296` (naBase false, y=2,45); `SalaGuanabaraJr.cs:285` (naBase false, y=2,45) | Sim, pelo centro da caixa com `naBase: false` | Nenhuma |

As outras 27 peças têm deslocamento de até 2 cm e não entram aqui. Todas passam por `Colocar`.

## Por que o código compensa

`MontadorSala.Colocar` (linhas 132-149 de `game/scripts/lugares/MontadorSala.cs`) mede a caixa pelos nós internos
com `Medir`, com o `Transform` de cada nó. Depois posiciona o modelo para o ponto de ancoragem cair em `posicao`:

- `naBase: true` (padrão): ancora no centro em x e z e no mínimo em y.
- `naBase: false`: ancora no centro da caixa em x, y e z.

A origem do GLB não entra no cálculo, então um deslocamento da origem não muda onde a peça aparece.
Por isso corrigir a origem no GLB mudaria a posição das peças que hoje estão certas.
Essa leitura é do código, sem rodar o Godot. Não rodei o Godot com interface, por regra da tarefa.

## Vista da janela (`vista_urca`)

- Escala: a esfera do Pão de Açúcar tem 790 m de altura, centrada no nível do mar. Acima do mar aparecem os
  395 m reais do Pão. O mar é uma placa de 6000 x 6000 m, com a face em y de -2 a 0. Esse tamanho é para a
  placa cobrir a janela de 2,4 m vista a 2,3 km, sem borda visível. O comentário do Blender diz "escala real
  reduzida para fundo de janela", mas a escala é 1:1 em metros. A frase seria mais exata como "escala real, a 2,3 km".
- Distância: a câmera não tem `far` explícito nas cenas (busca em `.tscn` e `.cs`). O padrão do Godot é 4000 m.
  A borda mais distante da placa fica a cerca de 3780 m da câmera. Cabe, mas com pouca folga. Se a placa crescer,
  o `far` precisa ser conferido.
- Posição: `(-760, -8, -2300)` com rotação de 180° em y. O mar fica 8 m abaixo do piso do segundo andar, como diz
  o comentário logo antes de `vista_urca` em `SalaGuanabaraJr.cs`.

## Proposta para o conferidor (não aplicada)

O conferidor que falta mede "origem até o centro da base" pelo mínimo em y. Isso dá falso positivo em peças de parede e
no `vista_urca`, que tem metade enterrada no mar. Proposta: medir a âncora no mesmo critério do `Colocar`, ou só
acusar peça colocada com `Instanciar` que tenha origem longe da base.

## Escopo

- Não alterei nenhum GLB, nem o `.import`, nem `game/`.
- Não rodei Godot nem `dotnet build`.
- O achado do conferidor não foi reproduzido com o arquivo que não existe nesta branch.
