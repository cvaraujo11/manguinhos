# Manguinhos — Qualidade de vida dos jogadores e acabamento da demo

**Registro de 13/12/2026.** As seções 1 a 4 apresentam propostas. A seção 5 registra o estado do trabalho no momento da análise.

Depois de analisar o código, executar o jogo e testar a build na AWS, considero que o Manguinhos já possui uma base de simulação bastante interessante. **O próximo salto de qualidade está na experiência do jogador.**

Hoje, o jogo exige que o jogador aprenda simultaneamente a jogar, a utilizar o sistema operacional fictício e a resolver problemas de infraestrutura. Podemos reduzir bastante essa sobrecarga.

## 1. Prioridades de desenvolvimento

Minha avaliação de impacto e esforço é qualitativa, baseada no estado atual do projeto.

| Prioridade | Melhoria | Impacto | Esforço |
|---|---|---|---|
| 1 | Orientação contextual e objetivos | ⭐⭐⭐⭐⭐ | Médio |
| 2 | MouriscoOS e experiência no computador | ⭐⭐⭐⭐⭐ | Alto |
| 3 | Interações com o ambiente 3D | ⭐⭐⭐⭐⭐ | Médio |
| 4 | Balanceamento do tempo e reputação | ⭐⭐⭐⭐⭐ | Baixo |
| 5 | Acessibilidade e legibilidade | ⭐⭐⭐⭐⭐ | Médio |
| 6 | Assistente Cobra contextual | ⭐⭐⭐⭐⭐ | Médio |
| 7 | Salvamento e recuperação de progresso | ⭐⭐⭐⭐ | Médio |
| 8 | Feedback audiovisual | ⭐⭐⭐⭐ | Médio |
| 9 | Ambientação e vida no bairro | ⭐⭐⭐⭐ | Alto |
| 10 | Personalização e progressão | ⭐⭐⭐⭐ | Alto |

## 2. Onde eu investiria primeiro

### 🧭 Orientação contextual

O jogador precisa conseguir responder, a qualquer momento, a três perguntas.

- O que estou fazendo?
- Onde preciso ir?
- Como sei que terminei?

Implementaria um sistema de acompanhamento de chamados, com objetivo fixado na interface e etapas que se atualizam conforme as ações do jogador.

Um chamado fixado poderia aparecer assim.

```text
GRÁFICA RÁPIDA DE MANGUINHOS
A impressora sumiu

✓ Conversar com a proprietária
✓ Identificar o computador afetado
● Investigar a fila de impressão
○ Comprovar o funcionamento

Prazo restante  2h35
[C] Detalhes    [H] Pedir orientação
```

A orientação deve preservar a descoberta da solução técnica.

### 🖥️ MouriscoOS

Considero o computador o principal equipamento do jogo. Ele merece um nível de acabamento comparável ao de um produto real.

Trabalharia nos seguintes pontos.

- Gerenciamento consistente de janelas.
- Minimizar, maximizar, redimensionar e organizar janelas.
- Alternância entre aplicativos por teclado.
- Histórico e autocompletar no terminal.
- Copiar e colar entre aplicativos simulados.
- Gerenciador de arquivos mais intuitivo.
- Escala independente da interface.
- Central de notificações.
- Pesquisa de aplicativos e arquivos.
- Persistência da organização da área de trabalho.

O objetivo é tornar prazeroso permanecer trabalhando no computador durante vários minutos.

### 🛠️ Interações físicas

O jogador precisa identificar facilmente quais objetos são interativos.

Proponho os seguintes ajustes.

- Contorno discreto ao mirar em objetos utilizáveis.
- Identificação contextual do equipamento.
- Aproximação suave da câmera.
- Inspeção detalhada de equipamentos.
- LEDs que representem o estado da simulação.
- Feedback visual e sonoro ao conectar ou desconectar cabos.
- Maior tolerância na seleção de objetos pequenos.

Isso fortaleceria uma das características mais interessantes do Manguinhos, a relação entre o mundo físico e o digital.

### ⏳ Tempo e reputação

Este é um problema concreto que identifiquei durante os testes.

Ao avançar o sábado das 8h às 18h, a reputação caiu de **50% para 10%**, inclusive por chamados que o jogador nunca assumiu.

O código considera chamados abertos e assumidos como pendentes para fins de penalização.

Eu mudaria essas regras.

| Situação | Comportamento proposto |
|---|---|
| Chamado recebido e ignorado | Sem penalidade |
| Chamado recusado | Sem penalidade |
| Chamado assumido e abandonado | Perda de reputação |
| Chamado resolvido | Ganho de reputação e experiência |
| Leitura de tutorial | Relógio pausado |
| Primeira leitura de uma instrução | Relógio pausado |
| Diagnóstico em andamento | Tempo configurável |
| Espera voluntária | Prévia das consequências |

Também ofereceria três modos de ritmo de jogo. **Aprendizado, Equilibrado e Simulação.**

### 🐍 Cobra como mentora

A Cobra tem potencial para ser um dos grandes diferenciais do jogo.

Eu desenvolveria uma assistência progressiva em quatro níveis.

| Nível | Exemplo |
|---|---|
| Orientação | “Vamos descobrir se o problema está no computador ou na impressora?” |
| Conceito | “Uma impressora acessível pela rede ainda pode ter problemas na fila de impressão.” |
| Investigação | “Abra o gerenciador de impressão e confira os trabalhos pendentes.” |
| Resolução guiada | Acompanhamento da tarefa passo a passo. |

A Cobra deveria considerar as tentativas anteriores, os erros cometidos e o estado atual da simulação. Isso pode funcionar inteiramente offline, aproveitando o motor determinístico existente.

### 👁️ Acessibilidade

Para um jogo com grande volume de leitura, considero indispensáveis os seguintes recursos.

- Escala de interface de 75% a 200%.
- Ajuste específico da fonte do terminal.
- Remapeamento de teclas.
- Controle de campo de visão.
- Redução de movimentos de câmera.
- Modo de alto contraste.
- Indicações que não dependam exclusivamente de cores.
- Configurações gráficas para computadores modestos.

## 3. O que daria mais personalidade ao jogo

Depois dessas melhorias funcionais, investiria na sensação de estar vivendo em Manguinhos.

- Sons de vizinhança que mudam durante o dia.
- Conversas familiares ocasionais pelo celular.
- Mudanças de iluminação entre manhã, tarde e noite.
- Moradores realizando atividades cotidianas.
- Comentários de clientes sobre serviços anteriores.
- Objetos pessoais e pequenas histórias ambientais.
- Evolução visual do quarto conforme a carreira progride.

Quero que resolver um chamado tenha consequências perceptíveis no bairro. Uma gráfica que volta a funcionar, uma professora que consegue apresentar sua aula ou uma oficina do telecentro que finalmente acontece.

## 4. Minha proposta para a próxima versão

Eu organizaria o desenvolvimento em três ciclos.

| Ciclo | Escopo | Resultado esperado |
|---|---|---|
| **M5.1 — Jogabilidade** | Objetivos, interação, tempo, reputação, salvamento e acessibilidade | Jogador consegue avançar sozinho |
| **M5.2 — Experiência digital** | MouriscoOS, celular, Cobra e feedback das tarefas | Trabalhar no computador se torna satisfatório |
| **M5.3 — Imersão** | Iluminação, áudio, ambientação, animações e consequências narrativas | O bairro ganha identidade e vida |

**Começaria pelo M5.1.** Evitaria expandir a campanha ou adicionar novos ambientes até consolidarmos a experiência nos locais existentes.

---

## 5. Estado atual do trabalho na AWS

A VM está ligada e permanecerá assim até sua ordem expressa. Cancelei o desligamento automático.

| Item | Estado |
|---|---|
| Instância | `i-0898dfd1394f55478` |
| Região | `us-east-1` |
| Tipo | `c6i.xlarge` |
| Recursos | 4 vCPUs, 8 GB RAM, 45 GB SSD |
| Godot | 4.7.2 .NET |
| Repositório | Clonado e atualizado |
| Branch | `demo/tres-dias` |
| Commit | `fe74744` |
| Testes | **175/175 aprovados** |
| Build Linux | Exportada e executada |
| Build Windows | Exportada |
| Integridade dos arquivos | Verificada |

Já implementei uma primeira rodada de melhorias na orientação da jornada, espera voluntária, previsão de vencimentos, salvamento e encerramento da demo.

As builds estão disponíveis localmente em `builds/` e na VM. O Windows ainda precisa de validação nativa. O teste Linux utilizou renderização por software e apresentou avisos de liberação de recursos ao fechar, que precisam de investigação. Nenhuma build foi publicada e o commit ainda não foi enviado ao GitHub.

**Minha visão para o Manguinhos é que alguém sem qualquer experiência em infraestrutura consiga se divertir aprendendo, enquanto um profissional de TI reconheça e valorize a profundidade da simulação.** Essa combinação deve orientar o acabamento da demo.
