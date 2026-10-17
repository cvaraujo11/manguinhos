# Manguinhos e o Marco Legal dos Jogos Eletrônicos

**Registro:** 17/10/2026. Cruza a Lei nº 14.852/2024 (Marco Legal da Indústria de Jogos Eletrônicos) e o relatório sobre ela, trazido pelo Claudio, com [LORE.md](LORE.md), [ESCOPO.md](ESCOPO.md), [NAHM.md](../NAHM.md) e [roadmap.md](../roadmap.md).

Como no resto da documentação, cada item é **decisão** (dita pelo usuário), **proposta** (sugestão a validar) ou **aberto**. Tudo aqui é **proposta**, salvo onde indicado.

**Fontes:** [texto da lei no Planalto](https://www.planalto.gov.br/ccivil_03/_ato2023-2026/2024/lei/l14852.htm). O Decreto nº 13.138, de 14/10/2026, que regulamenta a lei (Game Brasil, rede nacional, atribuições da Ancine e do INPI), entrou aqui só pelo relatório e ainda precisa ser conferido no texto oficial.

Este documento não é parecer jurídico. Forma jurídica, MEI e registro de marca devem ser confirmados com contador ou advogado.

## 1. Enquadramento

| Ponto da lei | Situação no projeto | Leitura |
|---|---|---|
| Jogo de PC distribuído por download é jogo eletrônico | PC, venda e Steam/itch.io são **decisões** (ESCOPO §1, LORE §1, roadmap §2) | Coberto. Desenvolver e vender não exige autorização prévia do Estado. |
| Apostas, prêmios e jogos de resultado aleatório estão excluídos | O ciclo é chamado → diagnóstico → evidência, sem sorte | Fora das exclusões. **Proposta:** decidir que o jogo não terá loot box nem prêmio aleatório pago, o que mantém o acesso ao fomento. |
| A classificação indicativa continua obrigatória | Não estava no M6 | Entra no M6 (roadmap). Conferir como Steam e itch.io tratam a ClassInd para o Brasil; se não tratarem, usar a autoclassificação no portal da ClassInd. |
| A classificação considera os riscos de microtransações | Single-player com venda única | Favorável. **Proposta:** decidir "sem microtransações". |

## 2. Crianças e adolescentes

- As obrigações de denúncia, moderação, supervisão parental e desligamento de interações valem para jogos com chat, áudio, vídeo ou troca de conteúdo entre pessoas. Papo e Cobra são personagens do jogo, então hoje elas não se aplicam. Passam a valer se entrar recurso online (Workshop, troca de saves, ranking).
- Se o Cobra passar a usar IA generativa com texto livre, em vez de falas roteirizadas, a classificação e a análise de risco precisam ser refeitas.
- A lei pede acessibilidade para crianças e adolescentes com deficiência. **Proposta para o M5:** tamanho do texto no monitor, alto contraste no MouriscoOS, remapeamento de teclas e legendas.

## 3. Educação e treinamento

A lei admite jogos em escolas (alinhados à BNCC), em cursos técnicos e superiores e em treinamento por simulação. Para treinamento, o relatório cita fidelidade da simulação, desenho instrucional e avaliação de desempenho. O projeto já tem essa base:

| Critério | O que o projeto já tem |
|---|---|
| Fidelidade da simulação | O MouriscoOS simula o Fedora (`dnf`, `systemctl`, `journalctl`, SELinux) |
| Avaliação | O motor recusa falso sucesso e evidência antiga |
| Desenho instrucional | Dicas graduais e conferência de evidência pelo Cobra |

**Aberto:** uma versão ou licença para escolas técnicas, institutos federais e cursos de redes, com os episódios ligados a objetivos de aprendizagem. Não é trabalho para a demo.

## 4. Fomento

- **Quem pode receber:** empresário individual, ME, EPP, cooperativa ou MEI com receita bruta de até R$ 16 milhões, desde que use modelo de negócio inovador ou esteja no Inova Simples. A elegibilidade não garante dinheiro: o acesso depende de edital, orçamento e regras de cada mecanismo.
- **MEI:** a lei só admite "quando juridicamente cabível". Desenvolvimento de software costuma não estar entre as atividades permitidas ao MEI. Confirmar com contador.
- **Caminhos:** Lei Rouanet (produção de jogos brasileiros independentes), Lei do Audiovisual e Fundo Setorial do Audiovisual (critérios da Ancine pendentes) e pesquisa, desenvolvimento e inovação.
- **Argumento cultural:** Rio e periferia retratados sem estereótipo (LORE §1), patrimônio e memória ("manter os sistemas funcionando também mantém a memória acessível", NAHM §1) e o chamado do acervo (NAHM §5).
- **Prazo:** editais levam meses. Buscar fomento para a Fase C combina mais com o calendário do que buscar para a demo. A demo publicada e o vídeo servem de material para as inscrições.
- **Lugar:** o fomento regional considera onde o estúdio está registrado, não onde o jogo se passa.

## 5. Propriedade intelectual

| Tema | Proposta |
|---|---|
| INPI | Ampliar a checagem do M6 de "nome MouriscoOS" para: marca MouriscoOS, marca do título "Manguinhos" (nome de bairro, e nome geográfico pode impedir o registro) e registro do jogo quando o procedimento simplificado do INPI existir. |
| Cadeia de direitos dos assets | Fomento público e um possível depósito para preservação exigem provar a origem de cada peça. Manter um inventário de licenças por asset: kits CC0, peças geradas por IA (preferir TRELLIS, LORE §5), texturas próprias de `ferramentas/` (NAHM §8.2) e peças vindas de PRs. |
| Instituições reais | A lei não altera direitos de terceiros. Os nomes fictícios continuam necessários (LORE §3, **decisão**). |

## 6. Itens baratos

- Cadastrar o jogo no **Game Brasil**, a plataforma pública de catálogo de jogos brasileiros, quando ela estiver funcionando.
- Se houver vínculo com universidade ou laboratório, avaliar a adesão voluntária à **rede nacional** de formação e pesquisa para conseguir testes de jogo e divulgação.
- Lore (baixa prioridade): um chamado de um laboratório de jogos da UFGB na Fase C, sem virar discurso; a tensão continua vindo dos incidentes técnicos (LORE §1).

## 7. O que não se aplica

- Uso terapêutico e norma do Ministério da Saúde: o jogo não tem finalidade terapêutica.
- E-sports.
- Facilidades de importação de ferramentas: o projeto é só PC e não usa devkits. A lei também não reduz o preço do hardware dos jogadores, então a meta de desempenho na RX 580 continua valendo.
- Abatimento de 70% do IR sobre remessas ao exterior: foi vetado.
