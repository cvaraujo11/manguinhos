# Gráfica rápida de Manguinhos — origem e licenças

Peças produzidas para o projeto Manguinhos em 17/10/2026. Geometria procedural, materiais, textos e embalagens genéricas são produção própria. Nenhum logotipo ou desenho de fabricante foi utilizado. O termo “XEROX” no cartaz reproduz o texto de serviço solicitado no brief, sem logotipo.

| Arquivo | Origem |
|---|---|
| `balcao_atendimento.glb` | MDF e fórmica procedurais, formulários e caneta; desgaste assado. |
| `impressora_multifuncional.glb` | Geometria e materiais próprios, scanner/ADF, bandejas e console genéricos; desgaste assado. |
| `guilhotina_papel.glb` | Geometria própria, grade de corte Pillow e lâmina/alavanca; desgaste assado. |
| `encadernadora_espiral.glb` | Geometria própria, dentes e alavanca; desgaste assado. |
| `plastificadora.glb` | Geometria e materiais próprios, fendas de entrada/saída; desgaste assado. |
| `estante_resmas.glb` | Geometria própria, embalagens e rótulos genéricos feitos em Pillow; desgaste assado. |
| `maquininha_cartao.glb` | Geometria própria, visor Pillow, teclado genérico; desgaste assado. |
| `cadeira_balcao.glb` | Assento de referência FLUX seed 17106002 → TRELLIS seed 81000, tentativa 0; quatro pernas e apoios procedurais. Escolha e detalhes em `ferramentas/ia3d/grafica.json`. Desgaste assado no Blender. |
| `cartaz_precos.glb` | Chapa/plano e texto de preços em Pillow; desgaste assado. |
| `samambaia_vaso.glb` | Geometria procedural própria: 20 frondes curvas e pinas de contorno recortado. Substitui também a peça do laboratório. Sem imagem de IA na peça final. |

Ferramentas e pesos usados:

- **FLUX.1-schnell — Apache 2.0**: [modelo original e licença](https://huggingface.co/black-forest-labs/FLUX.1-schnell). Download do [espelho público Niansuh](https://huggingface.co/Niansuh/FLUX.1-schnell/tree/e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5), revisão `e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5`. O gerador existente confere os sete arquivos de pesos por SHA-256 contra o original; registro em `ferramentas/ia3d/entradas/grafica/proveniencia_flux.json`.
- **TRELLIS — MIT**: [código e licença](https://github.com/microsoft/TRELLIS/blob/main/LICENSE), revisão `442aa1e1afb9014e80681d3bf604e8d728a86ee7`; [TRELLIS-image-large](https://huggingface.co/microsoft/TRELLIS-image-large), revisão `25e0d31ffbebe4b5a97464dd851910efc3002d96`. Exportação das cores do decodificador de malha para UV com Open3D/xatlas, como nas levas anteriores.
- **FlexiCubes — Apache 2.0**: [licença da revisão usada](https://github.com/MaxtirError/FlexiCubes/blob/815e075a2a400d06c48d94c347674344ed6ae5c5/LICENSE.txt). Renderizadores Gaussian/Octree não são usados pelo exportador desta leva.
- **Blender 5.2.2 LTS**: ferramenta de construção, bake e renderização; os GLBs são resultados do trabalho no Blender.
- Texto das etiquetas rasterizado com fonte do sistema pelo Pillow; nenhum arquivo de fonte é embarcado nos GLBs.

A fonte rasterizada nesta leva é **Adwaita Sans**, já versionada em `game/fontes/`, sob SIL Open Font License 1.1; consulte `game/fontes/LICENSE.txt`. Nenhum TTF é embarcado nos GLBs.

Prompts, sementes, medidas, avaliações e consumo em `ferramentas/ia3d/grafica.json`. Fontes de imagem e proveniência em `ferramentas/ia3d/entradas/grafica/`. O relatório do laboratório permanece como registro histórico da versão substituída da planta; a proveniência vigente da samambaia é esta leva.
