# M5.2 · Luz dos interiores

A referência é o quarto às 8h na revisão `c7c3e9d`. Antes, o sol passava ao lado da mesa. A rotação horizontal de −64° nesse horário leva o centro da projeção da janela à altura do tampo. A rotação volta à trajetória comum ao meio-dia. O teste geométrico usa a posição da janela e a altura do móvel.

| Etapa | Implementação |
|---|---|
| M5.2.1 | Câmera fixa, com capturas às 6h30, 8h, 12h, 17h30 e 20h. Detalhes da mesa às 8h e 20h. |
| M5.2.2 | AgX comum aos interiores, energia ambiente de referência de 0,31 no quarto e 0,41 nas demais salas, antes da modulação pelo horário. |
| M5.2.3 | A grade real projeta a sombra. O quarto usa alcance de 6 m e diâmetro angular de 0,52°. |
| M5.2.4 | SSAO de raio curto, luz de preenchimento junto à janela e SSIL opcional no Forward+. |
| M5.2.5 | A tela emite a própria textura. Luz local fria, LEDs, metal do gabinete, rejunte e bordas dos blocos foram ajustados. |
| M5.2.6 | O shader do feixe calcula a interseção da linha de visão com o volume da janela até a superfície opaca. Um MultiMesh de 64 partículas segue a mesma inclinação. O efeito é aproximado, sem simulação volumétrica global. |
| M5.2.7 | Amanhecer, entardecer, brilho das janelas vizinhas e sombra progressiva da lâmpada acompanham o relógio. A casa também segue o ciclo. |
| M5.2.8 | Perfis, controles de acessibilidade, teste de regressão dos cinco interiores e medição na RX 580. Validação em EC2 G5 pendente de cota. |

## Medição local

Linux, RX 580 2048SP, RADV, Godot 4.7.2 .NET, Vulkan Forward+, V-Sync desativado. Câmera fixa no quarto às 8h, interface oculta e relógio parado. A medição usa um SubViewport de 1920 × 1080, 45 quadros de aquecimento e 180 quadros de amostra por configuração. No modo leve a escala interna é 70% por eixo. O percentil 95 mede o intervalo entre quadros, incluindo trabalho da CPU. Os valores abaixo são de uma execução por versão e não estimam o desempenho de uma jornada completa.

| Configuração | FPS médios | Percentil 95 |
|---|---:|---:|
| Referência anterior, padrão | 165,8 | 6,74 ms |
| M5.2 padrão | 139,2 | 7,91 ms |
| M5.2 com SSIL | 103,1 | 10,48 ms |
| M5.2 leve | 355,7 | 3,67 ms |

## Reprodução

Na raiz, após importar e compilar, execute em uma sessão gráfica com Vulkan. O primeiro comando verifica os estados da iluminação. O segundo produz as capturas e mede os perfis. Remova `medir` para obter apenas as capturas.

```bash
XDG_DATA_HOME=$(mktemp -d) godot --headless --path game --script "$PWD/tests/godot/iluminacao.gd"
XDG_DATA_HOME=$(mktemp -d) godot --disable-vsync --resolution 1280x720 --audio-driver Dummy \
  --rendering-method forward_plus --path game --script "$PWD/tests/godot/luz.gd" -- "$PWD/builds/m52/capturas" medir
```

Confira o nome do adaptador na linha GPU. Em G5, use o driver NVIDIA com Vulkan e um servidor X com aceleração. Um resultado com llvmpipe representa renderização por CPU.
