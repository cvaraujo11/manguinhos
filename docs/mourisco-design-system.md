# MouriscoOS — Design System

**Guia prescritivo de UI/UX para Godot 4 .NET (`game/`) · v1.1**

Este documento define as regras visuais e estruturais do **MouriscoOS** para eliminar o aspecto de "formulário técnico" e aproximar o sistema simulado de um desktop Linux moderno (inspirado em GNOME/Adwaita com identidade brasileira do Castelo Mourisco). Deve ser consultado antes de criar ou refatorar qualquer cena, tema ou controle da interface.

O [plano da M5.2](QOL/M5.2.md) organiza a migração na M5.2.3.1 e define os critérios de aceite das entregas seguintes. Este guia rege as superfícies do MouriscoOS. O HUD e o celular têm composição própria. Para a Cobra e os diagnósticos, aplique as regras da superfície em que aparecem.

---

## 1. Separação de Camadas (Jogo vs. SO)

O jogador deve sentir que está operando um computador real dentro do mundo do jogo, não uma tela de tutorial.

| Camada | O que pertence aqui | Onde vive |
| --- | --- | --- |
| **Camada Jogo (HUD / Cena)** | Objetivo atual da etapa, botão `Levantar (Esc)`, relógio/dia da campanha, inventário, celular/atalhos externos, moldura do monitor | Fora da área do MouriscoOS (overlay discreto da cena ou moldura física do monitor) |
| **Camada MouriscoOS (Diegética)** | Painel superior do sistema, área de trabalho, janelas, dock, notificações do SO, aplicativos simulados | Exclusivamente dentro da viewport do desktop |

**Regras obrigatórias:**

* **Proibido** exibir faixas de missão/etapa (`Etapa: Implantação...`) ou banners de estação (`Estação: Computador · Homelab...`) dentro do desktop do MouriscoOS.
* **Proibido** exibir `Levantar (Esc)` como item da barra do sistema operacional; ele pertence ao HUD externo do jogo.
* Informações da estação atual (nome da máquina, conta e status de rede) vivem no **popover de sistema** (canto direito da barra superior) e na **pílula de alvo** das janelas — nunca em barras permanentes empilhadas.

---

## 2. Tokens de Cor e Superfícies

A hierarquia visual do MouriscoOS é construída por **contraste entre superfícies** e **elevação**, não por bordas coloridas em volta de cada painel.

### Superfícies neutras

| Token | Tema Escuro | Tema Claro | Uso |
| --- | --- | --- | --- |
| `surface.desktop_scrim` | `#121110CC` | `#F4EDE4CC` | Fundo translúcido de painéis flutuantes (dock, busca, menus) |
| `surface.window` | `#1E1D1C` | `#FAF8F5` | Fundo principal de janelas e área de conteúdo |
| `surface.sidebar` | `#252322` | `#F0ECE6` | Barras laterais (Arquivos, Configurações), header bar inativa |
| `surface.elevated` | `#2C2A28` | `#FFFFFF` | Cards, menus contextuais, popovers, header bar ativa, inputs |
| `surface.terminal` | `#151516` | `#18191B` | Área de saída do terminal (sempre escura nos dois temas para leitura) |
| `border.subtle` | `#FFFFFF14` | `#1C191718` | Divisórias finas de `1px` entre sidebar e conteúdo ou contorno externo de janela |
| `border.focus` | `#E07A5F` | `#B6482A` | Anel de foco de teclado (`2px`) |

### Semântica e identidade Manguinhos

| Token | Tema Escuro | Tema Claro | Uso |
| --- | --- | --- | --- |
| `accent.primary` | `#D96B4B` | `#B6482A` | Terracota Mourisco — CTA principal, aba/item selecionado, foco |
| `accent.primary_soft` | `#D96B4B26` | `#B6482A1F` | Fundo de item selecionado em listas e árvores |
| `accent.secondary` | `#4E9A84` | `#2F6F5E` | Verde azulejo — links secundários, estado conectado |
| `text.primary` | `#F3EFEA` | `#1F1C1A` | Títulos, texto principal, rótulos ativos (WCAG >= 7:1) |
| `text.secondary` | `#B6AEA6` | `#57504A` | Metadados, subtítulos, placeholders (WCAG >= 4.5:1) |
| `text.disabled` | `#7A736C` | `#9A928A` | Ações indisponíveis |
| `status.ok` | `#57B887` | `#247A4F` | Serviço online, evidência válida |
| `status.warn` | `#E5A93C` | `#A66A00` | Alerta operacional, ação indisponível |
| `status.error` | `#E0635A` | `#B8322A` | Falha de serviço, erro de comando |

### Texto sobre a superfície do terminal

A saída e o prompt mantêm fundo escuro nos dois temas. Use estes tokens locais em ambos, inclusive ao trocar o tema com a sessão aberta. A barra da janela e os menus seguem o tema geral.

| Token | Valor | Uso |
| --- | --- | --- |
| `terminal.command` | `#F3EFEA` | Comando e cursor |
| `terminal.output` | `#B6AEA6` | Saída comum |
| `terminal.prompt` | `#81C6B4` | Usuário, máquina e caminho |
| `terminal.ok` | `#57B887` | Sucesso com prefixo `[OK]` |
| `terminal.warn` | `#E5A93C` | Alerta com prefixo `[AVISO]` |
| `terminal.error` | `#F1847C` | Falha com prefixo `[ERRO]` |

Mantenha contraste mínimo de 4,5:1 para cada texto sobre os dois fundos de `surface.terminal`.

---

## 3. Espaçamento, Raios e Elevação

Usar múltiplos de `4px` lógicos em toda a interface (sempre escalados pela transformação do MouriscoOS, nunca alterando `Window.ContentScaleFactor`).

| Token | Valor | Uso |
| --- | --- | --- |
| `space.xs` | `4px` | Distância entre ícone e rótulo interno, badges |
| `space.sm` | `8px` | Margem entre botões irmãos, padding de inputs |
| `space.md` | `12px` | Padding interno de cards, menus e header bars |
| `space.lg` | `16px` | Padding principal de conteúdo dentro das janelas |
| `space.xl` | `24px` | Separação entre seções em páginas do navegador e configurações |
| `radius.sm` | `6px` | Botões, inputs, itens de lista e menu |
| `radius.md` | `10px` | Cards, menus contextuais, toasts, pílulas |
| `radius.lg` | `12px` | Janelas do MouriscoOS |
| `radius.pill` | `999px` | Dock, pílulas de status e botões circulares de janela |

**Regra de elevação (`StyleBoxFlat`):**

* Janela **ativa**: borda `1px` em `border.subtle`, sombra suave (`shadow_size = 18`, `shadow_offset = (0, 6)`, cor `#00000048`).
* Janela **inativa**: borda `1px` em `border.subtle`, sombra reduzida (`shadow_size = 6`, `#00000024`), header bar em `surface.sidebar` e título em `text.secondary`.
* **Nunca** aplicar borda colorida (`accent.primary`) em volta de toda a janela ou de painéis internos (árvore de arquivos, editor, terminal).

### Escala e área visível

Preserve a escala independente por computador e a base lógica mínima de 960 × 540. Em 1024 × 600 a 150%, essa base ocupa 1440 × 810 pixels físicos. Mantenha a rolagem da área de trabalho nos dois eixos necessários, sem reduzir a escala escolhida. Ao navegar por teclado, revele o controle focado. Teste o acesso à barra, ao dock e às bordas das janelas após rolar.

Posicione menus, popovers e notificações nos limites da parte **visível** do desktop, considerando escala e deslocamento da rolagem. Reposicione ou limite a altura com rolagem interna quando necessário. Preserve a conversão das coordenadas de clique, arraste e encaixe.

---

## 4. Tipografia e Acessibilidade

* **UI (Sans):** Inter, Noto Sans ou Cantarell (regular `400`, medium `500`, semibold `600`).
* **Terminal / Código (Mono):** JetBrains Mono ou Fira Code.

| Estilo | Tamanho lógico | Peso | Uso |
| --- | --- | --- | --- |
| `type.page_title` | `22px` | `600` | Títulos principais em páginas do navegador e seções de Configurações |
| `type.section` | `15px` | `600` | Subtítulos de seções e cards |
| `type.window_title` | `13px` | `600` | Título da barra da janela |
| `type.body` | `13px` | `400` | Texto padrão de interface, menus, listas |
| `type.mono` | `13px` | `400` | Terminal, editor de arquivos, caminhos e IPs |
| `type.caption` | `11px` | `500` | Metadados discretos (linha/coluna, horário, badges) |

**Acessibilidade sem depender apenas de cor:**

* Foco de teclado sempre visível com anel `2px` em `border.focus`.
* Estado de janela ativa vs. inativa diferenciado por contraste de header, peso/opacidade do título e profundidade de sombra (sem bolinha `●`/`○` solta na esquerda da barra de título).
* Itens indisponíveis exibem texto em `text.disabled` e ícone/dica de motivo no hover ou menu.
* Redução de movimento desativa animações de abertura/encaixe de janela.

---

## 5. Anatomia do Desktop

### Barra superior (única)

* **Altura fixa:** `32px` lógicos. Deve ser a **única** barra permanente no topo do desktop.
* **Esquerda:** `Atividades` + ícone discreto de pesquisa (`Ctrl+K`).
* **Centro:** Dia e hora simulados (`Sáb 1 · 08:00`) — clicável para abrir notificações/agenda.
* **Direita:** Bloco compacto de status clicável (ícone de rede + estação abreviada, som, tema claro/escuro, energia/sessão). Clicar abre o popover com detalhes completos da estação, conta e rede.

### Área de trabalho e ícones

* **Sem fundo opaco permanente:** atalhos no desktop exibem apenas o ícone (`36px`) e o rótulo abaixo com sombra leve de leitura (`shadow_offset = (0, 1)`).
* O fundo retangular (`radius.md`, `surface.desktop_scrim`) aparece **apenas** em *hover*, foco de teclado ou seleção.
* Célula de grade padronizada (`88 × 88px`), mantendo margem segura de `16px` da barra superior e do dock.

### Dock

* Contêiner flutuante em formato `radius.pill` (ou `16px`) com fundo translúcido (`surface.desktop_scrim`), borda `1px` em `border.subtle` e margem inferior de `10px`.
* **Máximo de 5 a 6 aplicativos fixados por padrão** (Terminal, Arquivos, Navegador, Mensagens/Papo, Correio, Configurações). Aplicativos ocasionais ficam em `Atividades` e aparecem no dock apenas quando abertos.
* **Regra de iconografia única:** cada aplicativo tem um glifo exclusivo e reconhecível em `24px` (nunca reutilizar o mesmo ícone de rede para Navegador e Diagnóstico/Rede).
* **Indicador de estado abaixo do ícone:**
  * **Ativo:** pílula horizontal de `14 × 3px` em `accent.primary`.
  * **Aberto em segundo plano:** ponto de `4 × 4px` em `text.primary`.
  * **Minimizado:** traço fino de `8 × 2px` em `text.secondary` com opacidade reduzida no ícone do app.
  * **Fechado:** sem indicador.

### Toasts e alertas do SO

* Ancorados no **canto superior direito**, `12px` abaixo da barra superior (nunca centralizados sobre o topo).
* Fundo `surface.elevated`, borda `1px` em `border.subtle`, barra lateral esquerda de `3px` na cor semântica (`status.warn`, `status.error`, `status.ok`). Sem contorno amarelo/vermelho em volta do card inteiro.

---

## 6. Anatomia das Janelas (Header Bar Integrada)

Cada janela segue o padrão **Header Bar única de `40px`**:

* **Esquerda:** controles contextuais do próprio app (ex.: botão `+` de nova aba no Terminal, voltar/avançar no Arquivos/Navegador).
* **Centro:** título do app ou pílula compacta de alvo (`Computador · 192.168.10.10 ▾`) quando o app suporta múltiplos computadores.
* **Direita:** botões circulares de janela (`26 × 26px`, espaçamento `6px`) — minimizar, maximizar/restaurar e fechar.

**Orçamento de cromo:**

* O cabeçalho completo da janela (header bar + eventual barra de abas/endereço) não pode ultrapassar **`76px`** de altura lógica.
* Reserve pelo menos **80% da altura interna** para conteúdo útil. Meça em pixels lógicos, sem sombra nem borda externa. Desconte da altura interna todas as faixas fixas superiores e inferiores, incluindo abas, endereço e rodapé. Use a coluna principal quando houver barra lateral.
* O total dessas faixas deve caber em 20% da altura interna. Com 72px de barras, são necessários 360px internos. Com 74px, são necessários 370px. O limite de 76px para o cabeçalho continua valendo em janelas altas.
* **Modo compacto** — quando as faixas excederem 20%, mantenha o cabeçalho de 40px, integre nele o documento ou alvo ativo, recolha abas e ações em um seletor acessível por teclado e abra o endereço sob demanda. Recolha a lateral se faltar largura. Preserve o acesso às ações e o estado ao restaurar a janela. Com apenas 40px fixos, respeite o mínimo de 200px internos. Verifique a transição também em encaixe e lado a lado.

---

## 7. Padrões por Aplicativo

### Terminal (`M5.2.3`)

* Seletor de estação integrado como pílula compacta na header bar; botão `+` no cabeçalho e faixa de abas de `30px` a partir de duas sessões, respeitando o modo compacto. Identifique o alvo remoto com texto curto na pílula e na aba, sem faixa adicional.
* Fundo `surface.terminal`, padding interno `12px`, sem caixa de input destacada com borda azul grossa: o prompt (`usuario@computador:~$ `) e o cursor ficam integrados visualmente ao fluxo do terminal (ou em barra inferior discreta sem borda de formulário).
* Comandos digitados em peso `600` (ou prefixo destacado) e saídas em peso `400` com cor secundária suave; erros marcados com prefixo textual e `terminal.error`.

### Arquivos e Editor (`M5.2.4`)

* Layout em duas colunas separadas por uma divisória de `1px` (`border.subtle`), **sem bordas ao redor das caixas**:
  * **Esquerda (`200px`–`240px`, `surface.sidebar`):** árvore/locais de navegação com padding `8px` e seleção em `accent.primary_soft`.
  * **Direita (`surface.window`):** barra de caminho/abas fina (`32px`) + área de lista ou editor de código.
* Ações do editor (`Salvar`, indicador `Modificado`) na própria barra de abas/cabeçalho do documento, evitando barra inferior pesada com múltiplos botões soltos.

### Navegador e Sites do Bairro

* Integre as abas de `32px` ao espaço central do cabeçalho de `40px`, com **favicon único por site**. Preserve os controles de janela e uma região de arraste. A barra de endereço de `34px` reúne voltar, avançar, recarregar e Downloads. O conjunto ocupa `74px`. Em modo compacto, use o seletor e o endereço sob demanda da seção 6.
* **Páginas internas são conteúdo editorial, não formulários:** cada portal (Colégio Imperial, Gráfica, Documentação Local, Página de Downloads) usa um kit reutilizável de componentes:
  * Cabeçalho de marca com logo/cor própria do site;
  * Tipografia grande (`type.page_title`) com largura máxima legível (`720px`–`900px` centralizado) e respiro (`space.xl`);
  * Cards limpos em `surface.elevated` para arquivos baixados, serviços ou tutoriais, com CTA único e claro (ex.: `Mostrar na pasta`, `Baixar`, `Abrir`).

### Configurações

* Layout padrão sidebar (`200px`, `surface.sidebar`) + painel de conteúdo (`surface.window`) com grupos em cards (`surface.elevated`, `radius.md`), evitando listas infinitas sem agrupamento.

---

## 8. Regras de Subtração (Anti-Padrões de LLM)

Ao implementar ou revisar telas com o Codex, aplicar rigorosamente esta tabela:

| Nunca faça | Faça no lugar |
| --- | --- |
| Empilhar 2 ou 3 barras no topo da tela | Manter **1 única barra superior (`32px`)** no MouriscoOS |
| Escrever frases explicativas dentro do app (`Alvo local · Computador · arquivos e comandos desta estação`) | Usar pílula curta (`Computador · 192.168.10.10 ▾`) e tooltip se necessário |
| Colocar borda colorida em volta de janelas, árvores e editores ("caixa dentro de caixa") | Separar áreas por `surface.sidebar` vs. `surface.window` + divisória `1px` em `border.subtle` |
| Colocar ícones do desktop dentro de blocos quadrados opacos | Ícone + texto limpo sobre o papel de parede; fundo só no hover/seleção |
| Reutilizar o mesmo glifo para dois apps diferentes no dock | Garantir 1 glifo distinto por entrada em `CatalogoAplicativos` |
| Usar placeholder longo de instrução (`Digite um comando (help para ajuda) e tecle Enter`) | Mostrar banner curto de boas-vindas na primeira linha do terminal e prompt limpo |
| Centralizar toasts sobre barras de navegação | Ancorar toasts no canto superior direito com margem de `12px` abaixo da top bar |
| Deixar texto sem acentuação (`Implantacao`) | Revisar toda string visível em PT-BR correto antes de validar |

---

## 9. Checklist de Auditoria Visual (Capturas da VM)

Para concluir cada etapa da M5.2, execute `~/bin/validar-manguinhos` na [VM](DESENVOLVIMENTO_VM.md) e inspecione as capturas dos fluxos afetados. Para o MouriscoOS, use a matriz abaixo. Registre no plano os caminhos das capturas e as medidas das janelas. Se a suíte não gerar algum cenário, capture-o manualmente na VM.

| Resolução | Escala do MouriscoOS | Temas obrigatórios |
| --- | --- | --- |
| 1024 × 600 | 150% | Claro e escuro |
| 1920 × 1080 | 80% | Claro e escuro |
| 1920 × 1080 | 100% | Claro e escuro |

Mantenha os testes existentes a 125% como cobertura complementar. Em alterações do HUD ou celular, capture a superfície afetada nas duas resoluções, sem aplicar a escala do MouriscoOS. Para mudanças sem efeito visual, registre a justificativa e os testes funcionais correspondentes.

- [ ] Existe apenas **uma** barra superior (`32px`) dentro do MouriscoOS.
- [ ] Nenhum toast, menu contextual ou popover cobre texto da barra superior ou sai da viewport.
- [ ] Cada janela reserva **80% ou mais** da altura interna ao conteúdo e respeita o teto de 76px de cabeçalho, inclusive em modo compacto.
- [ ] Não há "caixa dentro de caixa" com bordas grossas ou coloridas em painéis internos.
- [ ] Nenhum ícone está duplicado no dock e todos os estados (ativo, aberto, minimizado) são legíveis.
- [ ] Ícones da área de trabalho não têm fundo opaco quando não selecionados.
- [ ] Todas as strings visíveis estão em português correto, curtas e sem tom de debug.
- [ ] Temas claro e escuro mantêm contraste legível e distinção clara de janela ativa sem depender só de cor.
- [ ] O foco permanece visível ao navegar por teclado, inclusive após rolagem, encaixe e restauração.
- [ ] O HUD permanece fora do desktop e a escala do MouriscoOS não altera a interface do jogo.
