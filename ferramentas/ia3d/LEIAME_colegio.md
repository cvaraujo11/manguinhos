# Sala do Colégio Imperial e trocas fictícias do quarto

Entrega isolada no worktree `/home/eu/Documentos/GitHub/manguinhos-codex-colegio`, branch `codex/ia3d-colegio`. Dez assets; nenhuma integração. As peças antigas permanecem. Decisões, prompts, sementes, dimensões e avaliações estão em `colegio.json`.

## Decisões e contratos

A carteira tem mesa e cadeira separadas. Permite repetir trinta conjuntos sem acoplar as posições; o tampo fica a 76 cm e o assento a cerca de 45 cm. As sete peças escolares são procedurais: não há forma orgânica que justifique TRELLIS, portanto foram feitas zero chamadas. Nenhuma medida-alvo foi alterada.

Frente em +Z glTF, metros, escala 1 e metallic 0. Móveis usam centro da base. `quadro_verde` e `azulejo_barrado` usam centro da face traseira: bounds X e Y simétricos, profundidade de 0 até P. O ventilador segue a base pedida no brief; não tem origem na fixação ao teto e não contém animação.

As três trocas M6 conservam o centro da base dos arquivos antigos, exceção deliberada à origem de parede da sala, para permitir a troca por caminho. A medição dos antigos, com hierarquia aplicada, encontrou pôsteres de 0,42 × 0,60 × 0,0085 m e bandeira de 1,067 × 0,75 × 0,045881 m. Os novos seguem os nominais pedidos: 0,42 × 0,60 × 0,01 e 1,07 × 0,75 × 0,05 m. Diferenças de poucos milímetros na espessura e de 3 mm na largura da bandeira são registradas; não se afirma identidade matemática dos envelopes. Não foram lidas ou alteradas posições de cenas.

O emblema do Esporte Clube Amorim é um hexágono com três arcos de rio, desenhado em Pillow. Os nomes provisórios são os fornecidos pelo usuário; não foi feita pesquisa de disponibilidade. O padrão do azulejo foi criado por código: oito colunas e quatro linhas de módulos de 15 cm, losango e ponto central.

## Reutilização

`controlar_colab_colegio.py` deriva do controlador do laboratório; fixa OAuth2 e `ia3d-codex-colegio`. A versão da gráfica delegava o envio ao controlador antigo, o que perderia o isolamento da sessão; a cópia usa diretamente a implementação do laboratório. Seu vigia combina variação conservadora do saldo compartilhado com estimativa própria de tempo × 1,54 UC/h e encerra somente esta sessão em 7 UC. O teto do brief é 8 UC.

`preparar_laboratorio_vm_colegio.py` copia o preparador aprovado: Blender 5.2.2 LTS com SHA-256 fixado e ambiente Python isolado. `gerar_imagens_colegio.py` copia o gerador FLUX da gráfica e reutiliza carregamento NF4 e conferência dos pesos de `gerar_imagens.py`. Nenhum script anterior foi editado.

`construir_blender_colegio.py` importa primitivas, UV, shader de desgaste e estúdio de `moveis_sede_blender.py`, bake/fontes de `laboratorio_blender.py` e exportador de `moveis_blender.py`. `finalizar_grafica_vm_colegio.py` conserva execução sequencial e logs individuais da gráfica. O desgaste é assado na cor, sem shader especial no jogo. A madeira usa veios próprios gerados em Pillow/NumPy; giz apagado, patrimônio e azulejo também são próprios.

## Reprodução

Todos os comandos locais usam caminhos absolutos. O prefixo abaixo abreviado como `CLI` é `/tmp/ia3d-colegio-bin/colab --auth=oauth2`; não é variável de shell. Ele apenas redireciona estado e logs para `/tmp`, sem alterar HOME ou credenciais originais. `adaptar_cli_colegio.py` recria o adaptador quando o sandbox bloqueia os logs em `~/.config/colab-cli`.

1. Execute `python3 /home/eu/Documentos/GitHub/manguinhos-codex-colegio/ferramentas/ia3d/adaptar_cli_colegio.py`. Confira `CLI usage`, crie `CLI new -s ia3d-codex-colegio --gpu L4` e rode o controlador com `vigiar --saldo-inicial SALDO` em processo separado. Nunca opere `ia3d-argon` ou `ia3d-argon-lab`.
2. Pelo controlador, envie os scripts novos, manifestos e dependências acima, mais `pecas.json`, `preparar_colab.py`, `finalizar_blender.py`, a fonte Adwaita e os quatro GLBs de referência. Rode `preparar_laboratorio_vm_colegio.py --sistema`, depois `produzir_grafica_vm_colegio.py --sistema`. Revise as nove candidatas; registre `flux.NOME.escolha.seed` no manifesto e reenvie-o.
3. Rode `compor_cartazes_colegio.py --sistema`, depois `finalizar_grafica_vm_colegio.py --sistema`. A ordem padrão prioriza as três trocas M6. Rode `folha_grafica_blender_colegio.py --blender` e `empacotar_grafica_colegio.py --sistema`. Baixe o pacote para `/tmp/ia3d-colegio-bruto/`; copie apenas os novos modelos e prévias para o worktree.
4. Execute `python3 /home/eu/Documentos/GitHub/manguinhos-codex-colegio/ferramentas/ia3d/verificar_colegio.py` e o verificador genérico `verificar_prontidao.py` com os caminhos absolutos das pastas `ia/colegio` e `ia/quarto`. O genérico assume origem na base: registra erros de origem esperados para quadro e azulejo; o específico confere a origem traseira. A pasta quarto inclui assets anteriores que podem gerar avisos próprios.
5. Execute `CLI stop -s ia3d-codex-colegio`, `CLI sessions` e `CLI usage`. Guarde a confirmação, os saldos e o tempo próprio no relatório. Crie `/tmp/ia3d-colegio-bruto/vigia_encerrada` para terminar o vigia local após confirmar a VM desligada.

## Trocar os nomes sem refazer a arte

Edite somente `nomes_ficticios.json`: `nome` define o título (quebrado em duas linhas automaticamente), `genero` e `evento` definem o rodapé. Reexecute `compor_cartazes_colegio.py` sobre os PNGs FLUX preservados nos brutos e finalize somente os três nomes M6. Isso não faz novas chamadas FLUX. Os nomes, datas relativas e locais são fictícios; a composição não inclui marcas ou patrocinadores.

## Verificação visual

As prévias de frente e três-quartos saem no mesmo estúdio das levas anteriores. `todas_pecas_mesma_escala.png` usa metros comuns, com o gabinete do laboratório no tamanho original; posições e escala ortográfica estão em `folha_posicoes.json`. As comparações mostram antigo à esquerda e novo à direita, no mesmo enquadramento e escala. `rotular_grafica_colegio.py` acrescenta rótulos sem redimensionar objetos.

A aprovação técnica não substitui a revisão visual. Esta entrega não comprova FPS na RX 580 nem testa encaixe dentro das cenas: nenhum código, cena ou configuração do jogo foi modificado.

## Revisões efetuadas

O primeiro pôster punk cortava o punho sob o título; a composição passou a encaixar a imagem inteira na área de arte. A carteira ganhou quatro suportes para o porta-livros e riscos curtos em textura própria. Mesa, armário e moldura receberam madeira mais escura com veios de baixo contraste, após a primeira versão ficar excessivamente listrada. `revisar_grafica_vm_colegio.py` refaz essas cinco peças, as folhas e o pacote sem chamar FLUX novamente.

Para recompor localmente depois de editar os nomes, copie `/home/eu/Documentos/GitHub/manguinhos-codex-colegio/ferramentas/ia3d/nomes_ficticios.json` para `/tmp/ia3d-colegio-bruto/nomes_ficticios.json` e execute `python3 /home/eu/Documentos/GitHub/manguinhos-codex-colegio/ferramentas/ia3d/compor_cartazes_colegio.py --raiz /tmp/ia3d-colegio-bruto`. Manifesto e fonte já estão nos brutos desta entrega. Isso refaz somente imagens Pillow; para atualizar o GLB, é preciso executar o finalizador Blender com as texturas recompostas.
