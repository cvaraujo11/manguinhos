# Manguinhos Online

**Proposta para discussão · 19/12/2026**

A primeira partida online deve responder a uma pergunta simples. Duas pessoas em computadores diferentes conseguem descobrir juntas por que a gráfica parou, preservar os pedidos da vizinhança e comprovar o conserto?

A proposta começa com uma dupla, evolui para salas privadas de até quatro pessoas e deixa bairros persistentes para uma etapa posterior. A [campanha individual](LORE.md) continua disponível offline, com seu próprio salvamento. O [Manguinhos Educação](MANGUINHOS_EDUCACAO.md) aproveita as mesmas salas para aulas mediadas por docentes.

Este documento descreve uma possibilidade de expansão. Não altera as decisões de [escopo](ESCOPO.md) nem a ordem do [roadmap](../roadmap.md). Tecnologias, capacidade, recompensas e marcos abaixo ainda precisam de validação.

## 1. Uma partida de sábado

Às 10h32, a dona da gráfica avisa pelo celular que precisa entregar 500 panfletos ao meio-dia. A multifuncional parou e há pedidos de outros clientes na fila. A dupla aceita o atendimento.

1. Ana examina a multifuncional na gráfica. Bruno consulta a fila no PC do balcão. Se o acesso remoto já estiver autorizado pela dona e configurado, ele também pode trabalhar de casa.
2. Ana encontra papel preso e libera a bandeja. Bruno percebe que o primeiro trabalho continua com erro. Os dois veem o efeito da intervenção nas respectivas interfaces.
3. Bruno identifica e cancela apenas o trabalho travado. Ana confere a saída dos pedidos. A dupla envia uma página de teste pelo PC do balcão.
4. O servidor confere os pedidos impressos e a evidência atual. O celular mostra o que foi recuperado, quem contribuiu e o que ainda falta. Se alguém esvaziou a fila inteira, a equipe precisa recuperar os pedidos antes de concluir.

O protótipo usa o incidente **Fila parada**, já modelado em [GraficaBairro.cs](../src/Manguinhos.Motor/GraficaBairro.cs). O horário, a encomenda e uma eventual receita de R$ 180 fictícios são exemplos de roteiro. Uma variante posterior pode combinar mudança de IP e fila travada, após validar cada falha separadamente.

Com quatro pessoas, a terceira pode investigar a rede enquanto a quarta acompanha o prazo, registra hipóteses e mantém a cliente informada. Os papéis podem mudar durante a missão. Uma pessoa que ficou sozinha deve conseguir terminar o serviço.

## 2. Entrar, jogar e voltar

| Modalidade | Entrada e continuidade | Tempo |
|---|---|---|
| Individual | Novo jogo ou partida local, sem conta online | Mantém as regras da [demo](DEMO.md) |
| Cooperativo privado | Criar bairro, convidar por código ou retornar a um bairro salvo | Relógio comum, pausa ao sair a última pessoa |
| Bairro persistente | Futuramente, várias equipes e serviços comuns, com alvo experimental de 8 a 32 pessoas | Calendário contínuo e compromissos coletivos transferíveis |
| Educação | Código temporário da atividade e ambiente separado por equipe | Docente inicia, pausa e encerra a prática |

Em **Jogar online**, o menu oferece criar bairro, entrar com código e retomar uma sessão. A lista de amigos pode vir depois. Na sala, todos conferem o dia, os participantes e os chamados em aberto antes de entrar. Quem cria a sala administra convites e pode revogá-los. A partida continua no servidor se essa pessoa sair.

- **Celular.** Mapa, presença da equipe, mensagens, pedidos de ajuda, responsáveis pelos chamados, prazos e votação para avançar o tempo.
- **MouriscoOS.** Terminais individuais, indicação de quem está usando cada máquina, evidências compartilhadas e histórico do atendimento. A Cobra oferece dicas graduais.
- **Ambientes 3D.** Cada pessoa vê os colegas presentes no mesmo interior. O mapa liga os locais. Não é preciso construir ruas contínuas para testar a cooperação.
- **Acessibilidade.** Preservar escala, contraste, redução de movimento e atalhos. Oferecer mensagens rápidas e avisos em texto para jogar sem voz. Exibir o nome e a ação do colega além de qualquer indicação por cor.

### O que acontece quando alguém quer dormir?

Abrir o menu interrompe apenas os controles locais. Para esperar ou dormir, a sala mostra o horário de destino e os compromissos atravessados pelo salto. Todos os participantes conectados precisam concordar. Recusa, ausência de resposta ou mudança de participantes cancela a votação. O servidor revalida os prazos antes de avançar.

O simulado de segunda-feira é individual. Uma pessoa pode fazer a prova enquanto outra atende a gráfica. Se uma atividade hoje avança o relógio local de imediato, no cooperativo ela ocupa apenas aquela personagem até a hora de término. Uma desconexão não conta como voto nem libera um salto silencioso ao reconectar. As regras para ausências prolongadas durante provas precisam de teste antes de abrir a campanha completa.

## 3. Vidas individuais, trabalho coletivo

A campanha solo acompanha a protagonista definida na [lore](LORE.md). No cooperativo, propõe-se que cada participante acompanhe a própria trajetória como integrante de uma turma do bairro. As escolhas pessoais de uma participante não decidem a seleção, a prova ou o concurso das demais.

| Pertence à pessoa | Pertence ao bairro ou à equipe |
|---|---|
| Identidade, posição, agenda, currículo e vínculos institucionais | Calendário, clientes, eventos e instituições |
| Quarto, homelab, inventário, saldo e permissões concedidas | Máquinas dos clientes, serviços, filas e contratos |
| Experiência, formação e reputação pessoal | Chamados, evidências autorizadas, caixa e reputação da equipe |
| Celular, correio e sessões de acesso | Registro de intervenções e documentação coletiva |

Visitar uma casa exige convite. Operar o homelab exige permissão específica, revogável. Uma credencial institucional continua pessoal mesmo quando a máquina é compartilhada.

### Trajetória proposta

| Etapa | O que se faz junto | O que permanece individual |
|---|---|---|
| Colégio Imperial | Montar laboratórios, estudar e atender a gráfica | Simulado, vestibular e [inscrição na extensão](JORNADA_EXTENSAO.md) |
| Telecentro da Fundação Manguinhos | Preparar uma oficina e manter as estações disponíveis | Seleção, bolsa e responsabilidades de cada vínculo |
| Universidade Federal da Guanabara | Desenvolver projetos, documentar soluções e pesquisar no telecentro | Disciplinas e iniciação científica |
| Guanabara Jr. | Organizar plantões e atender projetos da Fundação Manguinhos | Competências e participação em projetos |
| Empresa Pública de Infraestrutura e Sustentação Tecnológica | Sustentar serviços públicos em equipes distribuídas | Concurso e carreira |

A **Guanabara Jr.** seria o centro da cooperação de longo prazo. As equipes poderiam escolher nome e identidade de projeto, negociar prioridades, manter documentação, planejar compras e organizar escalas dentro da empresa júnior da campanha. O balanço mostraria a receita do projeto, os custos e o efeito do trabalho no bairro, por exemplo quantas estações voltaram a atender uma oficina.

Competências crescem com a prática. Suporte, redes, Linux, desenvolvimento, automação, nuvem simulada, bancos de dados, segurança defensiva, confiabilidade e gestão são áreas combináveis. Diagnosticar, explicar e validar também contam como contribuição. A última pessoa a clicar em concluir não recebe todo o crédito.

Eventos futuros incluem queda de energia, falha do provedor, matrícula escolar, feira de tecnologia, recuperação de armazenamento e migração de serviços. Um evento coletivo deve ter tarefas independentes e um efeito visível para a comunidade. O primeiro teste sugerido é manter uma oficina do telecentro funcionando durante uma indisponibilidade parcial.

## 4. Arquitetura proposta

A base atual separa o Godot 4 .NET do [motor C#](../src/Manguinhos.Motor/). Hoje, [Mundo](../src/Manguinhos.Motor/Mundo.cs) reúne a simulação e informações como um único local da personagem. Compartilhar esse objeto inteiro entre clientes faria uma viagem individual afetar os colegas e poderia expor dados privados.

```mermaid
flowchart LR
    A[Godot de Ana] <-->|WebSocket| S[Servidor de sessões .NET]
    B[Godot de Bruno] <-->|WebSocket| S
    S --> M[Manguinhos.Motor]
    M --> S
    S --> P[(PostgreSQL)]
    S --> O[Observabilidade]
```

O servidor recebe intenções, identifica o participante e decide quais ações são válidas. O motor continua puro e determinístico, sem Godot, disco, rede ou relógio real. No modo individual, um controlador local chama as mesmas regras. O servidor online controla o tempo simulado e a persistência.

| Componente proposto | Responsabilidade |
|---|---|
| `game/Multiplayer/` | Sala, conexão, avatares remotos, interpolação de movimento e atualização das interfaces |
| `src/Manguinhos.Contratos/` | Versão do protocolo, ações, respostas, eventos e visões filtradas do estado |
| `src/Manguinhos.Servidor/` | ASP.NET Core, WebSocket, identidade, permissões, relógio e processamento ordenado por sala |
| `src/Manguinhos.Persistencia/` | PostgreSQL, versões dos salvamentos, transações e recuperação |
| `tests/Manguinhos.Servidor.Testes/` e `tests/Manguinhos.Multiplayer.Testes/` | Concorrência, isolamento, falhas de conexão e jornadas com dois clientes |
| `infra/` | Docker Compose local, implantação inicial em uma VM Linux e métricas com OpenTelemetry |

Começar com um servidor modular. Avaliar ASP.NET Core Identity para contas persistentes. No protótipo, um convite concede entrada e uma credencial de retorno identifica a pessoa na sessão. Movimentação usa atualizações transitórias, separadas das alterações duráveis. Medir atraso, tráfego e custo por sala antes de escolher outro transporte ou distribuir o servidor.

### Uma ação de ponta a ponta

1. O cliente envia a intenção de cancelar um trabalho com identificador único da ação, máquina, identificador do trabalho e versão observada da fila.
2. O servidor identifica o autor pela conexão e verifica sala, presença física ou autorização remota, acesso à estação e estado atual do alvo.
3. A sala processa a ação em ordem. Se o trabalho já saiu, responde com o estado atualizado. Se for uma retransmissão da mesma ação, devolve o resultado anterior.
4. O motor calcula o novo estado. A revisão da sessão ordena as atualizações. A geração técnica da gráfica determina se as evidências continuam válidas. Caminhar ou enviar uma mensagem não invalida um teste.
5. O servidor grava a mudança, o identificador da ação e eventuais créditos na mesma transação. Só então confirma o resultado e envia a cada participante os dados que pode ver.
6. Ao retornar, o cliente recebe o estado autorizado atualizado e retoma o chamado. Se o servidor cair após a gravação e antes da resposta, repetir a ação não duplica o pagamento.

Leituras simultâneas são permitidas. Dois terminais podem consultar a fila, mas só uma intervenção pode cancelar o mesmo trabalho. O encerramento também deve ser único por chamado, mesmo que duas pessoas enviem comprovações diferentes ao mesmo tempo.

Todo comando opera sobre recursos fictícios do motor. Nenhuma entrada do terminal deve executar processos no computador real ou alcançar redes externas. O servidor não transmite o salvamento completo, credenciais, correio privado ou arquivos pessoais aos demais clientes.

## 5. Entregas e critérios de passagem

| Marco | Entrega | Como verificar |
|---|---|---|
| MP0 | Separar participante e ambiente | Duas pessoas em locais distintos alteram a mesma gráfica sem misturar inventários. Salvamentos individuais anteriores continuam abrindo. |
| MP1 | Sala privada | Dois PCs entram pela internet. Convite revogado e cliente incompatível recebem explicação. |
| MP2 | Presença 3D | Cada colega aparece uma vez no mesmo ambiente e desaparece ao viajar ou sair. |
| MP3 | Fila parada | Uma dupla conclui o atendimento. Testes antigos, pelo painel ou com pedidos perdidos falham. |
| MP4 | Coordenação | Pelo celular, a dupla divide tarefas e acompanha evidências sem depender de voz. |
| MP5 | Persistência e reconexão | Reiniciar o servidor e reenviar uma conclusão preserva a sessão e um único crédito. |
| MP6 | [Três dias no bairro](DEMO.md) | Até quatro pessoas chegam ao balanço com prova individual, prazos comuns e avanço por votação. |
| MP7 | Guanabara Jr. | Uma equipe repassa um plantão com histórico, orçamento e responsabilidades preservados. |
| MP8 | Bairro persistente | Validar carga, moderação, custo e tratamento das ausências antes de ampliar a capacidade. |

**Primeiro MVP jogável — MP0 a MP5.** Fazer uma rodada com dois PCs em redes diferentes, interromper uma conexão após a correção e comparar fila, pedidos, evidências e balanço após o retorno. Repetir com os papéis invertidos, com a saída do criador da sala e com tentativas concorrentes de conclusão. Rodar também os [testes da campanha individual](../README.md) para verificar regressões.

A expansão depende de observar se ambos tomam decisões relevantes e conseguem explicar o diagnóstico. Se uma pessoa apenas espera, revisar a distribuição das pistas antes de aumentar o número de participantes. Para o bairro persistente, ficam em aberto a política de ausências, a transferência de plantões, o custo por bairro e a moderação de salas públicas.
