# Auditoria visual dos cinco interiores

Use a raiz do projeto, com o [jogo compilado e importado](../../docs/DESENVOLVIMENTO_VM.md), em sessão gráfica Linux na RX 580. O roteiro usa a tela inteira em 1920 × 1080. Não minimize a janela nem use o teclado durante as voltas. A janela não aceita foco e o perfil de cada processo é descartável. Reserve cerca de 18 minutos para as medições, além do tempo das capturas.

```bash
mkdir -p builds/M5.4
destino=$(mktemp -d "$PWD/builds/M5.4/auditoria.XXXXXX")
git rev-parse HEAD > "$destino/revisao.txt"
git status --porcelain > "$destino/estado.txt"
git diff HEAD --binary > "$destino/alteracoes.patch"
bash tests/godot/auditoria_visual.sh "$destino" medir &&
bash tests/godot/auditoria_visual.sh "$destino" fotos &&
bash tests/godot/auditoria_visual.sh "$destino" filme &&
python3 tests/godot/resumir_auditoria.py "$destino"
```

Cada modo aceita nomes de cenas após o modo, por exemplo `teste Laboratorio Telecentro`. O modo `teste` percorre a rota em 15 segundos e valida a interação, sem produzir métricas. O arquivo de log existente impede sobrescrever o mesmo modo no mesmo local. Use outro destino se precisar repetir uma rodada. O patch não inclui arquivos novos. Guarde também a cópia de trabalho do jogo e os arquivos novos para preservar uma referência.

- **Medição** — Executar com V-Sync e limite de FPS desativados. O roteiro confere o adaptador, o renderizador e a escala. A câmera da jogadora segue uma curva fixa de ida e volta. O corpo fica na origem da rota. Assim a comparação gráfica independe de colisões e não substitui testes de circulação. A interação usa a mira real e a ação `interagir`. Começa no segundo 27 e termina no segundo 32. O aquecimento percorre o trajeto sem usar o equipamento. A primeira abertura permanece na amostra.
- **Coleta** — Cada intervalo entre sinais `frame_post_draw` inclui o trabalho do processo. Não equivale ao tempo exclusivo da GPU. Percentis pelo método do posto mais próximo, arredondado para cima. A memória do Godot é lida por quadro. O processo externo lê RSS em /proc e VRAM total ocupada no adaptador amdgpu aproximadamente uma vez por segundo. Os instantes UTC do log têm resolução de um segundo. Registre qualquer lacuna. Mantenha o CSV bruto.
- **Imagens** — A entrada, o posto e o detalhe usam poses em metros e ângulos em graus. Os prefixos indicam minutos de luz desde a meia-noite. A partida permanece às 8h do sábado. Alterar apenas a iluminação evita mudanças em prazos e estados e permite comparar locais fechados. Os horários no HUD e a disponibilidade comercial não são objeto desta simulação. As capturas de ação são sempre às 8h.
- **Reprodução** — Compare `cameras.csv` em duas execuções, inclusive FOV. Compare a distribuição dos modelos em `instancias.json`. Mudanças de objetos animados podem alterar os pixels. O inventário conta raízes de cenas GLB instanciadas. Materiais, malhas criadas em C# e arquivos carregados sem uma instância identificável requerem inspeção visual.
- **Gravação** — O modo filme salva JPEGs em 768 × 432, derivados do quadro 1080p. A curva da câmera avança quatro vezes mais rápido. A simulação de cada ação segue 12 quadros por segundo. No fim do quarto, o roteiro pede a viagem para a gráfica. O tempo da viagem é medido separadamente no modo fotos. Para gerar os MP4 de inspeção com FFmpeg disponível, use o bloco a seguir.

```bash
for local in Quarto Casa Grafica Laboratorio Telecentro; do
  ffmpeg -n -loglevel error -framerate 12 -i "$destino/$local/quadros/%04d.jpg" \
    -c:v libx264 -pix_fmt yuv420p -crf 17 -movflags +faststart "$destino/$local/percurso.mp4"
done
```

Repita a [medição histórica de luz](../../docs/ILUMINACAO.md) separadamente. O teste de câmera fixa usa um SubViewport. Não combine seus FPS com os dos percursos ou os de executáveis exportados.
