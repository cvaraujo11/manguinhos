# Execução da M5.2.5 — Integração entre aplicativos

Execute integralmente a M5.2.5 — Integração entre aplicativos do projeto
Manguinhos, implementando os requisitos funcionais, garantindo conformidade
com o Design System do MouriscoOS e realizando a validação integral na VM.

Trabalhe de forma autônoma até concluir a implementação, os testes, a
auditoria visual, as correções necessárias e a documentação das evidências.

Não encerre a execução apenas com diagnóstico, planejamento ou implementação
parcial.

## 1. Leitura obrigatória

Antes de modificar qualquer arquivo, leia integralmente:

- AGENTS.md
- CLAUDE.md
- docs/QOL/M5.2.md
- docs/mourisco-design-system.md
- docs/DESENVOLVIMENTO_VM.md
- docs/ESCOPO.md
- tests/Manguinhos.Desktop.Testes/README.md

Consulte também os documentos arquiteturais e as instruções adicionais
aplicáveis aos diretórios modificados.

Estude especialmente as entregas homologadas:

- M5.2.1 — Gerenciamento de janelas
- M5.2.2
- M5.2.3 — Terminal e produtividade
- M5.2.3.1 — Fundação visual e adequação ao Design System
- M5.2.4 — Gerenciador de arquivos e editor

Preserve as decisões arquiteturais, os comportamentos e as garantias já
homologadas.

## 2. Ambiente e referência de regressão

Utilize o ambiente oficial do projeto:

- Godot 4.8 stable .NET/Mono.
- .NET 10.
- Target framework net10.0.
- SDK 10.0.405, conforme configuração vigente do repositório.
- VM de desenvolvimento e validação documentada em
  docs/DESENVOLVIMENTO_VM.md.

Confirme as versões efetivamente utilizadas na máquina local e na VM.

Não introduza dependências do Godot 4.7 ou de versões anteriores do .NET.

A última referência homologada, correspondente à M5.2.4, possui:

| Suíte | Verificações aprovadas |
|---|---:|
| Motor | 204 |
| Desktop | 744 |
| Godot | 168 |
| Total | 1.116 |

A compilação anterior terminou com zero erros e zero avisos.

Confira a referência atual antes de iniciar. Preserve todas as regressões
existentes e acrescente cobertura para os novos comportamentos.

## 3. Diagnóstico inicial

Inspecione a implementação existente antes de propor novas abstrações.

Mapeie:

- Gerenciamento e ciclo de vida das janelas.
- Registro e abertura dos aplicativos.
- Controle de foco e atalhos globais.
- Seleção de computador e alvo remoto.
- Área de transferência do terminal, editor e arquivos.
- Gerenciador de arquivos e editor com múltiplas abas.
- Sessões e diretórios de trabalho do terminal.
- Navegador e navegação simulada.
- Papo, Correio e conversas com a Cobra.
- Central de notificações.
- Chamados e sua representação no computador e no celular.
- Persistência e restauração do estado da estação.
- Diagnósticos, evidências e regras de validade do motor.

Examine especialmente:

- game/scripts/Estacao.cs
- game/scripts/Janela.cs
- game/scripts/TemaMourisco.cs
- game/scripts/Partida.cs
- game/scripts/Central.cs
- game/scripts/Dia.cs
- game/scripts/Celular.cs
- game/scripts/mourisco/
- game/scripts/celular/
- src/Manguinhos.Motor/
- tests/

Identifique funcionalidades que já existem parcialmente, duplicações,
inconsistências e oportunidades de reutilização.

Registre um diagnóstico breve e um plano de implementação. Em seguida,
prossiga diretamente com a execução.

Capture o estado visual anterior dos fluxos que serão modificados,
permitindo comparação posterior nas mesmas condições.

## 4. Objetivo funcional

O MouriscoOS deve oferecer uma experiência integrada e coerente.

O jogador deve conseguir iniciar uma tarefa em um aplicativo, continuar
em outro e retornar ao ponto original sem perder informações, contexto,
rascunhos, seleção ou progresso.

Implemente todos os oito requisitos da M5.2.5.

### 4.1. Área de transferência compartilhada

Compartilhar a área de transferência entre os aplicativos simulados.

Permitir, quando aplicável:

- Copiar texto do terminal para o editor.
- Copiar conteúdo do editor para o terminal.
- Copiar mensagens e trechos de documentos.
- Copiar caminhos de arquivos e diretórios.
- Compartilhar texto com o Papo e o Correio.
- Preservar operações de copiar e recortar arquivos da M5.2.4.

Diferencie conteúdo textual, referências a arquivos e operações pendentes.

Respeite os atalhos contextuais existentes, especialmente os do terminal.

Garanta que:

- Colar comandos não provoque execução automática.
- Recortar arquivos somente conclua a movimentação após sucesso.
- Referências inválidas sejam tratadas adequadamente.
- O isolamento entre computadores e usuários seja preservado.
- A integração existente com a área de transferência do sistema
  hospedeiro continue explícita e segura.

Não permita acesso arbitrário ao sistema de arquivos real.

### 4.2. Associação entre arquivos e aplicativos

Implemente um mecanismo compartilhado para resolver o aplicativo
apropriado para cada tipo de arquivo suportado pela simulação.

Considere:

- Arquivos de texto.
- Configurações.
- Logs.
- Scripts.
- Documentos.
- Diretórios.
- Outros tipos efetivamente existentes no projeto.

Permita abrir arquivos a partir das superfícies pertinentes, incluindo
gerenciador, terminal, mensagens e documentos.

Implemente a opção "Abrir com..." quando houver alternativas válidas.

Garanta que:

- O computador de origem seja respeitado.
- O caminho seja resolvido corretamente.
- As permissões sejam verificadas no momento da abertura.
- Arquivos já abertos reutilizem a aba correspondente.
- Rascunhos não sejam sobrescritos.
- Arquivos inexistentes ou inacessíveis produzam feedback adequado.
- Scripts não sejam executados implicitamente.

Reutilize o editor e o gerenciamento de abas entregues na M5.2.4.

### 4.3. Links interativos em mensagens e documentos

Torne interativos os links presentes nas superfícies compatíveis.

Inclua, conforme o conteúdo existente:

- Papo.
- Correio.
- Documentos.
- Mensagens da Cobra.
- Notificações.
- Referências a arquivos e recursos simulados.

A abertura deve encaminhar o jogador ao destino correto.

Links web devem utilizar o navegador simulado do MouriscoOS e os
recursos da WebSimulada.

Implemente:

- Indicação visual consistente de links.
- Estados de hover e foco.
- Navegação por teclado.
- Ativação por Enter quando aplicável.
- Feedback para destinos indisponíveis.
- Reutilização de janelas existentes.
- Preservação da mensagem ou documento de origem.
- Retorno previsível do foco.

Não abra recursos externos reais nem permita que conteúdo textual
execute ações arbitrárias.

### 4.4. Integração entre terminal e gerenciador de arquivos

Implemente integração bidirecional.

No gerenciador de arquivos, disponibilize ações pertinentes como:

- Abrir terminal aqui.
- Copiar caminho.
- Abrir arquivo no editor.

No terminal, permita, conforme a arquitetura existente:

- Abrir o diretório atual no gerenciador.
- Revelar arquivo ou diretório.
- Abrir arquivo no editor.
- Copiar caminhos e resultados.
- Navegar entre referências reconhecidas.

Preserve:

- Computador e alvo remoto.
- Diretório de trabalho.
- Sessões existentes.
- Histórico de comandos.
- Comando ainda não executado.
- Seleção e rolagem.
- Permissões e restrições de acesso.

Trate adequadamente limites de sessões, caminhos inválidos, alvos
indisponíveis e recursos somente leitura.

Respeite as regras de acesso do motor, incluindo Computadores.Acessivel,
Homelab.Alcanca e Homelab.SomenteLeitura.

### 4.5. Compartilhamento de diagnósticos com a Cobra

Permita compartilhar diagnósticos relevantes com a Cobra a partir das
superfícies que já produzem informações diagnósticas.

Considere:

- Resultado de comandos.
- Mensagens de erro.
- Trechos de logs.
- Diagnósticos existentes.
- Informações relacionadas ao chamado atual.

Implemente uma ação explícita, como "Compartilhar com a Cobra".

O jogador deve conseguir conferir o conteúdo antes de confirmar o envio
e cancelar sem perder a tarefa.

Preserve, quando disponíveis:

- Origem do diagnóstico.
- Computador.
- Comando relacionado.
- Contexto da tarefa.
- Validade da informação.

Encaminhe o conteúdo para a conversa apropriada no Papo.

Respeite as regras existentes de diagnóstico, evidência e progressão.

Texto copiado pelo jogador não deve adquirir automaticamente o status
de evidência verificada.

Não implemente antecipadamente a mentoria contextual completa da
M5.2.7 nem o sistema ampliado de evidências da M5.2.8.

### 4.6. Integração com a central de notificações

Integre os aplicativos à central de notificações existente.

Reutilize os mecanismos atuais, incluindo Partida.Atual.CentralAvisos,
Dia.Rotina e demais estruturas pertinentes após conferir sua implementação.

Não crie uma segunda central independente.

Considere notificações relacionadas a:

- Novas mensagens.
- Correio.
- Chamados.
- Respostas da Cobra.
- Eventos relevantes dos aplicativos.

Garanta que:

- A notificação encaminhe ao recurso específico.
- Uma mensagem abra a conversa correta.
- Um chamado abra seus detalhes.
- O estado de leitura seja consistente.
- Não ocorram notificações duplicadas.
- Recarregar uma partida não reproduza eventos já consumidos.
- Aplicativos minimizados sejam restaurados corretamente.
- Notificações não revelem informações ainda indisponíveis ao jogador.

Evite excesso de avisos e interrupções desnecessárias.

### 4.7. Sincronização dos chamados entre computador e celular

Garanta consistência entre o estado dos chamados exibidos no computador
e no celular.

Utilize uma única fonte de verdade, respeitando o modelo de domínio
existente.

Verifique todas as transições de estado efetivamente suportadas:

- Recebimento.
- Visualização.
- Aceitação.
- Recusa.
- Atendimento.
- Resolução.
- Encerramento.
- Outras transições previstas pelo motor.

Uma alteração realizada em uma superfície deve ser refletida na outra
sem necessidade de reiniciar a aplicação.

Teste também:

- Janelas já abertas.
- Aplicativos minimizados.
- Troca de superfície.
- Salvamento e carregamento.
- Chamados indisponíveis.
- Transições inválidas.
- Eventos repetidos.
- Isolamento entre contextos e computadores.

Não duplique as regras de negócio na interface.

Preserve a identidade visual própria do celular e não antecipe a
reformulação prevista na M5.2.6.

### 4.8. Preservação da tarefa em andamento

Ao alternar aplicativos, preserve o contexto pertinente de cada tarefa.

Inclua:

- Janela ativa.
- Aplicativo de origem.
- Campo anteriormente focado.
- Cursor e seleção.
- Posição de rolagem.
- Abas e documentos ativos.
- Rascunhos não salvos.
- Histórico de desfazer e refazer.
- Diretório atual.
- Filtros e pesquisas.
- Sessão do terminal.
- Comando em edição.
- Conversa selecionada.
- Histórico do navegador.
- Chamado selecionado.
- Computador e alvo de trabalho.

Valide abertura, minimização, restauração, maximização, encaixe,
fechamento e alternância por teclado.

Ao encerrar um aplicativo aberto por outro, devolva o foco ao contexto
adequado sempre que ainda estiver disponível.

Respeite os contratos atuais de persistência. Diferencie estado
transitório de interface e estado que precisa sobreviver ao carregamento.

## 5. Arquitetura e integridade

Prefira mecanismos compartilhados para:

- Encaminhamento de ações entre aplicativos.
- Resolução de destinos.
- Associação de arquivos.
- Área de transferência simulada.
- Abertura ou ativação de janelas.
- Preservação e restauração de contexto.
- Tratamento de destinos inválidos.
- Integração com notificações.

Avalie a necessidade de um roteador interno de ações tipadas entre
aplicativos, integrado à arquitetura existente.

Evite:

- Dependências circulares.
- Chamadas cruzadas frágeis entre controles.
- Duplicação de regras de negócio.
- Estado global mutável desnecessário.
- Assinaturas duplicadas de eventos.
- Referências a nós já liberados.
- Reconstrução desnecessária de interfaces.
- Crescimento indiscriminado de Estacao.cs.

Mantenha o motor puro, determinístico, imutável e independente do Godot.

Não introduza acesso direto à rede, relógio real ou sistema de arquivos
do hospedeiro no motor.

Ações exclusivamente visuais não devem alterar Geracao nem invalidar
evidências.

Mutações reais do mundo devem seguir os mecanismos oficiais e respeitar
as regras de validade das evidências.

Preserve a compatibilidade com saves antigos e o isolamento por
computador.

## 6. Conformidade com o Design System

Aplique integralmente docs/mourisco-design-system.md, incluindo os
critérios da seção 9.

Reutilize a fundação visual da M5.2.3.1 e os componentes homologados
na M5.2.4.

Observe especialmente:

- Tokens semânticos de cores.
- Temas claro e escuro.
- Cantarell e Fira Code conforme sua finalidade.
- Iconografia compartilhada.
- Estados normal, hover, pressionado, selecionado, foco e indisponível.
- Indicador de foco visível.
- Menus de contexto compartilhados.
- Seleção compacta de alvo.
- Notificações padronizadas.
- Diálogos e confirmações consistentes.
- Feedback contextual.
- Redução de movimento.
- Textos em PT-BR.

No desktop, respeite:

- Painel único de 32 px lógicos.
- Cabeçalho de janela de 40 px.
- Controles de janela de 26 px.
- Faixas fixas de até 76 px nos casos aplicáveis.
- Área útil interna mínima de 80%.
- Modo compacto quando necessário.
- Separação entre HUD do jogo e interface do MouriscoOS.

Não empilhe novas barras permanentes para acomodar as integrações.

Priorize ações contextuais, menus existentes, atalhos e elementos
compactos.

No navegador, preserve a integração das abas ao cabeçalho e a barra
de endereço compacta conforme o Design System.

Não aplique indiscriminadamente ao celular os padrões dimensionais do
desktop.

## 7. Cenários obrigatórios de ponta a ponta

Implemente e valide os seguintes cenários, adaptando os dados ao conteúdo
real da simulação.

### Cenário A — Investigação de chamado

1. Receber um chamado no celular.
2. Consultá-lo no computador.
3. Abrir uma referência relacionada.
4. Acessar o recurso no aplicativo apropriado.
5. Investigar pelo terminal.
6. Compartilhar um diagnóstico com a Cobra.
7. Retornar ao chamado.
8. Conferir a sincronização entre as duas superfícies.

### Cenário B — Arquivos, terminal e editor

1. Navegar até um diretório.
2. Abrir o terminal naquele local.
3. Executar um comando.
4. Copiar o resultado.
5. Abrir um documento no editor.
6. Colar e editar o conteúdo.
7. Alternar para outro aplicativo.
8. Retornar e conferir o rascunho, cursor e seleção.

### Cenário C — Mensagem e navegador

1. Abrir uma conversa ou mensagem.
2. Ativar um link.
3. Conferir o destino no navegador simulado.
4. Navegar entre páginas.
5. Fechar ou minimizar o navegador.
6. Conferir o retorno à mensagem original.

### Cenário D — Notificações

1. Receber uma notificação.
2. Abrir o destino correspondente.
3. Conferir o conteúdo e o estado de leitura.
4. Alternar entre aplicativos.
5. Salvar e recarregar a partida.
6. Confirmar a ausência de duplicações.

### Cenário E — Isolamento e recuperação

1. Trabalhar com computadores diferentes.
2. Abrir caminhos semelhantes em cada computador.
3. Manter rascunhos independentes.
4. Simular perda de acesso ou recurso removido.
5. Tentar acessar uma referência antiga.
6. Conferir feedback, recuperação e ausência de perda de dados.

### Cenário F — Continuidade após salvamento

1. Iniciar uma tarefa envolvendo múltiplos aplicativos.
2. Manter um documento com alterações pendentes.
3. Salvar e carregar a partida.
4. Conferir a restauração do estado persistente.
5. Verificar que eventos não foram executados novamente.
6. Validar a compatibilidade com saves anteriores.

## 8. Testes automatizados

Amplie as suítes existentes do motor, desktop e Godot conforme a
responsabilidade de cada comportamento.

Crie verificações específicas para a M5.2.5, seguindo a organização e
nomenclatura dos testes anteriores.

Cubra, no mínimo:

- Compartilhamento de texto.
- Operações de arquivos e referências inválidas.
- Associação de arquivos.
- Abertura e reutilização de aplicativos.
- Links válidos e inválidos.
- Navegação simulada.
- Integração bidirecional entre terminal e arquivos.
- Compartilhamento e cancelamento de diagnósticos.
- Validade das evidências.
- Sincronização dos chamados.
- Notificações e prevenção de duplicações.
- Foco e retorno ao aplicativo de origem.
- Preservação de rascunhos.
- Isolamento entre computadores.
- Persistência e retrocompatibilidade.
- Permissões e estados indisponíveis.
- Navegação por teclado.
- Redimensionamento.
- Redução de movimento.
- Regressões das etapas anteriores.

Exercite os fluxos reais da interface sempre que possível.

Não substitua testes funcionais por verificações superficiais da
existência de métodos, nós ou textos.

Não remova, enfraqueça ou desative testes existentes para obter
aprovação.

## 9. Validação integral na VM

A validação na VM é obrigatória.

Siga docs/DESENVOLVIMENTO_VM.md para verificar o ambiente, sincronizar
as alterações e executar os testes.

Utilize a configuração SSH vigente do projeto.

Referência de acesso:

    ssh -F ~/.ssh/manguinhos-aws-1219.conf manguinhos

Antes da sincronização, confira o estado Git local e remoto, preserve
alterações preexistentes e confirme que a VM receberá exatamente a
versão que será homologada.

Execute na VM:

    ~/bin/validar-manguinhos

Ou, a partir da máquina local:

    ssh -F ~/.ssh/manguinhos-aws-1219.conf manguinhos \
      '~/bin/validar-manguinhos'

Verifique:

- Compilação C#.
- Importação do projeto no Godot 4.8.
- Testes do motor.
- Testes do desktop.
- Testes do Godot.
- Testes específicos das integrações.
- Regressões.
- Logs de execução.
- Erros de ciclo de vida e referências inválidas.
- Geração das capturas.

Corrija as falhas identificadas e repita a validação integral até obter
aprovação.

Não considere a validação local como substituta da validação na VM.

## 10. Auditoria visual obrigatória

Gere capturas reais dos fluxos implementados na VM.

Execute a matriz obrigatória do Design System:

| Resolução | Escala do SO | Tema |
|---|---:|---|
| 1024 × 600 | 150% | Claro |
| 1024 × 600 | 150% | Escuro |
| 1920 × 1080 | 80% | Claro |
| 1920 × 1080 | 80% | Escuro |
| 1920 × 1080 | 100% | Claro |
| 1920 × 1080 | 100% | Escuro |

Inclua verificações complementares de escala intermediária, fonte
ampliada e redução de movimento conforme o Design System.

Capture também as superfícies do celular nas resoluções aplicáveis,
respeitando sua escala própria.

Documente visualmente:

- Menus de integração entre aplicativos.
- Abertura de arquivos.
- Opções de abertura contextual.
- Terminal aberto a partir de um diretório.
- Arquivo aberto a partir do terminal.
- Links em mensagens.
- Navegador aberto pelo link.
- Compartilhamento de diagnóstico.
- Conversa com a Cobra.
- Central de notificações.
- Chamados no computador e no celular.
- Retorno do foco.
- Aplicativos lado a lado.
- Estados de erro.
- Estados indisponíveis.
- Modo compacto.

Inspecione efetivamente as imagens geradas, inclusive em tamanho
original quando necessário.

Verifique:

- Cortes.
- Sobreposições.
- Conteúdo fora da janela.
- Contraste.
- Legibilidade.
- Alinhamento.
- Hierarquia visual.
- Ícones.
- Espaçamento.
- Foco visível.
- Barras redundantes.
- Rolagem excessiva.
- Conteúdo útil.
- Funcionamento em janelas pequenas.

Meça as dimensões efetivas das superfícies alteradas e registre a
porcentagem de área útil.

Corrija as divergências e gere novas capturas.

Não considere a simples geração de screenshots como auditoria visual.

## 11. Exportação e teste dos executáveis

Após aprovação da validação integral, siga o procedimento estabelecido
nas etapas anteriores.

Execute na VM:

    ~/bin/exportar-manguinhos

Confira:

- Exportação Linux.
- Exportação Windows.
- Integridade SHA-256.
- Inicialização do executável Linux em Xvfb.
- Funcionamento básico do executável exportado.
- Encerramento normal.
- Ausência de erros relevantes nos logs.

Preserve os artefatos das etapas anteriores.

Diferencie exportação Windows bem-sucedida de execução nativa no
Windows. Não declare homologação nativa sem executá-la.

## 12. Evidências e documentação

Organize localmente as evidências em:

    builds/M5.2.5/
    ├── index.html
    ├── relatorio.md
    ├── capturas/
    ├── comparacao/
    └── logs/

Siga o padrão adotado na M5.2.4.

Crie uma galeria HTML navegável com:

- Comparações antes e depois.
- Filtros por aplicativo.
- Filtros por fluxo.
- Filtros por resolução.
- Filtros por escala.
- Filtros por tema.
- Identificação dos estados apresentados.
- Acesso às imagens originais.

Utilize capturas reais e comparáveis.

Atualize:

- docs/QOL/M5.2.md
- tests/Manguinhos.Desktop.Testes/README.md
- Demais documentos diretamente afetados, se necessário.

Na seção da M5.2.5, registre:

- Data da execução.
- Escopo implementado.
- Decisões arquiteturais.
- Comportamentos entregues.
- Atalhos adicionados ou modificados.
- Compatibilidade de saves.
- Resultados por suíte.
- Diferença em relação à referência anterior.
- Medidas da interface.
- Resultado da auditoria visual.
- Caminhos das evidências.
- Resultado das exportações.
- Pendências e limitações.
- Justificativa de critérios inaplicáveis.

Preserve o histórico das etapas homologadas.

Somente atualize a próxima execução para M5.2.6 quando todos os
requisitos e critérios de aceite da M5.2.5 estiverem atendidos.

Não altere o Design System para acomodar divergências da implementação.

## 13. Limites de escopo

Mantenha o trabalho concentrado na M5.2.5.

Não antecipe:

- M5.2.6 — Experiência no celular.
- M5.2.7 — Cobra como mentora contextual.
- M5.2.8 — Diagnóstico e evidências.
- M5.2.9 — Auditoria global.
- M5.2.10 — Estabilização e homologação final.

Prepare pontos de integração reutilizáveis para essas etapas quando
necessário, evitando implementar funcionalidades futuras.

Não introduza reformulações visuais generalizadas, novas dependências
desnecessárias ou alterações nas regras de progressão do jogo.

Preserve alterações preexistentes do usuário e não publique mudanças
em repositórios externos sem autorização.

## 14. Critérios obrigatórios de conclusão

Antes de declarar a M5.2.5 concluída, confira individualmente:

- [ ] Área de transferência compartilhada.
- [ ] Associação entre arquivos e aplicativos.
- [ ] Links interativos em mensagens e documentos.
- [ ] Integração entre terminal e gerenciador de arquivos.
- [ ] Compartilhamento de diagnósticos com a Cobra.
- [ ] Integração com a central de notificações.
- [ ] Sincronização de chamados entre computador e celular.
- [ ] Preservação da tarefa entre aplicativos.
- [ ] Fluxos de erro e recuperação exercitados.
- [ ] Compatibilidade com saves antigos.
- [ ] Isolamento entre computadores.
- [ ] Conformidade com o Design System.
- [ ] Teclado, foco e seleção validados.
- [ ] Redimensionamento e modo compacto validados.
- [ ] Redução de movimento validada.
- [ ] Novos testes automatizados implementados.
- [ ] Regressões anteriores preservadas.
- [ ] Validação integral aprovada na VM.
- [ ] Seis combinações visuais inspecionadas.
- [ ] Evidências organizadas localmente.
- [ ] Exportações verificadas.
- [ ] Documentação atualizada.
- [ ] git diff --check sem problemas.

Mantenha em aberto qualquer item com falha, evidência ausente ou
divergência sem exceção aprovada.

## 15. Relatório final

Ao finalizar, apresente:

1. Resumo executivo da implementação.
2. Situação individual dos oito requisitos da M5.2.5.
3. Arquitetura adotada para integração entre aplicativos.
4. Principais arquivos adicionados e modificados.
5. Fluxos de ponta a ponta validados.
6. Resultado dos testes em tabela comparativa com a M5.2.4.
7. Resultado da auditoria visual por resolução, escala e tema.
8. Medidas de área útil e conformidade visual.
9. Resultado da validação integral na VM.
10. Resultado das exportações.
11. Links locais para a galeria, relatório, capturas e logs.
12. Pendências e limitações reais.
13. Parecer sobre a liberação da M5.2.6.

Informe explicitamente o estado final da etapa utilizando uma das
classificações:

- CONCLUÍDA E HOMOLOGADA
- IMPLEMENTADA COM PENDÊNCIAS DE HOMOLOGAÇÃO
- PARCIALMENTE IMPLEMENTADA

Não declare sucesso sem evidências verificáveis.

Inicie agora pela leitura obrigatória e pelo diagnóstico do código
existente. Prossiga autonomamente até a conclusão da etapa.
