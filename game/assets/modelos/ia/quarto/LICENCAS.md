# Licenças: itens do quarto da protagonista

Gerados em 17/10/2026 pelo pipeline de `ferramentas/ia3d/`. Prompts, seeds e medidas: `ferramentas/ia3d/pecas_quarto.json`.

## Modelos usados

| Modelo | Licença | Uso comercial |
|---|---|---|
| FLUX.1-schnell (pesos do espelho `Niansuh/FLUX.1-schnell`, SHA-256 idêntico ao original) | Apache 2.0 | sim |
| TRELLIS-image-large (Microsoft) | MIT | sim |
| Blender 5.2.2 LTS | GPL (a saída não herda a licença) | sim |
| DejaVu Sans Condensed Bold (títulos dos pôsteres) | Bitstream Vera / DejaVu (livre) | sim |

## Peças

| Arquivo | Método | Situação de licença |
|---|---|---|
| `roteador_domestico`, `luminaria_articulada`, `chinelo_dedo`, `jiboia_vaso`, `pilha_apostilas` | FLUX + TRELLIS | livre. Os prompts proíbem texto e marca. Roteador: antenas acrescentadas no Blender. |
| `ventilador_mesa` | procedural no Blender (`ventilador_procedural.py`) | livre. O TRELLIS fragmentou a grade duas vezes. |
| `mapa_estado_rj` | Pillow (`gerar_arte_procedural.py`) + plano com moldura no Blender | livre. Contorno e divisas municipais: IBGE, malhas territoriais (API de Malhas v3, `servicodados.ibge.gov.br/api/v3/malhas/estados/33`), uso livre com citação da fonte. A fonte vem escrita na própria imagem. |
| `quadro_modernista` | FLUX + plano com moldura | livre. **Pintura original inspirada no movimento modernista de 1922, não reprodução de obra alguma.** Tarsila, Anita Malfatti, Di Cavalcanti e Vicente do Rego Monteiro não estão em domínio público no Brasil (70 anos após a morte), e nenhuma obra deles foi usada nem copiada. Brecheret (domínio público desde 1/1/2026) era escultor e não foi usado. |
| `poster_ponto_de_equilibrio` | FLUX (arte sem texto) + título em Pillow + plano | **só para prova: marca ou nome real, não vai para a versão vendida sem licença.** "Ponto de Equilíbrio" é nome de banda real. A arte (leão, sol, palmeiras) é genérica; sem logo, capa de disco nem foto da banda. |
| `poster_el_efecto` | FLUX (arte sem texto) + título em Pillow + plano | **só para prova: marca ou nome real, não vai para a versão vendida sem licença.** "El Efecto" é nome de banda real. Arte genérica (punho e cidade); sem logo nem foto. |
| `bandeira_botafogo` | procedural (Pillow + plano ondulado no Blender), sem IA | **só para prova: marca ou nome real, não vai para a versão vendida sem licença.** A bandeira e a Estrela Solitária são símbolos do Botafogo de Futebol e Regatas. Proporções: 9 listras (5 pretas, 4 brancas), formato oficial 128 × 90 cm, quadrado preto de 56 × 40 cm no canto superior esquerdo (fonte: Wikipédia, "Botafogo de Futebol e Regatas", seção da bandeira; não conferida em documento do clube). |

As variantes `_estilizada` (textura em até 12 cores) existem só para os objetos 3D gerados por TRELLIS. O ventilador procedural tem cor única, então sua `_estilizada` é idêntica ao original.

## Substitutos fictícios para a demo — leva Colégio

| Arquivo | Método | Situação de licença |
|---|---|---|
| `poster_banda_reggae` | FLUX sem texto + composição Pillow + malha própria | **Própria, nomes fictícios.** Nome provisório: Raiz do Jacarezinho Sound. Arte original de leão, sol e palmeiras; nenhum logo de banda real. |
| `poster_banda_punk` | FLUX sem texto + composição Pillow + malha própria | **Própria, nomes fictícios.** Nome provisório: Fusível Queimado. Colagem original de punho e cidade. |
| `bandeira_clube` | FLUX sem texto + emblema Pillow próprio + malha ondulada própria | **Própria, nomes fictícios.** Nome provisório: Esporte Clube Amorim. Azul-celeste e branco; emblema hexagonal com arcos de rio, sem estrela ou escudo de clube real. |

Nomes provisórios informados pelo usuário, editáveis em `ferramentas/ia3d/nomes_ficticios.json`; disponibilidade dos nomes não pesquisada. Eventos fictícios: “Lona Cultural · sábado 22h”. FLUX.1-schnell: Apache 2.0; espelho, revisão e conferência SHA-256 em `previas/colegio/proveniencia_flux.json`. Fonte rasterizada Adwaita Sans: SIL OFL 1.1. Texturas com lado máximo de 2048 px. Os arquivos anteriores permanecem para comparação e ainda dependem de troca pelo integrador; esta leva não altera cenas.
