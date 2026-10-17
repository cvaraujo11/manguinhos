# Game NODO — primeira integração da lore

A abertura narrativa do homelab foi integrada ao jogo a partir dos [alinhamentos da lore](LORE.md). O jogador conhece seu momento de vida, conversa com a gráfica e registra uma reflexão após concluir o laboratório. O atendimento técnico da gráfica e os próximos capítulos ainda serão desenvolvidos.

## O que entrou no jogo

| Lugar | Comportamento |
|---|---|
| Inicialização e Início | Subúrbio do Rio de Janeiro, conclusão do ensino médio e laboratório montado aos poucos. Quando há uma conversa sem resposta, o cartão do episódio abre o Correio. |
| Objetivos | Retrato do personagem, motivação para investigar, convite para ler a gráfica e objetivos técnicos do laboratório. |
| Correio | Uma mensagem de um cliente recente, duas respostas possíveis e um retorno específico para cada escolha. Os registros técnicos do homelab aparecem em uma seção própria. |
| Workspace | Computador montado pelo protagonista com peças usadas, identificação Fedora e contexto de experimentação em casa. |
| Terminal e Arquivos | O computador se identifica como Fedora Linux. `cat /etc/os-release` consulta essa identificação; o arquivo é somente leitura. |
| Conclusão e Notas | Após comprovar a recuperação, o jogador escolhe uma reflexão: entender o caminho do acesso ou registrar observações e testes para explicar depois. Ela é guardada junto ao save e exibida nas Notas, preservando o texto escrito pelo jogador. |
| Trajetória em Objetivos | Ensino médio/homelab, Ciência da Computação/estágio e atuação sênior após concurso/doutorado aparecem como momentos da história. Só o homelab é jogável nesta entrega. |

Os diálogos e as duas reflexões são a primeira adaptação editorial dos alinhamentos. A conversa combina um atendimento e mantém a causa do problema do cliente em aberto. O experimento do portal continua acontecendo no laboratório do protagonista; sua conclusão não resolve automaticamente o atendimento da gráfica.

Nomes, bairro específico, versão do Fedora e componentes exatos continuam abertos. A representação usa “peças usadas”, sem escolher entre DDR3 e DDR4 ou inventar uma capacidade de memória.

## Percurso para conferir

1. Siga a execução local no [README da aplicação](../game-nodo/README.md), abra a estação e entre na conta.
2. Em **Objetivos**, escolha **Começar homelab** ou carregue um existente. Leia o retrato do personagem.
3. Use **Ler mensagem da gráfica** e escolha como responder. O retorno aparece na conversa; **Ir ao laboratório** abre o Workspace.
4. Confira o Fedora no computador. No Terminal, com **Computador** selecionado, experimente `cat /etc/os-release`.
5. Realize a implantação, o incidente e a recuperação descritos no [guia técnico](EPISODIO_HOMELAB.md).
6. Em Objetivos, após a recuperação comprovada, escolha uma reflexão e abra suas Notas.
7. Reabra o jogo ou entre na mesma conta em outro perfil para conferir a conversa e a reflexão guardadas.

É possível explorar as ferramentas antes de responder à gráfica. As escolhas não concedem pontos nem comprovam objetivos técnicos; não há penalidade por uma ou outra resposta.

## Persistência e compatibilidade

O motor acrescenta `narrativa: { resposta, reflexao }` ao mundo. As ações `responder-grafica` e `refletir` usam a rota existente de ações: sessão do proprietário, revisão otimista, confirmação do servidor e preservação local da intenção antes do envio. Não há nova tabela ou migration.

A resposta é registrada uma vez por homelab. A reflexão exige etapa concluída e evidência técnica atual e também é registrada uma vez. Nenhuma dessas ações altera a geração técnica, invalida evidências ou substitui as notas do jogador. Se o ambiente exigir nova recuperação, a reflexão pessoal continua guardada.

O campo é opcional na leitura de `homelab-1`, permitindo carregar saves anteriores. Sua primeira ação acrescenta os valores iniciais, preservando arquivos, serviço, etapa e anotações. Cada homelab mantém escolhas próprias; os saves continuam separados por conta. Escolhas desconhecidas ou campos extras são rejeitados.

## Verificações realizadas

- `npm run type-check`: aprovado nos quatro workspaces, incluindo os testes da API.
- `npm test`: **39 testes aprovados**, sendo 16 do motor e 23 da API com PostgreSQL e autenticação reais. Incluem leitura de saves antigos, imutabilidade, validação das escolhas, proteção da reflexão, escrita concorrente e isolamento por proprietário.
- `npm run test:retomada`: **12 verificações aprovadas** em dois perfis Chromium. Executa o episódio pela interface, testa as duas respostas, a reflexão após comprovação técnica, persistência após encerrar/reabrir o navegador, conflitos, ação pendente sem reaplicação, cópia local e isolamento.
- O mesmo comando executou o build de produção com sucesso. Nenhuma exceção JavaScript não tratada foi registrada.
- Conversa conferida em viewport de 390 × 844, sem transbordamento horizontal; o teste do campo de comando em 390 × 420 continua aprovado.

Resultados: [lore-assets/resultado.json](lore-assets/resultado.json). Capturas: [conversa no desktop](lore-assets/lore-conversa-desktop.png), [conversa no celular](lore-assets/lore-conversa-mobile.png) e [reflexão após conclusão](lore-assets/lore-reflexao-desktop.png).

O roteiro versionado é [verificar-retomada.mjs](../game-nodo/scripts/verificar-retomada.mjs). Para guardar os artefatos, use `NODO_E2E_ARTEFATOS=/caminho/da/pasta npm run test:retomada`. Ele cria e remove seu próprio banco e perfis temporários.

Esta entrega foi validada no navegador. O APK registrado no item 12.6 é anterior a estas alterações; ele não foi recompilado nesta etapa. Os limites de execução em Android permanecem em [RETOMADA_E_ANDROID.md](RETOMADA_E_ANDROID.md).
