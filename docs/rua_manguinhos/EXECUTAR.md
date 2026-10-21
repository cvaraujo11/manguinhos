# Executar a POC externa

A cena isolada `res://cenas/poc/RuaManguinhos.tscn` monta a rua por código e não altera os arquivos da campanha. Durante sua execução, suspende o processamento do autoload `Partida` para evitar reposicionamento no primeiro quadro e reaplicação das opções de SSAO; restaura o modo anterior ao sair da árvore. Uma unidade representa um metro. WASD/setas movem a jogadora; o mouse controla a visão. Escape solta o mouse e um clique volta a capturá-lo. Fechar a janela encerra a cena.

Na raiz deste worktree, com os pacotes já disponíveis localmente:

```bash
dotnet build game/Manguinhos.csproj -p:RestoreSources="$HOME/.nuget/packages"
godot --headless --path game --import
DISPLAY=:10.0 XAUTHORITY="$HOME/.Xauthority" godot --path game \
  --scene res://cenas/poc/RuaManguinhos.tscn --resolution 1920x1080 \
  -- --qualidade=alta
```

`dotnet build game/Manguinhos.csproj` também funciona com o restore já configurado. A fonte canônica continua sendo `docs/rua_manguinhos/planta.json` e o jogo lê a cópia em `res://cenas/poc/RuaManguinhos.planta.json`.

**Revisão final E — sincronização pelo orquestrador.** A base da rodada 4 já foi integrada. Nesta revisão, a cópia de execução troca o nome fictício para **Mercearia do Largo** e substitui os varais N6/N10 por antenas e S4/S8 por feixes de ferro. `observacoes_integracao_final_D` registra as alterações. Sincronizar esses campos com `docs/rua_manguinhos/planta.json`, então copiar a fonte canônica **byte a byte** para o caminho de execução. Não sobrescrever esta revisão com a planta anterior à sincronização.

```bash
diff -u docs/rua_manguinhos/planta.json game/cenas/poc/RuaManguinhos.planta.json
```

Depois da sincronização pelo orquestrador, as cópias voltam a ser conferidas byte a byte com `cmp`.

Cada asset é procurado em `res://assets/modelos/ia/rua_manguinhos/<asset>.glb`. Após trazer os arquivos B/C para este worktree e importar, reinicie a cena: o modelo passa a ocupar sua transformação da planta, sem escala corretiva. Os arquivos ausentes recebem o bloqueio liso da planta. Pavimento ausente recebe perfil próprio: pista em Y=0 e passeios em Y=0,15. Os outros envelopes têm origem no centro da base e recebem o giro local apenas uma vez.

As colisões importadas são preservadas. Uma peça sólida sem colisão importada recebe a caixa local da planta; peças `colisao: nenhuma` têm colisões desabilitadas. Os limites invisíveis seguem a união dos quatro retângulos jogáveis, incluindo os recuos. Rampas físicas de 0,80 m em Z, nas travessias X=15/30/45/65, permitem subir os 15 cm sem alterar `Jogador.cs`. O restante do meio-fio mantém seu degrau. A câmera está a 1,60 m dos pés.

## Capturas

Os argumentos da POC entram **depois de `--`**. Use um diretório absoluto para salvar fora do projeto:

```bash
DISPLAY=:10.0 XAUTHORITY="$HOME/.Xauthority" godot --path game \
  --scene res://cenas/poc/RuaManguinhos.tscn --resolution 1920x1080 \
  -- --qualidade=alta --capturas="$PWD/docs/rua_manguinhos/capturas/alta"
```

Percorre todas as oito câmeras da planta, inclusive `geral`, `olhos`, `close_fachada` e `horizonte`; espera 36 quadros em cada uma, aguarda `FramePostDraw`, salva PNG e sai. HUD e `CanvasLayer`s da cena ficam ocultos. O viewport de avaliação usa 1920×1080 independentemente do tamanho que o gerenciador de janelas permite. Não use `--headless` para avaliar luz, sombras ou desempenho.

## Medição e qualidades

```bash
DISPLAY=:10.0 XAUTHORITY="$HOME/.Xauthority" godot --path game \
  --scene res://cenas/poc/RuaManguinhos.tscn --resolution 1920x1080 \
  -- --qualidade=alta --medir=80
```

`--medir=SEGUNDOS` aquece por 2 s, desliga VSync e limite de FPS e mede quadros de render durante o intervalo solicitado. A jogadora anda pelo controle existente a 2,5 m/s, sem teleporte entre pontos: calçada norte X=1→79, retorno a X=65, travessia para sul, calçada sul até X=1, ida até X=15 e travessia de volta ao norte. Reserve 80 s para concluir os aproximadamente 186 m. Durações curtas são úteis para comparação, mas não validam o trajeto inteiro; confira `percurso.completo` e os marcos no JSON. A posição inicial é definida uma única vez antes do aquecimento.

O resultado é impresso com prefixo `RUA_MEDICAO` e gravado em `user://rua_desempenho.json`; o caminho absoluto aparece no console. Cada execução sobrescreve esse arquivo: copie-o antes da próxima. O JSON registra resolução real do viewport, GPU, qualidade, modelos/bloqueios, FPS médio/mínimo/1% baixo, tempos de quadro, draw calls, primitivas, objetos, memória e marcos de circulação. As estatísticas vêm de um `Stopwatch` monotônico por quadro e monitores de `Performance`; memória representa os contadores do Godot, não toda a VRAM reservada pelo driver.

| Argumento | Sombras | SSAO | MSAA | Escala 3D | Névoa de profundidade |
|---|---|---|---|---|---|
| `--qualidade=baixa` | 2 divisões, 40 m, atlas 2048 | Não | Não | 0,75, FSR | 80–700 m |
| `--qualidade=media` | 4 divisões, 65 m, atlas 2048 | Sim | 2× | 0,90, FSR | 95–850 m |
| `--qualidade=alta` | 4 divisões, 90 m, atlas 4096 | Sim | 4× | 1,00 | 95–850 m |

`--sem-ssao` desliga a oclusão independentemente da qualidade. `--sem-lotes` mantém as mesmas malhas e colisões como instâncias individuais para medir o efeito de agrupar. `--tonemap=filmic` permite comparar Filmic com o padrão AgX. Capturas têm prioridade sobre `--medir` se ambos forem passados.

Repetições são agrupadas por malha/material em `MultiMeshInstance3D`, em células de 16 m em X e 32 m em Z. Materiais glTF e transforms internos são preservados, incluindo overrides por superfície. A montagem não altera texturas ou GLBs. Pontos de energia usam as três âncoras locais `[-0,38/0/+0,38;8,85;-0,675]` do manifesto B, transformadas pelo poste (Y mundial=9 m). A cruzeta de B é paralela ao eixo da rua; o feixe abre lateralmente até ±0,32 m no meio do vão para não desenhar tubos coincidentes. Os seis condutores conservam endpoints e flecha vertical de 0,45 m. Três ramais saem do ponto telecom local `[0,18;6,18;-0,855]` e chegam ao pé de galinha das casas N2, S6 e N11. Não há colisão ou luz acesa nos cabos/postes.

As 22 casas A/B recebem um multiplicador sutil derivado da cor hexadecimal de `variante`, limitado a ±16%, enviado por `MultiMesh` via cor de instância. Um shader PBR compartilhado usa uma máscara de reboco frontal e outra no bloco superior A; rodapé, laje e empenas do térreo ficam fora da máscara. Esquadrias escuras são pouco afetadas; não há máscara semântica por material no atlas único, portanto essa separação não é exata. Albedo, normal e ORM continuam os mapas do modelo. `--sem-variacao-casas` usa os materiais originais nas casas para comparação de custo; muros e acessórios continuam iguais.

Os pavimentos respeitam os oito A/dois B da planta. UV0 é atlas exclusivo e não pode receber deslocamento arbitrário; somente a pista plana usa o conjunto tileável de asfalto em coordenadas mundiais XZ/4 m, nos três canais PBR. O topo dos passeios usa concreto em mundo XZ/2 m. Sarjetas, remendos, juntas e grelhas preservam o atlas e a geometria. As continuações usam exatamente as mesmas três texturas e coordenadas XZ/4 m na pista e XZ/2 m no passeio, sem reiniciar UV em X=0/80; o piso dos recuos usa o mesmo concreto. Arremates métricos recebem núcleo de bloco, reboco parcial e pingadeira; suas faces de reboco são agrupadas por célula, sem escalar módulos GLB.
O castelo existente recebe posição e giro da planta, com escala 1; sua frente nativa é +X. Casario, PAC e ferrovia usam malhas agrupadas sem sombra projetada ou colisão. Sem SDFGI, SSR ou névoa volumétrica. Não há luz acesa nos postes durante o dia.


A rodada 2 prolonga visualmente o eixo em aproximadamente 187 m a leste e 185 m a oeste, com curvas no trecho final. Pista, passeios e casario desses trechos são malhas de fundo sem colisão. Os limites invisíveis continuam em X=0/80. Três fileiras de telhados por lado, 2600 tufos simples de mato e um material procedural de terreno quebram o plano vazio fora da quadra. Não são assets GLB adicionais.

A luz ambiente usa cor neutra `#C8C9C4`, energia 0,60 e contribuição do céu 0,18; reflexos continuam vindo do céu. A fachada do castelo ocupa aproximadamente 8% da largura de `horizonte`, mantendo escala 1. As capturas desta revisão estão em `capturas/alta`; `capturas/final` conserva a base do orquestrador e `capturas/filmic` é histórica da rodada 4; as imagens da rodada 3 foram preservadas em `capturas/rodada3_alta` e `capturas/rodada3_filmic`; as da rodada 2 estão em `capturas/rodada2_alta` e `capturas/rodada2_filmic`; as do marco 1 continuam em suas pastas históricas.


## Inspeção da integração final

A montagem final inclui 245 instâncias GLB de 25 IDs/variantes e 50 reservas procedurais da planta: envelope de colisão da protagonista (com fachada procedural), arremates com medidas próprias, fechamentos e pisos de recuos. Os arremates usam PBR tileável. `RUA_MONTAGEM` informa a contagem total; `RUA_ASSET` registra a distribuição efetiva. Muros e pilares usam FNV-1a estável do ID da peça. As variantes A/B/C/D de muro e A/B de pilar são consideradas quando importadas; com mais de duas variantes, o sistema evita repetir o muro anterior sem impor um ciclo periódico. Os pilares esquerdo/direito do portão 24 escolhem variantes diferentes quando ambas existem.

Os acessórios A ficam na laje local Y=5,96 e B em Y=2,98; o topo da platibanda não é piso. Caixa e varal da casa B são separados e não foram duplicados no prédio. Os ferros N5/S7 recuam 40 cm para manter os pés dentro da laje. A revisão final tem seis antenas, treze varais e sete feixes de ferro. As trocas N6/N10/S4/S8 interrompem a repetição dos varais; os apoios continuam nas lajes já verificadas. A intensidade de bloco superior A vem de `variacao_integracao.tom_bloco` (0…1), transportada no alfa da cor de instância de um shader opaco; altera somente o albedo, de 0,72 a 1,08 vezes o atlas original. Casas mantêm giros 0°/180° orientados à rua; cinco varais B alternam para 90°, e quatro caixas trocam de lado na laje. Nenhuma malha/colisão de casa é girada arbitrariamente. A protagonista mantém o apoio do seu bloqueio em Y mundial=3,20.

Os pisos privados são visuais em Y=0,15, sem ampliar a área jogável. Seus recortes excluem pisos existentes de becos/comércio para evitar z-fighting. Os materiais da árvore continuam com alpha scissor 0,5 e duas faces; sem override de vegetação.

```bash
DISPLAY=:10.0 XAUTHORITY="$HOME/.Xauthority" godot --path game \
  --scene res://cenas/poc/RuaManguinhos.tscn --resolution 1920x1080 \
  -- --qualidade=alta --capturas="$PWD/docs/rua_manguinhos/capturas/alta" \
  --verificar="$PWD/docs/rua_manguinhos/capturas/inspecao_rodada4.json"
```

`--verificar-c` permanece como alias. A inspeção espera três quadros de física e registra limites, tonalidades e materiais dos GLBs. Testa as 11 formas de C com cápsula frontal e as 314 de B com esfera na menor dimensão de cada forma (incluindo pisos e paredes laterais); registra o método em cada prova. Consulta 318 caixas de 1,2 m nas calçadas, 162 raios de apoio junto às nove emendas do pavimento e os pés de 40 acessórios contra os triângulos visuais das suas lajes. Confira `falhas=[]`, `passagem.invasoes=[]` e `apoios[].sem_apoio=0`; exit 0 não substitui esses resultados. A inspeção detalhada não deve acompanhar benchmarks.

Os vasos e caixas d'água sem colisão importada recebem a reserva da planta; as touceiras e peças leves de laje ficam sem colisão. A copa não recebe colisão. Pares históricos de `olhos`/`horizonte` ficam em `capturas/comparacao`; leia a nota sobre as mudanças de enquadramento e luz desde o marco 1.

## Fachada da casa 24 e diagnóstico

A N3 mantém envelope e colisão 9,40×3,05×6,80 m. `CasaProtagonistaRua` monta parede com reboco PBR/UV mundial, janela opaca recuada com grade e peitoril, porta com puxador, laje e pingadeira. Reutiliza as texturas existentes e a caixa `N3_caixa_dagua`; não carrega interiores nem duplica o reservatório. Continua contada entre as 50 reservas sem GLB no log.

Para comparar render sem mudar os presets: `--sem-sombras`, `--sem-msaa` e o já existente `--sem-ssao`. `--diagnostico-render` configura viewport/HUD/mouse para um observador externo de câmeras fixas, sem iniciar percurso ou capturas. Os dados atuais incluem tempo de GPU/CPU do viewport, habilitado por `RenderingServer.ViewportSetMeasureRenderTime`, e amostras de chamadas em oito câmeras com/sem cada opção. Não são medições da RX 580.

## Conferência das correções E

O sol usa `ShadowBias=0,8` e `ShadowNormalBias=0`, mantendo filtro SoftMedium e blur 1,1 em alta. A combinação foi escolhida após oito comparações próximas; normal bias positivo produzia pontilhado no perfil do poste. A sombra continua ligada nas peças e no chão.

A malha nativa do Castelo é criada pelo código existente, e a integração retira somente as faces verdes baixas da plataforma/caixas de mata. A arquitetura, escala e transformação são preservadas. A colina usa anéis com contorno/alturas irregulares; 340 instâncias de um conjunto de 96 cartões reutilizam o material/atlas alfa da árvore, com UV no quadrante do ramo. Não há esferas, colisão ou sombra distante. O casario imediato recebe mapas PBR de reboco em escala mundial e conserva as cores por vértice.

Há uma plaqueta por lote, texto vetorial vindo exclusivamente de `numero_ficticio`; as inscrições antigas dos portões foram substituídas. O comércio S5 é **27 na planta atual**, diferente do 25 citado no parecer E; não se inventou outro número. Centros locais provisórios das plaquetas: casa A `[-2,40;1,85;3,252]`, B `[-1,90;1,85;3,252]`, comércio `[-2,90;1,85;2,607]`. São posições derivadas do gerador B e conferidas sobre as placas atuais; a coordenada Z inclui pequena folga diante da geometria dos números antigos, que fica oculta. Um campo opcional `plaqueta_local` por casa na planta substitui essas posições se B documentar outra âncora na nova entrega. N3 usa a face do portão 24. Muros altos podem ocultar parte das plaquetas da casa nos ângulos da rua; os closes de revisão ficam dentro do recuo para conferir a inscrição.

```bash
DISPLAY=:10.0 XAUTHORITY="$HOME/.Xauthority" godot --path game \
  --scene res://cenas/poc/RuaManguinhos.tscn --resolution 1920x1080 \
  -- --qualidade=alta --capturas="$PWD/docs/rua_manguinhos/capturas/revisao_E" --detalhes
```

`--detalhes` seleciona sete câmeras de inspeção (poste, árvore/junta, raízes, extremidades 0/80 e plaquetas de residência/comércio), sem alterar as oito câmeras da planta. Usa o mesmo capturador C# e estabilização. A pasta `tentativa_auxiliar` contém diagnóstico de um harness GDScript que salvou imagens mas falhou no encerramento; não valida o término da cena. A série C# foi refeita com término normal.

As entregas finais de B/C já estão integradas. A inspeção atual em `capturas/inspecao_final.json` registra 245 instâncias, 325 formas de colisão, 318 amostras de passagem sem invasões, 40 apoios, 162 emendas verificadas e `falhas=[]`. Os 25 GLBs foram importados e conferidos; não há IDs novos ausentes. A planta executada `game/cenas/poc/RuaManguinhos.planta.json` e sua cópia canônica `docs/rua_manguinhos/planta.json` são idênticas. O relatório de desempenho registra os limites visuais e que a RX 580 ainda não foi medida.
