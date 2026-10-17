> Registro do item 12.5. O item 12.6 acrescentou Capacitor, retomada em primeiro plano e verificação entre perfis. Estado atual das plataformas em [RETOMADA_E_ANDROID.md](RETOMADA_E_ANDROID.md).
>
> A integração narrativa posterior acrescenta personagem, gráfica, Fedora e escolhas persistidas. Veja [LORE_NO_HOMELAB.md](LORE_NO_HOMELAB.md) para o estado atual da lore no episódio.

# Game NODO — episódio de homelab

**Registro:** 16/10/2026, horário de Brasília. Implementação do **item 12.5** de [GAME_NODO_ESCOPO.md](../GAME_NODO_ESCOPO.md). Os registros de base, contas e casca descrevem etapas anteriores; este documento e o [README da aplicação](../game-nodo/README.md) representam o estado atual.

## Recorte implementado

“Um serviço para chamar de seu” é um episódio técnico com um computador (`192.168.10.10`), um roteador (`192.168.10.1`) e um servidor (`192.168.10.20`). O jogador publica um portal, investiga uma sobrescrita local na resolução de `portal.lab` e comprova a recuperação. Os endereços pertencem somente à simulação: nenhum comando abre shell, escreve no sistema operacional ou acessa essa rede real.

A topologia e a causa do incidente são escolhas de implementação para tornar a proposta do primeiro episódio jogável. Na entrega do item 12.5, as mensagens eram registros de orientação do laboratório e a lore ainda não estava definida. A integração posterior está em [LORE_NO_HOMELAB.md](LORE_NO_HOMELAB.md). Startup, infraestrutura pública crítica, economia e capítulos seguintes não foram implementados.

| Ferramenta | Ligação ao mundo |
|---|---|
| Terminal | Comandos limitados sobre o mesmo estado; máquina selecionada e histórico dos últimos 30 eventos |
| Arquivos | Consulta e edição dos arquivos permitidos; configuração, conteúdo do portal e resolução de nome |
| Workspace | Máquinas, IPs, serviço, diretório publicado e observação atual; iniciar/parar/reiniciar o serviço |
| Rede | Consulta e alteração de `portal.lab`, editando o mesmo `/etc/hosts` do computador |
| Correio | Orientações de implantação, incidente e retorno após recuperação |
| Objetivos | Verificação pelo estado/evidência, início explícito do incidente, dicas graduais, retorno pedagógico, saves e rascunhos |
| Notas | Texto associado ao homelab, até 12.000 caracteres, gravado por ação explícita |
| Configurações | Conta Better Auth e explicação de armazenamento/navegação |

## Jogar localmente

Siga o [README](../game-nodo/README.md) para instalar e iniciar banco/API/web. Abra `http://127.0.0.1:5174`, clique em **Abrir estação**, entre/crie uma conta em **Configurações** e abra **Objetivos → Começar homelab**.

Um percurso possível, também usado na verificação do navegador:

1. Em **Arquivos**, selecione **Servidor** e edite `/etc/portal.conf` para conter `root=/srv/portal`. Clique em **Gravar arquivo**.
2. No **Workspace**, com o servidor selecionado, clique em **Iniciar serviço**. O portal lê a configuração ao iniciar/reiniciar; editar o arquivo de configuração sozinho não altera o diretório ativo.
3. No **Terminal**, selecione **Computador** e execute `curl http://portal.lab` ou use **Testar portal**. A resposta deve conter `app=nodo-homelab`.
4. Em **Objetivos**, clique em **Verificar resultado**. Após comprovar a implantação, leia o Correio e clique em **Iniciar incidente** quando quiser continuar.
5. Teste novamente. O nome agora leva à manutenção do roteador: há HTTP 200, mas o conteúdo não é o portal. `getent hosts portal.lab`, o IP do servidor no Workspace e `/etc/hosts` do computador permitem investigar a diferença.
6. Corrija a entrada de `portal.lab` para `192.168.10.20` em **Rede**, ou edite `/etc/hosts` do computador em Arquivos.
7. Reteste `http://portal.lab` pelo computador e clique em **Verificar resultado**. A recuperação é comprovada somente com evidência atual do serviço correto.

O editor também permite explorar o conteúdo em `/srv/portal/index.html`. O arquivo deve manter a identidade `app=nodo-homelab` para corresponder ao portal esperado. Isso é um marcador do serviço fictício, sem pretensão de atestar identidade de servidores reais.

Em Notas, clique em **Gravar notas** antes de recarregar. Edições ainda não enviadas ficam apenas na página. É possível criar outros homelabs sem apagar os anteriores e escolher qual carregar em Objetivos; isso é uma interface de saves experimentais do episódio, sem modelar ainda personagens ou a campanha completa.

### Comandos disponíveis

- `help` / `ajuda`, `pwd`, `ls`, `cat CAMINHO`, `ip addr`.
- `getent hosts portal.lab`, `host portal.lab`, `dig portal.lab`, `ping DESTINO`.
- `curl http://portal.lab` ou `curl http://192.168.10.20`.
- No servidor: `systemctl status|start|stop|restart portal`, `journalctl -u portal`.
- Para arquivos permitidos: `echo 'CONTEÚDO' > CAMINHO`, com uma linha literal entre aspas simples ou duplas.

`getent hosts` considera a resolução local de `/etc/hosts`. `host` e `dig` consultam o DNS anunciado pelo roteador, que continua apontando para o servidor durante o incidente. O problema é a sobrescrita local do computador; as ferramentas distinguem esses caminhos.

O interpretador é um subconjunto educativo. Não executa Bash, pipes, substituições, scripts ou programas do host. Comandos desconhecidos retornam orientação. O conteúdo HTML é mostrado como texto; não é executado no cliente.

## Regras e evidências

O motor puro fica em `game-nodo/packages/motor/src/`, sem React, DOM, Node, banco, rede ou relógio real. `criarMundo()` fornece o estado inicial; `aplicarAcao()` produz um novo snapshot sem alterar a entrada. Dados de máquinas, arquivos, serviço, mensagens e objetivos são visões desse estado.

A sequência é `implantacao → operacao → incidente → concluido`. O incidente só pode começar depois da implantação comprovada e depende de uma ação explícita; não há cronômetro ou evento aleatório. As dicas são graduais e não geram penalidade.

Cada alteração relevante avança uma geração do mundo. Uma consulta HTTP registra origem, endereço, status, identidade do conteúdo e geração. A comprovação exige:

- origem no computador;
- acesso ao nome `http://portal.lab`, aceitando barra final;
- resposta HTTP 200 do portal identificado pelo conteúdo;
- geração da evidência igual à geração atual.

IP direto, teste apenas pelo servidor, página de manutenção e evidência anterior a uma alteração não comprovam a recuperação. Notas, leituras e dicas não invalidam o mundo; configuração, conteúdo, resolução de nome e alterações do serviço invalidam. Alterar o ambiente depois de concluir reabre a fase de recuperação e exige novo teste/verificação. A conclusão atual fica no snapshot validado; ainda não há tabela de conquistas ou desbloqueio de capítulos.

## API e propriedade

O backend importa o motor e aplica cada ação ao último estado autorizado do usuário. O cliente envia intenção e revisão esperada, nunca um snapshot para conceder progresso. O envelope continua com `versaoFormato: 1` e `versaoConteudo: homelab-1`. A tabela `Save` e a migration existente foram reutilizadas; nenhuma migration nova foi necessária.

| Rota | Operação |
|---|---|
| `GET /api/homelab` | Lista os últimos 100 saves compatíveis do proprietário, somente metadados |
| `POST /api/homelab` com `{}` | Cria um mundo canônico, revisão 1 |
| `GET /api/homelab/:id` | Carrega o snapshot do proprietário e valida seu formato |
| `POST /api/homelab/:id/acoes` | Aplica `{ revisaoBase, acao }`, valida as regras e grava a próxima revisão atomicamente |

Exemplo de ação depois de entrar, usando a origem do cliente:

```js
await fetch(`/api/homelab/${id}/acoes`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    revisaoBase: 3,
    acao: { tipo: 'comando', maquina: 'pc', texto: 'curl http://portal.lab' }
  })
});
```

As ações aceitas são `comando`, `editar`, `servico`, `dns`, `notas`, `verificar`, `incidente` e `dica`, com campos e limites explícitos. Campos extras e tipos inválidos retornam 400. O limite geral da requisição continua 256 KiB. Sem sessão: 401; POST de outra origem: 403; ID ausente/de outro usuário: 404; revisão antiga: 409; snapshot armazenado incompatível: 422. As respostas privadas usam `Cache-Control: no-store`.

Uma transação lê o estado, aplica a ação, faz atualização condicionada pela revisão e lê o resultado sob o bloqueio da escrita confirmada. Duas ações concorrentes com a mesma base produzem um sucesso e um conflito. Leituras de ferramentas via comando também são ações persistidas, pois registram histórico e eventualmente evidência.

A API genérica `/api/saves` continua para rascunhos, mas não permite criar ou alterar a família reservada `homelab-`. A proteção também consulta a versão já armazenada: trocar o identificador para `rascunho-1` não permite sobrescrever o mundo protegido. GET genérico continua sujeito ao mesmo proprietário. Assim, um cliente não contorna a verificação publicando um snapshot com `etapa: concluido`.

## Cliente, cópias e conflitos

O cliente abre o homelab remoto mais recente da conta e mantém a seleção de máquina entre ferramentas. Cada ação tem confirmação da API; a interface sinaliza processamento. O terminal mantém entrada/ações acessíveis e rola seu histórico interno para o retorno mais recente. Ainda não há execução otimista ou jogo offline: esta primeira versão prioriza a confirmação do motor no servidor.

Dexie **4.4.6**, fixado no lockfile, usa IndexedDB `game-nodo-homelab` com duas tabelas:

- `confirmados`: último snapshot confirmado por usuário/save; uma revisão antiga de outra aba não rebaixa a cópia local.
- `rascunhos`: snapshot anterior, ação enviada e data, com UUID próprio por tentativa. Abas distintas não sobrescrevem suas intenções.

Antes de enviar uma ação, o cliente grava esse rascunho. Se o armazenamento não permitir essa operação, a ação não é enviada. Após confirmação, atualiza a cópia e remove apenas seu rascunho. Falha na confirmação e conflito mantêm a intenção; o cliente bloqueia novas ações até carregar explicitamente a versão do servidor. Há timeout de 15 segundos: uma resposta perdida pode significar que a gravação já aconteceu.

**Carregar versão do servidor** não reaplica ações nem apaga rascunhos. Em Objetivos, o jogador pode consultar a intenção, baixar o rascunho completo ou descartá-lo. Após revisar a versão atual, uma ação pode ser refeita manualmente pelas ferramentas. Não há mesclagem automática ou botão que sobrescreva o mundo remoto com o snapshot antigo. Como o cliente não aplica a ação antes da confirmação, a divergência preservada é a base anterior mais a intenção, e não um segundo mundo já executado localmente.

Na falta de acesso à API, uma cópia disponível pode ser exibida para consulta. Isso foi conferido com a API do episódio bloqueada e o cliente/autenticação ainda disponíveis. Não comprova reabertura totalmente offline: não há cache de assets, service worker ou PWA nesta etapa. Sessão, cookies, durabilidade no Android e retomada entre plataformas precisam da validação do item 12.6.

As tabelas locais são separadas por conta no fluxo da aplicação e não são exibidas ao trocar de usuário. Logout limpa o estado visível, mas não apaga as cópias/rascunhos do IndexedDB; eles ficam para a próxima entrada da mesma conta. Isso não equivale a criptografia de dados locais contra quem controla o perfil do navegador. Nenhuma senha ou cookie foi colocado no IndexedDB pela aplicação.

## Verificações executadas

Ambiente: Node v24.19.0, npm 11.9.0, PostgreSQL 17.9 local, API real e Chromium headless.

| Verificação | Resultado |
|---|---|
| `cd game-nodo && npm run type-check` | Aprovado nos quatro workspaces, incluindo tipos dos testes da API |
| `npm ci --prefer-offline` em cópia limpa sem `.env`/gerados | Aprovado; lockfile instalado e pasta temporária removida |
| `npm ls --all` e links locais da documentação | Aprovados |
| `git diff --check` | Aprovado |
| `npm test` | **30 testes passaram**, sem ignorados: 11 do motor e 19 de integração da API |
| `npm run build` | Pacotes, API e cliente compilados; validação final: 92 módulos web, JS 386,71 kB / gzip 124,97 kB |
| Episódio pela interface com API real | Gravar configuração, iniciar serviço, testar, verificar, iniciar incidente, recusar HTTP 200 errado, corrigir a resolução local, exigir reteste e concluir |
| Retomada | Recarregamento retomou o mesmo mundo, revisão e notas confirmadas |
| Conflito | Ação externa simulando outra aba confirmou revisão nova; a interface recebeu conflito, preservou rascunho e não alterou a versão vencedora |
| Falha de rede | Bloqueio da requisição no Chromium preservou intenção; reconectar/carregar não a reaplicou |
| Cópia local | API do episódio indisponível após reload: cópia exibida para consulta, ações desabilitadas |
| Duas contas | Segunda conta não viu o mundo nem os rascunhos anteriores, recebeu 404 no ID alheio e iniciou um mundo independente |
| Layout | Oito aplicativos sem transbordamento horizontal de página/conteúdo, navegação inferior visível em 1366 × 900 e 390 × 844 |
| Precisão da resolução | `getent hosts` mostra a sobrescrita local, enquanto `host` consulta o DNS do roteador e mantém o destino correto |
| Toque e terminal | Toque emulado abriu Arquivos do mundo ativo; entrada do terminal permaneceu visível com histórico crescente |
| JavaScript | Nenhuma exceção não tratada no percurso aprovado |

Os testes versionados estão em `packages/motor/test/homelab.test.mjs` e `apps/api/test/persistencia.test.ts`. Exercitam equivalência de ações visuais/comandos, evidência antiga, manutenção no roteador/servidor, conteúdo trocado, IP direto, máquina errada, determinismo, entrada imutável, histórico limitado, autorização, criação canônica, tentativas de forjar progresso, formato incompatível e concorrência. A suíte da API cria/remove um banco temporário próprio, sem truncar o desenvolvimento.

A conferência pontual de UI foi executada por `node /tmp/game-nodo-homelab-browser.mjs`, com resultados em `/tmp/game-nodo-homelab-browser.json`; não é uma suíte versionada de Playwright. Os bloqueios de rede usam o Chromium; os caminhos normais de conta/save utilizam autenticação e PostgreSQL reais. As contas sintéticas foram removidas após a conferência, junto com seus saves.

Capturas persistidas:

- [Incidente: HTTP 200 do destino errado e entrada do terminal — desktop](homelab-assets/incidente-terminal-desktop.png).
- [Objetivos concluídos — desktop](homelab-assets/conclusao-desktop.png).
- [Objetivos concluídos — celular](homelab-assets/conclusao-mobile.png).
- [Conflito preservado — desktop](homelab-assets/conflito-desktop.png).
- [Workspace conectado ao mundo — celular](homelab-assets/workspace-mobile.png).

## Continuidade

O item 12.5 está implementado e verificado no navegador no recorte acima. O próximo ponto é **12.6: validar retomada e plataformas**, especialmente aparelho físico, teclado virtual real, cliente Android inicial, origem/cookies do Capacitor e durabilidade do armazenamento. Não houve build ou teste Android nesta etapa. Outro dispositivo físico, leitor de tela, desempenho sob latência e limites de carga também não foram conferidos.

Não foram implementados deploy completo em VM/Caddy, recuperação/verificação de e-mail, jogo offline, campanha narrativa completa ou capítulos seguintes. A implantação continua local; o Compose contém somente o PostgreSQL. O código anterior em `jogos/` permaneceu como referência e não foi alterado nesta etapa.

As entregas 12.2–12.5 continuam locais, sem novo commit/push. O último commit enviado segue sendo `4f86453`, da limpeza e do inventário.
