# Assets urbanos e orgânicos — agente C

Produção para o projeto Manguinhos, 20/10/2026. Aprovações técnica e visual pendentes do orquestrador.

| Asset | Geometria e mapas | Origem e licença |
|---|---|---|
| `rua_arvore_calcada.glb` | Tronco, galhos, raízes, canteiro e cartões; ramo alfa, casca albedo/normal e canteiro PBR | Obra própria do projeto, CC0 1.0 |
| `rua_vaso_espada.glb` | Vaso e folhas procedurais; barro PBR; textura foliar retificada da candidata FLUX | Geometria e mapas procedurais: CC0 1.0. Imagem FLUX.1-schnell: modelo Apache 2.0 |
| `rua_conteiner_lixo.glb` | Recipiente de 240 L sem marcas; atlas PBR assado | Obra própria do projeto, CC0 1.0 |
| `rua_conjunto_bar.glb` | Mesa e quatro cadeiras sem marcas; atlas PBR assado | Obra própria do projeto, CC0 1.0 |
| `rua_engradados.glb` | Três caixas sem marcas e nove garrafas marrons sem rótulo; atlas PBR do plástico e material de vidro | Obra própria do projeto, CC0 1.0 |
| `rua_touceira_mato.glb`, `rua_touceira_mato_b.glb` | Lâminas curvas e textura fibrosa | Obra própria do projeto, CC0 1.0 |

Os geradores estão em `ferramentas/ia3d/rua_manguinhos/urbanos_*.py`; sementes, medidas, tentativas e medições estão em `manifesto_C.json`. As texturas finais 1024 px são incorporadas aos GLBs; cópias e fontes ficam em `ferramentas/ia3d/entradas/rua_manguinhos/`. Nenhuma textura ou geometria de terceiros foi baixada nesta produção. Não há marcas, logotipos nem inscrições nas peças.

A reconstrução TRELLIS da espada, seed 81000, foi recebida e preservada como tentativa 1 reprovada. Ela não integra a geometria final. Seu código/modelo usa licença MIT. A imagem recebida FLUX, seed 19102601, é a fonte do recorte foliar; não houve nova inferência FLUX ou TRELLIS nesta entrega.

## Dedicação da obra própria

Na extensão permitida por lei, os autores dedicam ao domínio público a geometria, os mapas procedurais e os geradores próprios desta entrega, por meio da [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). A dedicação abrange somente a obra própria, sem alterar as licenças dos programas e modelos usados.

## Modelos e ferramentas

- FLUX.1-schnell, Black Forest Labs: [Apache License 2.0](https://huggingface.co/black-forest-labs/FLUX.1-schnell/blob/main/LICENSE.md).
- TRELLIS, Microsoft: [MIT](https://github.com/microsoft/TRELLIS/blob/main/LICENSE).
- Blender é a ferramenta de modelagem, bake e prévia; sua licença não é transferida aos assets exportados.

## Integração

Frente +Z e altura Y; metros; raiz em escala 1; centro da base na origem. Folhagem da árvore exportada como `alphaMode: MASK`, corte 0,5, dupla face, com normais esféricas. O vidro marrom usa IOR 1,47, transmissão 0,25 e clearcoat 0,45 no glTF. Os demais materiais são opacos. Metallic e roughness explícitos; mapas de normal onde a superfície pede. Colisões simplificadas com sufixo `-colonly`; vaso e mato sem colisão. Nenhuma versão quantizada em 12 cores.

## Revisão após o parecer da rodada 1

Árvore adulta com copa de aproximadamente 5,9 m e bifurcação baixa; cadeira monobloco branca com casca curva, braços contínuos e pernas abertas; barro com sais e terra na borda; mato baixo com folhas secas; engradados arredondados, riscados e com garrafas; contêiner com tampa fotodesbotada, riscos, escorrimento e sujeira na base. A geometria e os UVs das folhas da espada foram preservados. As novas versões aguardam avaliação do orquestrador. Fontes e GLBs anteriores estão em `entradas/rua_manguinhos/rodada1_preservada/`.
