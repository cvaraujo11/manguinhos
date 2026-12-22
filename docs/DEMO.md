# Manguinhos • Três dias no bairro

Demo de teste para Linux e Windows de 64 bits. Extraia o ZIP inteiro antes de abrir o executável. Deixe o arquivo PCK e a pasta de dados ao lado dele. No Linux, se o descompactador não preservar a permissão de execução, use `chmod +x Manguinhos.x86_64`. O executável Windows ainda não tem assinatura.

## Como jogar

Comece com **Novo jogo** e mantenha **Incluir primeiros passos** para aprender os controles. Use WASD para andar, o mouse para olhar e E para interagir. C abre o celular. Consulte **Horário** para se orientar e **Mapa** para viajar. Esc fecha a interface em uso ou abre a pausa enquanto você anda.

- **Sábado** — Conheça o computador e consulte os chamados da gráfica no celular. Confira os prazos antes de sair de casa.
- **Domingo** — A gráfica fecha. Use o computador para trabalhar no servidor de casa. A janela Objetivos e a Cobra ajudam no diagnóstico.
- **Segunda** — Vá ao Colégio Imperial a partir das 7h. Use E no aviso perto da porta do laboratório para participar do simulado das 8h. A entrada termina às 8h15. Perder a prova muda o balanço, mas você ainda pode terminar. À tarde, confira os chamados do laboratório.

A partir das 18h, use E na cama do quarto. Nas duas primeiras noites você acorda às 6h30. Na terceira, a cama encerra a demo. O balanço mostra a prova, os atendimentos e a reputação. Ele separa os compromissos vencidos das ofertas que expiraram sem penalidade. Em partidas antigas, vencimentos sem essa informação aparecem como “sem registro de aceite”.

## Acessibilidade e desempenho

Abra **Opções** na tela inicial ou na pausa. As escolhas ficam em `user://opcoes.cfg` e valem para todas as partidas. **Padrões** restaura todas as opções, inclusive volume e teclas.

- **Controles** — Clique na ação e pressione uma letra, um número ou a barra de espaço. Esc cancela a alteração. Se a tecla já estiver em uso, escolha outra. As setas continuam disponíveis para andar. Este guia usa as teclas de fábrica.
- **Acessibilidade** — Ajuste a escala da interface entre 75% e 200% e a fonte do terminal entre 12 e 32 px. Em escalas grandes, use as barras de rolagem ou Tab para alcançar mais controles. Em telas estreitas, consulte o nível e a experiência na pausa.
- **Alto contraste** intensifica a diferença entre tons claros e escuros e reforça o contorno de interação. **Reduzir movimento** torna instantâneas a aproximação da inspeção e a entrada dos avisos do celular.
- **Vídeo** — Ajuste o campo de visão vertical entre 55° e 100°. O modo gráfico leve desenha o mundo 3D a 70% da resolução por eixo e desativa o brilho, a oclusão de ambiente e o antisserrilhado MSAA. Os textos mantêm a resolução da interface.

### Iluminação e desempenho

Em **Opções → Vídeo**, o padrão do Forward+ inclui sombras suaves, oclusão de ambiente (SSAO) e brilho discreto. O sol cruza a mesa às 8h. À noite, a lâmpada do teto e o monitor iluminam o quarto.

- Para ver a luz refletida pelas superfícies próximas, ative **Luz indireta (SSIL · Forward+)**. O efeito tem custo adicional e depende do que está visível na tela.
- Para aliviar o processamento, ative **Modo gráfico leve**. Ele também desliga o feixe de luz, a poeira e as sombras da lâmpada. Ao sair desse modo, o jogo recupera suas preferências de SSAO e SSIL.
- Para ocultar apenas as partículas sem perder o feixe, use **Acessibilidade → Reduzir movimento**.
- Com o renderizador de compatibilidade, SSAO e SSIL ficam indisponíveis. O ciclo de luz continua funcionando.

## Interagir e inspecionar

Aproxime-se a até 1,8 m e mire no objeto. O anel no centro da tela e o contorno amarelo indicam a área de interação. A mira dá preferência ao centro e aceita uma pequena margem ao redor dele.

- **Segure F** para aproximar a câmera e consultar detalhes. Solte F para voltar. A inspeção não altera o equipamento e não conta como prova de um chamado.
- **Pressione E** fora da inspeção para executar a ação exibida. No roteador do quarto, confira o aviso de conexão ou desconexão e a posição do cabo.
- A mira fica oculta ao abrir o celular, usar a estação ou pausar o jogo.

### Manutenção no quarto

1. Mire no botão frontal abaixo da gaveta do disco e pressione **E** para desligar o PC. O notebook-servidor continua funcionando.
2. Mire na parte inferior do gabinete e pressione **E** para levantar a tampa. Mire na alça amarela da gaveta e pressione **E** para puxá-la. Segure **F** para inspecionar.
3. Recoloque a gaveta, feche a tampa e ligue o PC pelo mesmo botão. O monitor dá acesso ao MouriscoOS. A manutenção é uma demonstração local e volta ao estado inicial ao sair da cena ou recarregar a partida.

Na prateleira, mire no roteador para mover o cabo ou no interruptor amarelo à direita para ligar e desligar a rede. Essas ações alteram a conectividade da partida. O ventilador de coluna tem um interruptor próprio. Na gráfica, aguarde a folha sair para consultar o resultado do painel.

## Orientação durante a jornada

Sem um chamado fixado, o painel acompanha o tutorial, o portal, os pedidos do domingo e o simulado. A partir das 18h ele indica como voltar para casa e dormir. Depois de fazer a prova ou de perder o horário, a jornada continua até o balanço. Confira a orientação da história na pausa ou em **C → Horário**, mesmo quando estiver acompanhando um chamado.

Um marcador mostra o nome do objeto e a distância em metros. A seta lateral indica para qual lado virar. No corredor de casa, siga a indicação do quarto. Aproxime-se e mire até aparecer a ação com E. O marcador indica onde investigar e não altera o alcance da interação.

Para jogar sem painel de objetivos, faixa de instruções e marcadores, desative **Opções → Acessibilidade → Orientações e marcadores**. A preferência vale também na próxima sessão. Os comandos de interação, o relógio, os avisos e as consultas manuais continuam disponíveis. Desativar o guia não pula o tutorial, não desafixa o chamado e não suspende os prazos.

## Acompanhar um chamado

Ao andar, pressione **J** para consultar Chamados. Assuma um pedido para fixá-lo na tela. Se já houver outro fixado, o jogo mantém sua escolha. Use **Fixar na tela** ou **Desafixar da tela** nos detalhes do celular ou em **Correio e chamados** no computador. Desafixar mantém o compromisso e o prazo.

1. **Chegar** — Consulte o destino do atendimento. Use **Abrir Mapa** no celular para localizar o lugar destacado. Alguns pedidos da gráfica podem ser atendidos de casa.
2. **Investigar e testar** — No local, confira qual equipamento usar e que resultado demonstrar. O contador mostra o prazo em tempo de jogo.
3. **Comprovar** — Com o teste válido, pressione **J** ao andar e escolha **Comprovar**, ou use **Comprovar solução** no computador. Se o ambiente mudar e invalidar o teste, o painel volta à investigação.

O chamado fixado acompanha o save. Ao resolver o pedido ou deixar o prazo vencer, o painel se fecha. Os primeiros passos têm prioridade durante o tutorial.

## Central de notificações

Abra **Esc → Central de notificações** enquanto anda. A central também fica na tela inicial do celular e no painel de rede do MouriscoOS. O relógio para durante a consulta. Use a roda do mouse ou Page Up e Page Down para rolar e Esc para voltar.

- **Novas** reúne os avisos ainda não marcados como lidos. Quando vários chegam juntos, um cartão destaca o de maior prioridade e informa quantos ficaram na central.
- **Histórico** guarda as últimas 120 atividades da partida. Marcar todas como lidas preserva os registros e não altera a leitura do correio.
- **Por dia** mostra objetivos concluídos, atrasos, experiência e variação da reputação em pontos percentuais. Os totais diários permanecem mesmo quando as atividades mais antigas saem da lista. Ao acordar, confira o resumo do dia anterior. No fim da demo, use **Resumo por dia** para rever a jornada.

Ao comprovar um chamado, confira o ganho de XP, a mudança efetiva de reputação e se subiu de nível. **Objetivo incompleto** indica que falta cumprir ou comprovar uma condição. **Ação indisponível** indica um impedimento, como tentar dormir cedo. **Erro técnico** indica uma falha na operação, como um comando inválido ou uma falha de gravação.

Partidas antigas continuam funcionando. O diário começa a registrar eventos a partir da atualização.

## Ritmo e compromissos

O relógio fica parado durante os primeiros passos. Em **Opções → Geral → Ritmo do jogo**, escolha quanto tempo real corresponde a uma hora do jogo. A escolha vale também na próxima sessão.

| Ritmo | Duração de uma hora | Com o celular aberto |
|---|---|---|
| Aprendizado | 4 minutos | Relógio parado |
| Equilibrado (padrão) | 2 minutos | Relógio em andamento |
| Simulação | 1 minuto | Relógio em andamento |

Você pode ignorar uma oferta ou selecionar **Recusar** e confirmar no celular ou no MouriscoOS. A recusa é definitiva e fica no histórico. Nenhuma dessas escolhas reduz a reputação.

Cada chamado assumido que perde o prazo custa 5 pontos de reputação. Resolver rende 5 pontos, até o limite de 100, e a experiência indicada na oferta. A cada 50 XP você sobe um nível. Os avisos aparecem quando faltam 30 e 5 minutos, inclusive para chamados desafixados. Na segunda, há lembretes do simulado às 7h e às 7h45.

Antes de dormir, confira quais compromissos vencem, quantas ofertas expiram sem penalidade e como fica sua reputação. Pressione Esc para cancelar. Na última noite, confirme para ver o balanço final.

## Espera e progresso

Depois de concluir ou pular os primeiros passos, abra a pausa com Esc para esperar até as 18h. A prévia mostra o efeito sobre os prazos. Confirme ou pressione Esc para cancelar. Na manhã de segunda a espera vai somente até a abertura do colégio. Enquanto ainda dá para entrar no simulado, a opção de pular para a noite fica indisponível.

## Salvar e recuperar uma partida

Na abertura, escolha um dos três espaços. O jogo destaca o que teve a gravação mais recente. O primeiro reconhece o antigo `user://save.json`. O segundo e o terceiro usam `save2.json` e `save3.json`. As versões da demo no mesmo computador compartilham esses arquivos.

Abra a lista acima de **Continuar** para conferir o dia, a hora, o local e o objetivo de cada cópia disponível.

| Versão | Quando é gravada |
|---|---|
| Progresso atual | Nos marcos da partida, a cada minuto real se houver mudanças e ao salvar e sair |
| Cópia manual | Ao escolher **Esc → Salvar agora**, sem sair do jogo |
| Antes de avançar | Imediatamente antes da última espera ou noite de sono confirmada |
| Cópia anterior | Ao substituir um progresso atual válido por outro diferente |

Selecione a cópia, escolha **Restaurar cópia** e confirme. A restauração substitui o progresso atual desse espaço. Se o arquivo atual estiver corrompido ou incompatível, o jogo oferece as cópias válidas e guarda o arquivo recusado à parte antes de substituí-lo.

**Novo jogo** pede confirmação em espaços ocupados. Use um espaço livre para manter outra campanha. As cópias manuais e de retorno permanecem até a próxima gravação do mesmo tipo. **Rever balanço da demo** reabre uma partida concluída.

Se aparecer uma falha de gravação, confira o espaço livre e a permissão de escrita. O jogo tenta salvar novamente. Use **Salvar e sair** para confirmar a gravação antes de fechar. Se você fechar a janela durante uma viagem, o jogo aguarda a chegada para salvar. Em caso de erro, escolha **Voltar ao jogo** para preservar a sessão ou **Sair sem salvar** para descartar as mudanças desde a última gravação.

## Roteiro de validação

1. Comece com tutorial, confira a interação com o computador e termine os primeiros passos. Repita depois sem tutorial.
2. Confira a prévia de espera, cancele e verifique o relógio. Confirme na segunda tentativa e compare os vencimentos com a prévia.
3. Salve, feche e continue. Confira o dia, os chamados e a reputação.
4. Durma duas noites e faça a prova. Em outra partida, deixe passar das 8h15. Verifique os dois resultados no balanço.
5. Abra os créditos e o player. Confira a música e as atribuições. Teste a troca entre quarto, gráfica e colégio.
6. Antes da distribuição pública, teste as duas plataformas em hardware real, incluindo desempenho em 1080p, áudio e legibilidade com uma pessoa que ainda não conhece a demo.
