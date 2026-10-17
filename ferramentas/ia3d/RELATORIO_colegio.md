# Relatório — Colégio Imperial M4 e trocas fictícias M6

Produção em 17/10/2026, somente no worktree `/home/eu/Documentos/GitHub/manguinhos-codex-colegio`, branch `codex/ia3d-colegio`. Trabalho individual. Dez GLBs gerados e aprovados tecnicamente; nove aprovados visualmente e o ventilador aprovado com ressalva. Nenhuma integração, commit, push ou alteração de scripts anteriores.

## 1. Peças e avaliação

Medidas em metros, L × A × P. As medidas finais foram lidas dos GLBs com a hierarquia de nós aplicada. Nenhuma medida-alvo foi alterada. Total das dez peças: **6.678 triângulos**. Carteira e cadeira independentes; trinta conjuntos somam 47.400 triângulos antes dos demais objetos, sem constituir medição de FPS.

| Peça | Método | Triângulos | Medida-alvo (m) | Medida final (m) | Avaliação e problemas |
|---|---|---:|---|---|---|
| `poster_banda_reggae` | FLUX + Pillow + geometria procedural | 228 | 0,42 × 0,6 × 0,01 | 0,42 × 0,6 × 0,01 | Aprovado; nome legível, fita e vinco leves. |
| `poster_banda_punk` | FLUX + Pillow + geometria procedural | 228 | 0,42 × 0,6 × 0,01 | 0,42 × 0,6 × 0,01 | Aprovado; punho inteiro após corrigir o corte. |
| `bandeira_clube` | FLUX + Pillow + malha ondulada procedural | 2064 | 1,07 × 0,75 × 0,05 | 1,07 × 0,75 × 0,05 | Aprovada; ondas suaves, emblema próprio e cor desbotada. |
| `carteira_formica` | procedural | 888 | 0,6 × 0,76 × 0,45 | 0,6 × 0,76 × 0,45 | Aprovada; porta-livros apoiado; riscos discretos. |
| `cadeira_escolar` | procedural | 692 | 0,4 × 0,8 × 0,45 | 0,4 × 0,8 × 0,45 | Aprovada; compensado gasto e travessa ligada às pernas. |
| `quadro_verde` | Pillow + procedural | 454 | 2,4 × 1,2 × 0,08 | 2,4 × 1,2 × 0,08 | Aprovado; giz mal apagado, gizes e apagador. |
| `mesa_professor_madeira` | procedural | 632 | 1,2 × 0,76 × 0,6 | 1,2 × 0,76 × 0,6 | Aprovada; madeira escura, verniz gasto e gaveta fechada. |
| `ventilador_teto` | procedural | 584 | 1,05 × 0,45 × 1,05 | 1,05 × 0,45 × 1,05 | Com ressalva: baixo contraste no estúdio; desgaste discreto. |
| `armario_madeira_antigo` | procedural | 894 | 0,9 × 1,9 × 0,45 | 0,9 × 1,9 × 0,45 | Aprovado; portas fechadas, desgaste e plaqueta genérica. |
| `azulejo_barrado` | Pillow + procedural | 14 | 1,2 × 0,6 × 0,01 | 1,2 × 0,6 × 0,01 | Aprovado; padrão próprio, juntas e fissuras leves. |

Frente +Z, escala 1, metallic 0, UV/normais válidas e texturas embutidas. Texturas escolares 1024², exceto quadro 2048²; pôsteres 1434 × 2048 e bandeira 2048 × 1436. Desgaste assado na cor: bordas, riscos, verniz gasto, giz apagado, fita, vinco e desbotamento. Sem materiais ou shaders especiais exigidos no jogo. Foram feitas **zero chamadas TRELLIS**.

Móveis e ventilador têm origem no centro da base. Quadro e azulejo usam centro da face traseira. As trocas M6 mantêm a origem na base dos arquivos antigos para preservar o contrato de troca. Os antigos medidos tinham pôsteres de 0,42 × 0,60 × 0,0085 m e bandeira de 1,067 × 0,75 × 0,045881 m; os novos seguem os nominais do brief. Há diferenças milimétricas de espessura e 3 mm de largura da bandeira, documentadas no manifesto. Não foi testado o encaixe em cena.

O ventilador é estático e tem origem na base, conforme o brief; o integrador deve considerar esse contrato ao posicioná-lo no teto. A madeira é estilizada, não fotografia. A bandeira usa ondulação geométrica, não simulação física. Nomes provisórios fornecidos pelo usuário, sem pesquisa de disponibilidade: Raiz do Jacarezinho Sound, Fusível Queimado e Esporte Clube Amorim. O emblema é um hexágono com arcos de rio, desenhado por código. Evento fictício: “Lona Cultural · sábado 22h”.

### Verificações executadas

`verificar_colegio.py`: **10/10**, código 0. Confere medidas, origem específica, escala de todos os nós, metallic, UV, normais unitárias, triângulos não degenerados, texturas embutidas e limites individuais. Os SHA-256 dos dez GLBs copiados conferem com o pacote final da VM.

`verificar_prontidao.py` foi executado sem modificação nas duas pastas completas: **27 peças, 18 OK, 7 avisos e 2 erros; código 1**. Os dois erros são somente a origem de `quadro_verde` e `azulejo_barrado`: o genérico exige base no chão e não conhece o contrato de centro traseiro. O verificador específico confirma o contrato pedido. Os sete avisos pertencem aos assets anteriores do quarto, inclusive os pôsteres antigos com 2978 px e materiais sem textura. As oito outras peças novas passaram no genérico. Resultados completos em `previas/colegio/prontidao_pastas.{json,txt}` e `verificacao.json`.

Revisadas as vistas de frente e três-quartos, a folha em escala métrica comum com o gabinete original do laboratório e as três comparações antigo/novo. O gabinete é somente referência nas prévias; seu asset não foi alterado. Não foram executados Godot com interface, importação do Godot, dotnet build ou testes de desempenho na RX 580.

## 2. Consumo e desligamento

- Saldo compartilhado inicial: **188,57 UC**; final: **187,31 UC**; variação compartilhada: **1,26 UC**, incluindo outras sessões.
- Sessão própria: **27 min 11 s de L4**, de 18:50:18 a 19:17:29 UTC (15:50:18 a 16:17:29 BRT).
- Estimativa própria pelo tempo integral × 1,54 UC/h: **0.6977 UC**, cerca de **0,70 UC**. Não é uma cobrança individual apurada pela CLI.
- Teto solicitado: 8 UC; vigia configurado em 7 UC, com variação conservadora do saldo compartilhado e limite pelo tempo. O histórico do vigia começa no momento da sua execução; `consumo_final.json` usa o tempo integral da sessão.
- **Sessão `ia3d-codex-colegio` desligada e conferida** por `stop`, `sessions` e `usage`, todos com código 0. Resultado final: “No active sessions found on server”, taxa 0,00/h, zero assignments. Nenhum comando stop foi dirigido a sessões alheias. Os vigias locais também terminaram.

Evidências sem credenciais: `previas/colegio/inicio_sessao.json`, `consumo.json`, `consumo_final.json` e `desligamento.json`.

## 3. O que deu errado e como foi contornado

1. A CLI tentou gravar log fora do sandbox; o adaptador passou somente estado e logs a `/tmp`, sem mudar HOME, OAuth ou arquivos originais. A cópia inicial do controlador da gráfica delegava envio ao controlador antigo; foi substituída pela implementação direta do laboratório, com sessão própria fixa. Chamadas iniciais ao kernel expiraram; logs e processos foram conferidos antes de reiniciar somente o kernel da sessão própria e relançar a preparação.
2. Duas candidatas de reggae inventaram letras. Foram rejeitadas visualmente; a candidata 17108000 não tem texto. Punk 17108100 e bandeira 17108200 também foram escolhidas após revisar as três candidatas de cada peça. Nenhuma nova chamada FLUX foi necessária nas revisões.
3. O título do primeiro pôster punk cortava o punho. A composição passou a reservar título/rodapé antes de encaixar a arte inteira. Os nomes continuam editáveis somente no JSON.
4. A primeira carteira tinha porta-livros sem ligação suficiente à estrutura; foram acrescentados quatro suportes. A travessa da cadeira foi ajustada às pernas inclinadas. Riscos da fórmica foram reforçados em textura própria. Madeira excessivamente listrada foi substituída por veios escuros de baixo contraste, com novo bake em mesa, armário e moldura.
5. O verificador genérico não representa origem de parede; foi mantido intacto e seu código 1 registrado, enquanto o específico valida ambas as convenções. O primeiro bake da carteira levou 148,8 s; revisões subsequentes ficaram próximas de 15 s, sem tratar o período silencioso do bake como sucesso ou falha antecipados.

## 4. Arquivos criados e alterados

Modelos novos, todos sob `/home/eu/Documentos/GitHub/manguinhos-codex-colegio/game/assets/modelos/ia/`:

- `/home/eu/Documentos/GitHub/manguinhos-codex-colegio/game/assets/modelos/ia/quarto/`: `poster_banda_reggae.glb`, `poster_banda_punk.glb`, `bandeira_clube.glb`.
- `/home/eu/Documentos/GitHub/manguinhos-codex-colegio/game/assets/modelos/ia/colegio/`: `carteira_formica.glb`, `cadeira_escolar.glb`, `quadro_verde.glb`, `mesa_professor_madeira.glb`, `ventilador_teto.glb`, `armario_madeira_antigo.glb`, `azulejo_barrado.glb`.

Licença nova em `game/assets/modelos/ia/colegio/LICENCAS.md`; registros acrescentados em `game/assets/modelos/ia/quarto/LICENCAS.md` e no índice `game/assets/modelos/ia/LICENCAS.md`. Os registros e os arquivos antigos foram preservados.

Manifestos e documentação em `/home/eu/Documentos/GitHub/manguinhos-codex-colegio/ferramentas/ia3d/`: `colegio.json`, `nomes_ficticios.json`, `LEIAME_colegio.md` e `RELATORIO_colegio.md`.

Scripts novos nesse mesmo diretório:

- `adaptar_cli_colegio.py`, `compor_cartazes_colegio.py`, `construir_blender_colegio.py`, `controlar_colab_colegio.py`, `empacotar_grafica_colegio.py`.
- `entregar_grafica_vm_colegio.py`, `fechar_entrega_colegio.py`, `finalizar_grafica_vm_colegio.py`, `folha_grafica_blender_colegio.py`, `gerar_imagens_colegio.py`.
- `preparar_laboratorio_vm_colegio.py`, `produzir_grafica_vm_colegio.py`, `revisar_grafica_vm_colegio.py`, `rotular_grafica_colegio.py`, `verificar_colegio.py`.

Prévias e evidências em `/home/eu/Documentos/GitHub/manguinhos-codex-colegio/ferramentas/ia3d/previas/colegio/`: trinta PNGs individuais (frente, três-quartos e alta para cada peça), dez JSONs de medidas, folha conjunta e sua versão rotulada, três comparações e suas versões rotuladas, posições métricas, proveniência FLUX, ambiente com hashes e resultados de verificação/consumo/desligamento. Não foram incluídos pesos ou credenciais.

Brutos, nove candidatas FLUX, texturas-fonte, logs e pacote de 44.918.184 bytes em `/tmp/ia3d-colegio-bruto/`. O script de composição aceita essa pasta por `--raiz`, com os manifestos e a fonte já copiados para ela nesta entrega. Ao editar os nomes no repositório, atualize a cópia do JSON nos brutos antes de recompor. Para trocar nomes, não é necessário chamar FLUX; basta recompor as texturas e finalizar os três GLBs M6 em uma sessão própria.

Nenhuma alteração em `game/scripts`, `game/cenas`, `src`, `tests`, `docs`, `project.godot`, `.csproj`, `roadmap.md` ou `pipeline.md`. Nenhum script anterior foi editado. Sem commit, push, checkout, stash ou reset.

## 5. Mudanças sugeridas para pipeline.md

1. Acrescentar ao manifesto e ao verificador genérico a convenção de origem (`base` ou `centro_traseiro`), evitando reprovação indevida das peças de parede.
2. Separar saldo compartilhado de estimativa individual por tempo de L4; contar desde a criação da sessão e encerrar o vigia local junto da VM.
3. Reservar as faixas editoriais antes de encaixar a arte dos pôsteres; manter nomes em JSON e rejeitar candidatas que inventem letras antes da composição.
4. Conferir conexões geométricas dos tubos na revisão de três-quartos e reduzir contraste de veios procedurais para não parecerem listras.
5. Fazer os controladores fixarem a sessão também nas funções importadas de envio, com estado/logs próprios para sandbox. Conservar o log do verificador genérico mesmo quando a validação específica passa.

Estas são sugestões registradas; `pipeline.md` não foi alterado.
