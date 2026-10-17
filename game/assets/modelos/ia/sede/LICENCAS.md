# Licenças: móveis da sede da Guanabara Jr.

Gerados em 17/10/2026 pelo pipeline de `ferramentas/ia3d/` para trocar os 12 modelos do Kenney exclusivos de `SalaGuanabaraJr.cs`. Prompts, seeds, medidas e avaliação de cada peça: `ferramentas/ia3d/moveis_sede.json`. Receita: `ferramentas/ia3d/LEIAME_sede.md`.

## Modelos usados

| Modelo | Licença | Uso comercial |
|---|---|---|
| FLUX.1-schnell (pesos do espelho `Niansuh/FLUX.1-schnell`, SHA-256 idêntico ao original, conferido a cada execução) | Apache 2.0 | sim |
| TRELLIS-image-large (Microsoft) | MIT | sim |
| Blender 5.2.2 LTS | GPL (a saída não herda a licença) | sim |

Não foi usado nenhum modelo, textura ou foto de terceiros. Os 12 modelos do Kenney (CC0) continuam no repositório, mas nenhum arquivo daqui deriva deles: só as medidas foram copiadas.

## Peças

| Arquivo | Método | Situação de licença |
|---|---|---|
| `mesa_escritorio`, `mesa_reuniao`, `estante_aco`, `frigobar`, `caixa_papelao_aberta`, `cadeira_fixa`, `cadeira_giratoria`, `lixeira_escritorio`, `caixinha_som_pc` | geometria procedural no Blender (`moveis_sede_blender.py`) com texturas geradas pelo FLUX (fórmica, MDF, aço, esmalte, papelão, tecido azul e preto, plástico) e desgaste procedural assado em uma imagem por peça | livre. Os prompts das texturas proíbem texto, logotipo e marca, e as peças não têm marca nem inscrição. |
| `cacto_pequeno`, `suculenta_copo`, `cabideiro` | FLUX + TRELLIS; `_estilizada` com textura em até 12 cores | livre. Prompts sem texto, logotipo ou marca. O cabideiro teve a base alargada no Blender. |

A variante TRELLIS da cadeira giratória foi testada e descartada (medidas fora da tolerância); só existem as prévias dela, em `ferramentas/ia3d/previas/sede/cadeira_giratoria_trellis_*`.
