# Manguinhos Educação

**Proposta pedagógica e técnica · 19/12/2026**

Uma turma recebe o mesmo chamado da gráfica. Uma dupla esvazia a fila e anuncia que resolveu o problema. Outra recupera os pedidos e imprime uma página de teste. Na discussão final, a professora mostra os dois resultados sem identificar os grupos e pergunta **como sabemos que o serviço voltou a funcionar para a cliente?**

Essa pergunta orienta a modalidade Educação. O objetivo é que cada estudante consiga investigar um incidente, justificar uma intervenção, verificar o resultado e comunicar o que aconteceu. O trabalho em equipe permite observar também como as pessoas compartilham pistas e revisam hipóteses.

A modalidade é uma extensão proposta do [Manguinhos Online](MULTIPLAYER.md). Aproveita os ambientes e as regras da [campanha](LORE.md), com sessões próprias para ensino. Painel docente, turmas, avaliações e relatórios ainda precisam ser desenvolvidos.

## 1. Público e formato

| Contexto | Uso sugerido | Adaptação |
|---|---|---|
| Ensino médio técnico | Primeiros atendimentos, redes e manutenção | Duplas, pistas graduais e roteiro de observação |
| Graduação e cursos tecnológicos | Administração de sistemas e continuidade de serviços | Incidentes com várias causas e justificativa das decisões |
| Extensão e formação profissional | Atendimento à comunidade e trabalho em equipe | Linguagem acessível, troca de papéis e devolutiva à pessoa atendida |
| Formação docente | Preparação de práticas e comparação de estratégias | Prévia do cenário, reprodução de tentativas e discussão da rubrica |

O piloto começa com uma turma pequena, duas duplas e uma aula de 50 minutos. Cada equipe recebe uma cópia independente da gráfica. O efeito das ações é compartilhado dentro da dupla. O erro de uma equipe não interrompe a aula das demais.

A instituição pode utilizar nomes fictícios e códigos temporários. Nenhuma atividade exige progresso na campanha, uma conta pessoal do jogo ou conhecimentos adquiridos em partidas anteriores. A aula não altera dinheiro, reputação ou currículo da campanha.

## 2. O que aparece para cada pessoa

### Docente

1. **Preparar aula.** Escolher um cenário, ler os pré-requisitos, experimentar a solução e conferir quais evidências o motor aceita. Definir duração, tamanho dos grupos, dicas disponíveis e critérios de avaliação.
2. **Abrir a turma.** Gerar um código de entrada com validade limitada, conferir participantes, montar equipes e iniciar as cópias do cenário a partir da mesma versão.
3. **Acompanhar.** Ver por equipe a última hipótese, o último teste, pedidos de ajuda e alertas de conexão. Abrir a sequência de ações relevantes antes de intervir.
4. **Intervir.** Mandar uma pista para uma equipe, pausar uma sala ou toda a turma, ampliar o tempo e permitir nova tentativa. Registrar a intervenção para contextualizar a avaliação.
5. **Encerrar.** Recolher a explicação individual, revisar evidências, comentar a rubrica e devolver o relatório a cada participante. Selecionar trechos sem identificação para discussão coletiva.

### Estudante

Ao entrar com o código, a pessoa vê a equipe, o problema relatado pela cliente, o tempo disponível e os critérios de entrega. O celular reúne as tarefas, o pedido de ajuda e um caderno compartilhado. O computador com MouriscoOS e os objetos do ambiente fornecem pistas sobre o mesmo incidente.

O caderno organiza o raciocínio em quatro perguntas.

- O que observamos e em qual equipamento?
- Qual é a nossa hipótese e como podemos testá-la?
- O que mudamos e por quê?
- Que resultado comprova a recuperação do serviço?

Cada integrante assina suas próprias observações. No encerramento, responde individualmente a uma pergunta curta e recebe a devolutiva. A dupla pode revisar o atendimento sem consultar o histórico de outras equipes.

### Limites de acesso

| Ação | Estudante | Docente da turma | Administração técnica |
|---|---|---|---|
| Operar equipamentos simulados | Própria equipe | Prévia ou intervenção identificada | Sem acesso pedagógico por padrão |
| Consultar tentativas | Próprias e registros coletivos da equipe | Turmas sob sua responsabilidade | Apenas diagnóstico operacional por padrão |
| Avaliar e publicar devolutiva | Autoavaliação | Sim | Não |
| Gerenciar servidor e disponibilidade | Não | Estado da aula | Sim |

## 3. Aula piloto — A fila parou

**Duração proposta de 50 minutos.** Usar dois computadores por dupla, com o jogo instalado, acesso ao servidor da turma e a gráfica previamente carregada. Antes da aula, abrir uma sessão de teste e verificar conectividade, escala da interface, legibilidade do terminal e funcionamento da pausa.

**Conhecimentos prévios.** Reconhecer arquivos, impressora e fila de impressão. Reservar uma demonstração curta para quem ainda não conhece os controles da [demo](DEMO.md).

**Enunciado entregue à turma**

> A gráfica precisa entregar uma encomenda ainda hoje. A impressora parou e há pedidos de vários clientes aguardando. Descubram o que aconteceu, recuperem o serviço e mostrem à dona da gráfica como verificaram que os pedidos foram atendidos. Registrem uma hipótese antes da primeira alteração.

### Roteiro de condução

| Minutos | Atividade | Evidência esperada |
|---|---|---|
| 0–5 | Apresentar o pedido, os controles e os critérios de entrega | Cada dupla identifica o que precisa preservar |
| 5–12 | Uma pessoa examina a multifuncional e a outra consulta o PC do balcão | Duas observações com indicação de origem |
| 12–20 | Comparar pistas, registrar a hipótese e escolher a primeira intervenção | Previsão do que deve mudar após a ação |
| 20–30 | Trocar papéis, executar a correção e acompanhar a fila | Registro do que mudou e do que ainda falhou |
| 30–38 | Verificar pedidos e testar pelo PC do balcão | Evidência atual e mensagem para a cliente |
| 38–45 | Comparar duas estratégias da turma | Explicação de um falso sucesso |
| 45–50 | Responder individualmente e enviar a tentativa | Justificativa de cada participante |

### Guia reservado ao docente

Usar o incidente de fila parada de [GraficaBairro.cs](../src/Manguinhos.Motor/GraficaBairro.cs). Há papel preso na bandeja e um trabalho com erro à frente dos pedidos válidos. Liberar somente a bandeja deixa uma segunda causa em aberto. Uma impressão feita pelo painel pode funcionar sem demonstrar que a fila do balcão voltou a operar.

A solução de referência é liberar o papel, identificar o trabalho com erro, cancelar apenas esse trabalho, verificar a saída dos pedidos válidos e imprimir a página de teste pelo PC do balcão. Aceitar outras sequências que preservem o resultado e tenham justificativa. Se a equipe apagar pedidos, orientar a recuperação a partir dos arquivos antes de repetir a comprovação.

| Quando intervir | Pista sugerida |
|---|---|
| O grupo ainda não comparou as fontes | “O que a impressora mostra? E o que o computador informa?” |
| A bandeja está livre e a fila continua parada | “Qual é o primeiro trabalho da fila? O que acontece com os próximos?” |
| A equipe apresenta apenas uma página do painel | “Por onde passam os pedidos da cliente? O teste percorreu esse caminho?” |
| A fila está vazia e faltam pedidos | “Quais documentos chegaram à bandeja? Onde ainda há cópias dos demais?” |

A Cobra pode oferecer as pistas em sequência. Consultar uma dica não desconta pontos automaticamente. A intervenção deve ajudar a formular o próximo teste.

**Pergunta individual de saída.** Se a impressora consegue emitir uma página pelo painel, por que a cliente ainda pode estar sem conseguir imprimir? Indique qual teste você faria e o que esperaria observar.

## 4. Avaliação formativa

O motor verifica o estado técnico. O docente avalia as justificativas, a participação e o aprendizado demonstrado. A rubrica abaixo é uma proposta de 10 pontos. Os critérios e seus pesos ficam visíveis antes da prática.

| Critério | Peso | Evidência completa | Evidência parcial | Sem evidência |
|---|---:|---|---|---|
| Diagnóstico em equipe | 2 | Relaciona as duas causas às observações | Identifica uma causa | Altera o ambiente sem hipótese |
| Intervenção em equipe | 2 | Libera a fila e preserva ou recupera os pedidos | Corrige parte do incidente | Deixa o serviço indisponível sem explicar a tentativa |
| Validação em equipe | 2 | Confirma pedidos e teste atual pela origem exigida | Mostra teste incompleto ou antigo | Declara sucesso sem testar |
| Colaboração individual | 2 | Compartilha uma pista e usa informação do colega para decidir | Registra uma contribuição isolada | Ainda não há registro ou observação de contribuição |
| Explicação individual | 2 | Explica o falso sucesso e propõe verificação adequada | Explica apenas uma das partes | Ainda não demonstra o raciocínio |

Atribuir 2, 1 ou 0 por critério, com até 6 pontos coletivos e 4 individuais. Antes de marcar ausência de evidência, permitir demonstração oral, escrita ou prática. Uma queda de conexão deixa o item pendente de revisão. Velocidade, quantidade de comandos e ordem de chegada não entram na pontuação.

### Exemplo de devolutiva

> A dupla recuperou todos os pedidos. Vocês perceberam que a fila continuava travada mesmo depois de liberar o papel. Na próxima tentativa, registrem qual trabalho apresentou erro antes de cancelá-lo. Na sua resposta individual, explique por que o teste pelo painel não verifica a comunicação com o balcão.

O relatório identifica atividade, versão, equipe, tentativa, intervenções docentes, evidências aceitas e recusadas, justificativas e próximos passos. A turma vê apenas exemplos escolhidos pelo docente sem identificação. A exportação proposta inclui PDF individual e CSV restrito ao docente. O piloto pode começar com a leitura na tela.

## 5. Sequência de práticas

Cada prática parte de uma necessidade do bairro. A tabela sugere adaptações de temas do motor para aulas futuras. A disponibilidade de cada cenário na modalidade Educação depende de preparação e teste.

| Prática | Competência | Entrega | Falso sucesso a discutir |
|---|---|---|---|
| Impressão na gráfica | Isolar causas e preservar pedidos | Pedidos impressos e teste pelo balcão | Fila vazia após apagar pedidos |
| Disco do balcão | Interpretar uso de armazenamento | Espaço recuperado no volume correto sem perder documentos | Medir o disco errado |
| Internet da gráfica | Distinguir rede local de conectividade externa | Comparar testes locais e externos simulados | Apenas o roteador responde |
| Servidor de casa | Relacionar nome, serviço e conteúdo | Abrir o serviço esperado pelo nome correto | Receber resposta da página errada |
| Laboratório do Colégio Imperial | Comparar estações e delimitar a falha | Relato antes e depois na estação afetada | Validar apenas no PC do professor |
| Oficina no telecentro | Organizar atendimento e continuidade | Preparar estações e repassar pendências ao turno seguinte | Encerrar o chamado com a oficina ainda inviável |

Como projeto final, uma equipe da Guanabara Jr. recebe a demanda de uma oficina da Fundação Manguinhos. Uma segunda equipe assume o plantão usando apenas a documentação entregue. O docente observa se o novo turno consegue confirmar o estado dos serviços e atender os participantes da oficina.

## 6. Funcionamento técnico

A proposta reutiliza a [arquitetura de sessões](MULTIPLAYER.md) e acrescenta um painel docente. O primeiro painel pode ser uma interface web servida pelo mesmo servidor .NET. Os estudantes continuam no cliente Godot. O cenário é definido por parâmetros e falhas conhecidas do motor. O servidor mantém o gabarito e envia aos clientes somente os dados autorizados.

| Registro | Conteúdo necessário |
|---|---|
| Turma | Docentes responsáveis, identificadores locais e equipes |
| Atividade | Versão do cenário, objetivos, estado inicial, tempo, dicas e rubrica |
| Tentativa | Equipe, participantes, cópia isolada do mundo, relógio, estado e ponto de retomada |
| Evento pedagógico | Autor, ordem, instante simulado, ação relevante, equipamento, resultado e validade da evidência |
| Avaliação | Entrega coletiva, resposta individual, critérios revisados e devolutiva |

### Ciclo de uma atividade

1. **Preparar.** O docente valida o cenário em uma cópia de prévia. Publicar fixa a versão usada pela turma. Editar depois cria uma nova versão para aulas futuras.
2. **Iniciar.** O servidor cria uma tentativa por equipe com o mesmo estado inicial. A autorização confere turma, equipe e tentativa em cada leitura e ação.
3. **Acompanhar.** Ações que alteram a simulação, testes relevantes, hipóteses e pedidos de ajuda alimentam a linha do tempo. O painel distingue horário de aula e tempo simulado.
4. **Pausar e retomar.** A pausa docente congela o relógio e as intervenções no mundo. Uma queda individual permite reconexão à mesma tentativa. Se toda a equipe cair, suspender sua sala e avisar o docente.
5. **Repetir.** Reiniciar cria outra tentativa sem apagar a anterior. A turma pode comparar o raciocínio entre rodadas. Evidências de uma tentativa não valem em outra.
6. **Entregar.** O servidor registra o estado final e bloqueia novas alterações técnicas. O docente pode reabrir a entrega com registro da decisão. A devolutiva individual permanece privada.

### Implantação, privacidade e inclusão

- **Laboratório local.** Priorizar um servidor na rede da instituição para o piloto. Validar uma aula com a internet externa indisponível. Uma oferta hospedada para várias instituições fica para depois dos testes de isolamento e capacidade.
- **Dados mínimos.** Usar apelidos ou identificadores da turma. Evitar gravação de voz, vídeo, teclas e conversas privadas. Manter o vínculo com nomes reais na instituição quando necessário.
- **Controle da turma.** Convites expiram e podem ser revogados. Restringir comunicação à turma, oferecer mensagens rápidas e permitir que o docente remova participantes. Evitar classificações públicas.
- **Retenção.** Antes do piloto, definir com a instituição quem consulta, exporta e exclui os registros, por quanto tempo são necessários e como tratar cópias de segurança. Testar a exclusão. Rever as condições de participação de menores antes de usar dados reais.
- **Acessibilidade.** Preservar as [opções da demo](DEMO.md), oferecer instruções textuais, permitir tempo adicional por equipe e aceitar explicações em diferentes formatos.
- **Poucos equipamentos.** Com um PC por dupla, alternar a operação e o registro. Nesse formato, o docente confirma as contribuições individuais por observação e resposta de saída, pois o terminal é compartilhado.

## 7. Plano de validação

| Etapa | Entrega | Critério para avançar |
|---|---|---|
| EDU0 · Preparação | Roteiro da gráfica e rubrica testados manualmente | Uma dupla entende o enunciado e o docente reproduz os falsos sucessos |
| EDU1 · Sala de aula | Entrada por código, duas equipes isoladas e painel de início, pausa e retomada | Uma equipe altera a fila sem afetar a outra. Participantes não conseguem consultar outra tentativa. |
| EDU2 · Piloto | Caderno, pistas, histórico, resposta individual e devolutiva em tela | Uma aula de 50 minutos termina com duas entregas coletivas e uma resposta por estudante presente |
| EDU3 · Nova tentativa | Reinício, comparação, relatórios e exclusão | A primeira tentativa permanece consultável até a exclusão e nenhuma evidência passa para a segunda |
| EDU4 · Expansão | Outros cenários e turmas maiores | Testes em equipamentos da instituição medem capacidade, latência, recuperação e carga de acompanhamento docente |

EDU0 pode começar com a demo individual. EDU1 depende do isolamento de salas e da cooperação na gráfica previstos em MP0 a MP3. Antes de usar EDU2 em uma turma, validar também a reconexão e a persistência de MP5. O piloto dispensa bairro persistente, economia, integração com plataformas de ensino e editor livre de cenários.

**Decisão após o piloto.** Comparar as hipóteses iniciais com as respostas de saída, registrar quantas pessoas distinguiram um teste local de um teste pelo balcão e ouvir quem teve pouca oportunidade de participar. Medir também o tempo de preparação, as interrupções e a quantidade de equipes que o docente conseguiu acompanhar. Usar esses resultados para decidir se a próxima aula deve ampliar a turma, revisar as pistas ou introduzir outro incidente.
