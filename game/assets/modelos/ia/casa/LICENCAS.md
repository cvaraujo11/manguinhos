# Casa — origem dos modelos e texturas

Produzidos para Manguinhos em 18/10/2026 na VM local. A aprovação visual do usuário está pendente. Referências e medições em `ferramentas/ia3d/casa.json` e `ferramentas/ia3d/previas/casa/`.

## Geometria e texturas próprias

`geladeira_branca_suburbio.glb`, `fogao_4bocas_botijao.glb`, `rack_sala_tv_antiga.glb`, `chuveiro_eletrico_tradicional.glb`, `lavatorio_espelho_plastico.glb`, `tanque_cimento_duplo.glb`, `tanquinho_lavadora_plastico.glb`, `caixa_dagua_azul_1000l.glb` e `quadro_disjuntores_embutir.glb` foram construídos por `construir_casa_blender.py`. O atlas de 1024 px tem cores, ruído, madeira, tecido, crochê e concreto procedurais próprios. Não usa fotografia nem textura baixada de terceiros. Os ímãs são genéricos, sem marca ou telefone real; o texto “GAS” é geometria produzida com a fonte interna do Blender, sem embarcar arquivo de fonte. A TV não contém programa de televisão.

As imagens FLUX desses nove objetos são referências exploratórias; a geometria foi construída por código, sem reconstrução TRELLIS.

## Sofá

`sofa_2lugares_estampado.glb`: referência FLUX.1-schnell seed **18110021**, reconstrução TRELLIS seed **81000**, tentativa **0**. Exportação das cores do decodificador em atlas UV com Open3D/xatlas. Finalização em Blender, redução para 9.000 triângulos, dimensões 1,50 × 0,85 × 0,80 m e aplicação/bake de estampa floral procedural própria. A manta integra a reconstrução; não é um componente separado.

## Ferramentas e pesos

- **FLUX.1-schnell — Apache-2.0**: modelo original `black-forest-labs/FLUX.1-schnell`; download do espelho `Niansuh/FLUX.1-schnell`, revisão `e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5`. O conferidor existente compara os hashes SHA-256 publicados dos sete pesos com os do original. Registro em `entradas/casa/proveniencia_flux.json`.
- **TRELLIS — MIT**: código `microsoft/TRELLIS`, commit `442aa1e1afb9014e80681d3bf604e8d728a86ee7`; pesos `microsoft/TRELLIS-image-large`, revisão `25e0d31ffbebe4b5a97464dd851910efc3002d96`.
- **FlexiCubes — Apache-2.0**: dependência de extração de malha do TRELLIS, conforme ambiente do projeto. Os renderizadores opcionais Gaussian/Octree não foram usados.
- **Blender 5.2.2 LTS**: construção, finalização, bake da estampa e prévias com Cycles/OptiX. Os arquivos GLB são resultados do trabalho na ferramenta.

