# Arquitetura procedural — Rua de Manguinhos

Todos os GLBs do agente B (`rua_casa_*`, `rua_pavimento_*`, `rua_muro_*`, `rua_portao_*`, `rua_poste`, `rua_caixa_dagua`, `rua_laje_*`) e todos os materiais tileáveis `rua_` em `assets/texturas/rua_manguinhos` são obras próprias do projeto, disponibilizadas sob CC0 1.0 Universal.

Geometria e texturas são calculadas pelos scripts `arquitetura_blender.py`, `materiais_blender.py` e módulos `arq_volumes.py`, `arq_desgaste.py` e `arq_final.py`. Não foram utilizadas imagens externas, geração por IA, marcas ou logotipos. Nome comercial fictício: Mercearia do Largo. Letras e números são malhas de traços vetoriais autorais definidos no gerador; nenhuma fonte externa é utilizada.

Os seis conjuntos são PNG 1024: `rua_{alvenaria_bloco,reboco_pintado,concreto,metal_pintado,asfalto,ceramica_fachada}_{albedo,normal,orm}.png`. Albedo sRGB; normal e ORM em dados lineares. Normal OpenGL +Y; ORM R=AO, G=roughness, B=metallic. Períodos físicos em metros no manifesto.

GLBs com bake têm atlas individuais 1024, exceto as três casas (2048 para a área de fachada e legibilidade dos detalhes, conforme exceção do contrato). Normais, rugosidade e AO são assados em Cycles, não dependem de shaders de Blender no Godot. A cor incorpora 20% do AO para leitura sem SSAO. Superfícies metálicas pintadas/oxidadas usam metallic=0 explícito.

Acabamento final: os quatro muros usam mapas `rua_detalhe_{bloco,reboco,concreto}_{albedo,normal,orm}.png`, 1024 px por período de 1,20 m, UV métrica repetida e máscara ampla de desgaste em COLOR_0. As placas de calçada usam o mesmo concreto detalhado, mantendo atlas no resto do pavimento. Os mapas adicionais também são procedurais e CC0. Plaquetas das casas permanecem vazias; a numeração por lote cabe à integração.

Aprovação técnica e visual: pendente, a cargo do orquestrador.
