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

**Rodada 3 — sincronização da nova câmera e das touceiras pendente pelo orquestrador.** A revisão D2 já foi sincronizada com a fonte canônica. Nesta rodada, a cópia de execução alterna `mato_02/04/06/08` para `rua_touceira_mato_b` e adiciona `arvore_comercio`: posição `[29.6,1.75,-2.55]`, alvo `[32.2,2.1,-7.2]`, FOV 82°. Ela está a 4,56 m da mesa; o pequeno afastamento adicional permite contornar o volume provisório do poste. O campo `revisao_d3` documenta a pendência. Não sobrescreva a cópia com a versão canônica anterior à revisão D3.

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

Repetições são agrupadas por malha/material em `MultiMeshInstance3D`, em células de 16 m em X e 32 m em Z. Materiais glTF e transforms internos são preservados, incluindo overrides por superfície. A montagem não altera texturas ou GLBs. Pontos de cabos usam a reserva da planta: condutores principais em Y mundial=7,35 e ramais em 6,20 m acima da base do poste. Os ramais secundários são composição procedural de D; as duas catenárias principais vêm da lista `cabos`. Conferir os pontos reais da cruzeta quando B entregar o poste.

As variantes textuais de reboco não são aplicadas indiscriminadamente ao atlas: preservar tijolo, vidro e metal exige materiais separados ou máscaras fornecidas por B. Essa troca seletiva continua pendente quando os GLBs chegarem.

O castelo existente recebe posição e giro da planta, com escala 1; sua frente nativa é +X. Casario, PAC e ferrovia usam malhas agrupadas sem sombra projetada ou colisão. Sem SDFGI, SSR ou névoa volumétrica. Não há luz acesa nos postes durante o dia.


A rodada 2 prolonga visualmente o eixo em aproximadamente 187 m a leste e 185 m a oeste, com curvas no trecho final. Pista, passeios e casario desses trechos são malhas de fundo sem colisão. Os limites invisíveis continuam em X=0/80. Três fileiras de telhados por lado, 2600 tufos simples de mato e um material procedural de terreno quebram o plano vazio fora da quadra. Não são assets GLB adicionais.

A luz ambiente usa cor neutra `#C8C9C4`, energia 0,60 e contribuição do céu 0,18; reflexos continuam vindo do céu. A fachada do castelo ocupa aproximadamente 8% da largura de `horizonte`, mantendo escala 1. As capturas atuais estão em `capturas/alta` e `capturas/filmic`; as imagens da rodada 2 foram preservadas em `capturas/rodada2_alta` e `capturas/rodada2_filmic`; as do marco 1 continuam em suas pastas históricas.


## Inspeção dos modelos de C

Os sete IDs de C correspondem a 18 instâncias: duas árvores, cinco vasos, quatro touceiras A, quatro B e um conjunto de bar, contêiner e pilha de engradados. B permanece em bloqueios. `RUA_MONTAGEM` registra `glb=18 bloqueios=267`; cada `RUA_ASSET` informa a contagem por ID.

Os pisos privados são visuais em Y=0,15, sem ampliar a área jogável. Seus recortes excluem os pisos existentes dos becos e comércio para evitar z-fighting. As bases dos modelos permanecem nas posições da planta e não recebem ajuste de escala. Os materiais da árvore já são importados com alpha scissor 0,5 e duas faces; não foi necessário alterar import ou aplicar override.

Para conferir as formas importadas e uma faixa contínua de 1,2 m em cada calçada:

```bash
DISPLAY=:10.0 XAUTHORITY="$HOME/.Xauthority" godot --path game \
  --scene res://cenas/poc/RuaManguinhos.tscn --resolution 1920x1080 \
  -- --qualidade=alta --capturas="$PWD/docs/rua_manguinhos/capturas/alta" \
  --verificar-c="$PWD/docs/rua_manguinhos/capturas/inspecao_rodada3.json"
```

A inspeção espera três quadros de física, registra limites visuais e materiais de cada GLB, lança cápsulas contra cada forma de colisão importada e consulta 318 caixas de 1,2 m de largura nas calçadas. Confira `falhas` vazio e `passagem.invasoes` vazio no JSON; exit 0 da captura não substitui a leitura desses resultados. Os vasos sem colisão importada continuam com a caixa de reserva da planta. As touceiras permanecem sem colisão. `-colonly` é convertido pelo importador em formas estáticas com geometria de caixa; a copa não recebe colisão.
