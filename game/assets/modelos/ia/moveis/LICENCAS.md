# Licenças: móveis do quarto da protagonista

Gerados em 17/10/2026 pelo pipeline de `ferramentas/ia3d/` (sessão Colab `ia3d-moveis`, L4). Prompts, seeds, medidas-alvo e método de cada peça: `ferramentas/ia3d/moveis_quarto.json` e `moveis_quarto_flux.json`. Substituem os 9 móveis do Kenney em `Quarto.tscn`; nada foi integrado na cena.

## Modelos e ferramentas usados

| Modelo | Licença | Uso comercial |
|---|---|---|
| FLUX.1-schnell (pesos do espelho `Niansuh/FLUX.1-schnell`, SHA-256 idêntico ao original) | Apache 2.0 | sim |
| TRELLIS-image-large (Microsoft), só na cama alternativa | MIT | sim |
| Blender 5.2.2 LTS | GPL (a saída não herda a licença) | sim |
| Pillow / NumPy (texturas procedurais e desgaste) | HPND / BSD | sim |

## Peças

| Arquivo | Método | Situação de licença |
|---|---|---|
| `mesa_mdf`, `monitor_lcd`, `teclado`, `mouse`, `estante_baixa`, `caixa_papelao`, `notebook_servidor` | geometria procedural no Blender; texturas do FLUX (MDF, plástico, papelão, tampa) com desgaste em Pillow | livre. Prompts sem texto nem marca. Tampa do notebook: adesivos genéricos gerados pelo FLUX (estrelas, círculos, nuvens, rosto de gato), sem marca nem logo. |
| `cama_solteiro` | estrutura, colchão, travesseiro e manta procedurais; texturas do lençol e da manta pelo FLUX | livre |
| `livros_estante` | procedural; capas lisas geradas em Pillow, sem texto | livre. O TRELLIS foi tentado duas vezes e descartado. |
| `cama_solteiro_trellis` e `cama_solteiro_trellis_estilizada` | FLUX + TRELLIS (alternativa à cama procedural) | livre |

A variante `_estilizada` (textura em até 12 cores) existe só para a peça gerada por TRELLIS. Nenhuma peça usa nome ou marca real.
