# Laboratório do Colégio Imperial — origem e licenças

Peças produzidas para o projeto **Manguinhos**, em 17/10/2026. Colégio Imperial é uma instituição fictícia. Etiquetas, quadro e geometria procedural são produção própria; não há marcas de fabricantes nem modelos de kits nesta leva.

| Arquivo | Origem |
|---|---|
| `bancada_laboratorio.glb` | Geometria própria no Blender, textura de fórmica FLUX seed 17104702; desgaste no bake. |
| `cadeira_polipropileno_azul.glb` | Referência FLUX seed 17104801 → TRELLIS, seed 81001; segunda tentativa. Normalização, correção seletiva do azul e desgaste no Blender. |
| `gabinete_preto_antigo.glb` | Geometria e materiais procedurais próprios, etiqueta de patrimônio fictícia; desgaste no bake. |
| `monitor_lcd_17.glb` | Geometria e materiais procedurais próprios; tela retangular 4:3 de 17″, metadados em `monitor_lcd_17_tela.json`. |
| `estabilizador.glb` | Geometria e materiais procedurais próprios; LED verde, etiqueta fictícia e desgaste no bake. |
| `quadro_branco.glb` | Plano e moldura próprios, resíduos de marcador e diagrama apagado feitos em Pillow; desgaste adicional no bake. |
| `samambaia_vaso.glb` | Substituída pela versão procedural da gráfica: 20 frondes curvas, 960 pinas recortadas, seed de geometria 17106109. Origem e licenças atuais em `../grafica/LICENCAS.md` e `ferramentas/ia3d/grafica.json`. |

Ferramentas e pesos usados:

- **FLUX.1-schnell — Apache 2.0**: [modelo original e licença](https://huggingface.co/black-forest-labs/FLUX.1-schnell). Download do [espelho público Niansuh](https://huggingface.co/Niansuh/FLUX.1-schnell/tree/e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5), revisão `e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5`. O gerador existente confere os sete arquivos de pesos por SHA-256 contra o original; registro em `ferramentas/ia3d/entradas/laboratorio/proveniencia_flux.json`.
- **TRELLIS — MIT**: [código e licença](https://github.com/microsoft/TRELLIS/blob/main/LICENSE), revisão `442aa1e1afb9014e80681d3bf604e8d728a86ee7`; [TRELLIS-image-large](https://huggingface.co/microsoft/TRELLIS-image-large), revisão `25e0d31ffbebe4b5a97464dd851910efc3002d96`. Exportação das cores do decodificador de malha para UV com Open3D/xatlas, como nas levas anteriores.
- **FlexiCubes — Apache 2.0**: [licença da revisão usada](https://github.com/MaxtirError/FlexiCubes/blob/815e075a2a400d06c48d94c347674344ed6ae5c5/LICENSE.txt). Renderizadores Gaussian/Octree não são usados pelo exportador desta leva.
- **Blender 5.2.2 LTS**: ferramenta de construção, bake e renderização; os GLBs são resultados do trabalho no Blender.
- Texto das etiquetas rasterizado com fonte do sistema pelo Pillow; nenhum arquivo de fonte é embarcado nos GLBs.

Prompts, sementes, medidas finais, escolhas visuais e problemas conhecidos: `ferramentas/ia3d/laboratorio.json`. As imagens de entrada escolhidas, as candidatas e a proveniência de cada reconstrução ficam em `ferramentas/ia3d/entradas/laboratorio/`.

A planta foi substituída na leva da gráfica em 17/10/2026. O relatório e as folhas visuais do laboratório preservam o registro histórico da versão anterior; consulte `previas/grafica/` para a nova planta.
