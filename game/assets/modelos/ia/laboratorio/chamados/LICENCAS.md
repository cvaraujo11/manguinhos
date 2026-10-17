# Chamados do laboratório do Colégio Imperial — origem e licenças

Peças produzidas para o projeto **Manguinhos** (marco M3), em 17/10/2026. Colégio Imperial é uma instituição fictícia. Geometria procedural, materiais, etiquetas e embalagens genéricas são produção própria; não há marcas de fabricantes nem nomes de pessoas reais nesta leva.

| Arquivo | Origem |
|---|---|
| `ponto_acesso_teto.glb` | Geometria procedural própria no Blender, textura base FLUX (`plastico_bege`, seed 17107002), etiqueta Pillow; desgaste assado em Cycles. |
| `projetor_teto.glb` | Geometria procedural própria no Blender (projetor, suporte de teto de aço e cabo VGA pendurado), textura FLUX (`plastico_bege`, seed 17107002) e painel Pillow; desgaste assado em Cycles. |
| `tela_projecao.glb` | Geometria procedural própria no Blender (estojo metálico, lona aberta e barra de peso), arte de superfície 2048 px feita em Pillow; desgaste assado em Cycles. |
| `caixa_ferramentas.glb` | Geometria procedural própria no Blender (maleta plástica vermelha fechada com fechos e alça) e etiqueta Pillow; desgaste assado em Cycles. |
| `kit_crimpagem.glb` | Referência FLUX → TRELLIS / geometria procedural no Blender (alicate de crimpar, testador de cabo com módulo remoto e saquinho de conectores RJ45); desgaste assado em Cycles. |
| `caixa_cabo_rede.glb` | Geometria procedural própria no Blender (caixa de bobina aberta com cabo UTP saindo) e arte frontal Pillow; desgaste assado em Cycles. |
| `patch_cord_enrolado.glb` | Referência FLUX → TRELLIS / geometria procedural por curvas no Blender (cabo de rede azul enrolado e amarrado com dois conectores RJ45); desgaste assado em Cycles. |
| `hd_sata_avulso.glb` | Geometria procedural própria no Blender (chassi metálico 3,5", PCB e conectores SATA) e etiqueta genérica Pillow; desgaste assado em Cycles. |

Ferramentas e pesos usados:

- **FLUX.1-schnell — Apache 2.0**: [modelo original e licença](https://huggingface.co/black-forest-labs/FLUX.1-schnell). Download do [espelho público Niansuh](https://huggingface.co/Niansuh/FLUX.1-schnell/tree/e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5), revisão `e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5`, conferido por SHA-256 contra os sete arquivos originais.
- **TRELLIS — MIT**: [código e licença](https://github.com/microsoft/TRELLIS/blob/main/LICENSE), revisão `442aa1e1afb9014e80681d3bf604e8d728a86ee7`; [TRELLIS-image-large](https://huggingface.co/microsoft/TRELLIS-image-large), revisão `25e0d31ffbebe4b5a97464dd851910efc3002d96`. Exportação das cores do decodificador de malha para UV com Open3D/xatlas, sem usar renderizadores Gaussian/Octree.
- **FlexiCubes — Apache 2.0**: [licença da revisão usada](https://github.com/MaxtirError/FlexiCubes/blob/815e075a2a400d06c48d94c347674344ed6ae5c5/LICENSE.txt).
- **Blender 5.2.2 LTS**: ferramenta de construção, bake e renderização; os GLBs são resultados do trabalho no Blender.
- **Adwaita Sans — SIL Open Font License 1.1**: fonte já versionada em `game/fontes/` (`game/fontes/LICENSE.txt`), apenas rasterizada em imagens pelo Pillow; nenhum arquivo TTF é embutido nos GLBs.

Prompts, sementes, medidas finais, escolhas visuais, faces de encosto e problemas conhecidos: `ferramentas/ia3d/chamados_lab.json`. Prévias e relatório de verificação: `ferramentas/ia3d/previas/chamados_lab/`.
