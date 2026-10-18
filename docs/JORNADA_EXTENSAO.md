# Jornada de inscrição na extensão do Colégio Imperial

Jornada implementada em 18/10/2026 para a etapa 2 do [roadmap](../roadmap.md#42-amadurecimento-da-experiência-no-computador). Este documento registra as entregas e os critérios de validação da jornada; seleção e concessão da bolsa permanecem sob controle da campanha.

## Objetivo e base existente

A protagonista encontra a oportunidade de extensão, entende a atuação no telecentro, envia sua candidatura e consegue consultar o registro depois, inclusive em outra estação autorizada. Inscrição, seleção e concessão da bolsa são acontecimentos distintos; os dois últimos dependem da campanha.

O motor já oferece o edital em `http://colegio.sistemas/extensao`, requisitos e atividades, autenticação, verificação de vínculo, registro único por pessoa/processo e consulta compartilhada entre estações. O save conserva o registro. Rede indisponível, serviço parado, sessão visitante e ausência de vínculo impedem o envio. O navegador agora abre uma revisão em `/extensao/revisao` ao acionar “Preparar inscrição”; apenas “Confirmar inscrição” envia a candidatura. Visitantes e pessoas sem vínculo conseguem ler o edital em `/extensao`, com orientação de acesso e sem dados da inscrição. A revisão exige conta e vínculo; a confirmação revalida também rede e disponibilidade. Voltar ao edital não cria registro. Após o envio aceito, o navegador retorna à consulta da inscrição em `/extensao`.

O cartão “Protocolo de Inscrição” agora mostra candidata, processo, estação de origem e identificador próprio persistente. A revisão geral do serviço deixou de aparecer como número de inscrição. A confirmação e o reenvio devolvem o mesmo protocolo, consultável em outra estação autorizada.

## Telas e ações implementadas

Todas as páginas institucionais mantêm a identificação do Colégio e o crédito da Empresa Pública. O navegador usa os mesmos dados do motor consultados por `curl`.

| Momento | Conteúdo apresentado | Ação e resultado |
|---|---|---|
| Divulgação no correio | Mensagem institucional com nome do projeto, cooperação com a Fundação, atividades e link para o edital | “Ler edital” abre o navegador da estação atual. Ler a mensagem não envia candidatura |
| Edital | Objetivo comunitário, orientação docente, requisito do 3º ano técnico, dedicação de 12h semanais e etapas do processo | “Preparar inscrição” leva à revisão quando conta e vínculo permitem. O edital permanece legível para visitantes |
| Revisão antes do envio | Conta, vínculo verificado, processo e dedicação prevista; aviso de que a inscrição não concede bolsa | “Confirmar inscrição” envia uma única ação ao motor. “Voltar ao edital” não grava inscrição |
| Confirmação | “Inscrição registrada”, protocolo estável, candidata, processo e estação de origem do registro | “Consultar comprovante” permite rever o mesmo registro; não há novo botão de envio para candidata já inscrita |
| Consulta posterior | Mesmo protocolo e dados do registro, com seleção e bolsa explicitamente dependentes da campanha | Disponível pelo edital após autenticação em outra estação autorizada; dispensa acesso à área administrativa |

Não há formulário de dados pessoais inventados, upload de documentos ou aceite obrigatório de leitura. A conta identifica a protagonista, e a campanha fornece seus vínculos. Datas de abertura e encerramento e valor da bolsa permanecem abertos; a implementação não deve inventá-los nem encerrar inscrições pelo relógio sem regra de campanha definida.

## Estados e retomada

| Estado observado | Texto ou orientação | Próximo passo |
|---|---|---|
| Visitante | “Entre com sua conta para consultar ou enviar sua inscrição.” | Entrar pelo painel do MouriscoOS e atualizar, mantendo o endereço do edital |
| Sem vínculo | “A inscrição exige matrícula ativa no Colégio Imperial.” | Manter edital acessível; não oferecer concessão de vínculo pela interface |
| Elegível, sem registro | “Nenhuma inscrição enviada.” | Preparar e revisar a candidatura |
| Revisão aberta | “Confira o processo e a conta antes de enviar.” | Confirmar ou voltar; abrir essa tela não registra candidatura |
| Falha de DNS ou enlace | Identificar a falha de conexão; “Restabeleça a rede e consulte novamente sua inscrição antes de tentar enviar.” | Atualizar a mesma rota após recuperação, sem redirecionar ao início |
| Serviço indisponível | “O serviço está temporariamente indisponível. Consulte novamente após a normalização.” | Preservar a rota; não apresentar sucesso ou comprovante com base na tela anterior |
| Registro existente | “Inscrição registrada. A seleção e a concessão da bolsa dependem da campanha.” | Exibir o comprovante, inclusive após tentativa repetida |

Revalidar sessão, vínculo, rede, disponibilidade e existência de registro no momento da confirmação. Uma página de revisão aberta antes da queda da rede não autoriza o envio posterior sem essa validação. Se a consulta falhar depois de um envio aceito, o registro permanece no serviço; quando a rede voltar, consultar recupera o comprovante. Uma falha antes do envio aceito não cria registro nem notificação de sucesso.

A simulação atual é síncrona: não é necessário inventar envio pendente em segundo plano. Ao trocar de estação ou carregar o save, consultar o serviço determina se houve registro. A revisão pode ser reaberta a partir do edital; não exige rascunho persistente nesta etapa.

## Dados e efeitos implementados

O comprovante pertence ao serviço institucional, associado à pessoa e ao processo, com identificador persistido na primeira inscrição aceita. Reenvios retornam esse mesmo registro e não mudam protocolo, estação original ou revisão do serviço. Saves antigos com inscrição recebem um protocolo por migração determinística, preservado nas gravações seguintes. Os formatos são `CI-EXT-2026-` e `UFGB-IC-2026-`, seguidos de 12 caracteres hexadecimais derivados da instituição, processo e pessoa. A identificação não depende da revisão do serviço, do relógio nem da estação de consulta.

A divulgação chega na segunda-feira ao meio-dia, ao término previsto do simulado, mesmo se a protagonista perder a prova. A confirmação nasce da observação do registro aceito e é entregue uma única vez, com o protocolo e link para consulta. Os IDs de entrega, mensagens, leitura e inscrição sobrevivem juntos ao save; abrir o correio, recarregar ou repetir o envio não gera novas confirmações. O comprovante permanece consultável mesmo se a mensagem já foi lida. No desktop, “Ler edital” e “Consultar comprovante” abrem o navegador da estação em uso. No celular, a mesma mensagem mostra o endereço e orienta a usar uma estação.

O registro não concede vínculo com o telecentro, permissão administrativa, seleção, bolsa ou evidência técnica de chamado. Não altera as gerações de rede e equipamentos. Estar numa estação E01/E02 não substitui a verificação de conta e vínculo.

## Ordem de implementação e aceite

1. **Implementado em 18/10/2026:** leitura pública do edital, proteção dos dados da inscrição e revisão antes do envio. Verificar acesso por mouse e teclado, retorno sem inscrição e revalidação quando a sessão ou a rede muda com a revisão aberta.
2. **Implementado em 18/10/2026:** protocolo próprio persistente, confirmação e consulta posterior, com migração dos registros antigos. Verificar envio repetido sem mutação, consulta em outra estação, logout sem exposição do comprovante e save antigo com registro migrado.
3. **Implementado em 18/10/2026:** divulgação e confirmação no correio, com gatilho de divulgação na segunda-feira ao meio-dia; verificar que cada mensagem aparece uma única vez e que seu link abre a estação atual.
4. **Validado:** jornada completa: ler mensagem → edital → revisão → confirmar → trocar de estação → consultar → salvar e reabrir. Repetir com falha antes do envio e com consulta indisponível depois de um envio aceito. Conferir que navegador e `curl` observam o mesmo registro e as mesmas restrições.

A etapa 2 do roadmap está implementada com o gatilho narrativo e a jornada de inscrição. Aprovação e concessão de bolsa continuam para a campanha; downloads e leitores de documentos pertencem à etapa seguinte de amadurecimento.

## Validação da primeira entrega

Os 165 testes do motor passaram, incluindo leitura pública, revisão sem gravação, perda de conta/vínculo/conectividade antes da confirmação, serviço parado, repetição sem duplicação e restauração do registro. A suíte de desktop com Xvfb cobre revisão e retorno pelo teclado, foco inicial fora do botão Confirmar, envio explícito, consulta em outra estação e logout sem exposição da candidatura. As capturas da revisão e da confirmação foram inspecionadas em 1280×720. As notificações foram integradas na entrega de correio descrita abaixo.

## Validação do comprovante persistente

168 testes do motor aprovados: protocolo estável após mudança de revisão, reenvio em outra estação sem mutação, leitura pelo navegador e por `curl`, consulta autenticada, logout sem exposição e restauração do save. A migração de `telecentro-1` e `estacoes-1` foi comparada ao estado original completo, incluindo preferências, revisão e estação de registro; leituras repetidas e novas gravações conservam o protocolo. O conteúdo novo recusa protocolos ausentes ou inconsistentes.

A suíte completa de desktop com Xvfb passou após essa entrega. A confirmação pelo teclado e as consultas em outra estação e em outro processo exibem o mesmo protocolo, preservando a estação original. A captura `extensao-comprovante` foi inspecionada em 1280×720.

## Correio e continuidade do save

O conteúdo passa a `correio-extensao-1`, lendo também `inscricoes-1` e os conteúdos anteriores. A migração acrescenta o item de divulgação à agenda, preserva leitura e mensagens existentes e mantém o protocolo. Uma inscrição antiga sem confirmação recebe uma mensagem ao ser observada pela partida; sua entrega também é persistida. O horário dessa mensagem é o da entrega, sem inventar uma data de inscrição que os saves antigos não guardavam.

172 testes do motor aprovados, cobrindo divulgação no horário com ou sem simulado, falha e revisão sem confirmação, reenvio sem nova mensagem, links, leitura, persistência e migração. A interface exercita o caminho correio → edital → revisão → confirmação → correio → comprovante e a consulta em outra estação, com restauração em outro processo.

A suíte completa de desktop com Xvfb passou: 134 verificações do desktop, 45 de contextos em cenas reais e 11 de restauração em outro processo, além das verificações do telecentro. A captura `correio-extensao-confirmacao` foi inspecionada em 1280×720, com protocolo, texto da confirmação e botão de consulta visíveis.
