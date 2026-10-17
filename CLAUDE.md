# Manguinhos

- Produto e documentação em português brasileiro. Código também usa nomes em português (Mundo, Etapa, Acao), como no Game NODO.
- `src/Manguinhos.Motor` não pode depender de Godot, disco, rede ou relógio real. Ações produzem um novo `Mundo` imutável; alterações relevantes avançam `Geracao` e invalidam evidências antigas.
- Toda regra nova do motor ganha teste em `tests/Manguinhos.Motor.Testes/Program.cs`. Rode `dotnet run --project tests/Manguinhos.Motor.Testes` antes de commitar.
- Falsos sucessos devem falhar na verificação (HTTP 200 da página errada, IP direto, teste na máquina errada, evidência antiga).
- O PC de desenvolvimento é modesto (Athlon 240GE, RX 580): 60 FPS em 1080p, sem SDFGI, luz baked só quando necessário. Padrão visual mínimo: densidade e qualidade das cenas do IT Specialist Simulator. Estilo (realista com IA ou estilizado) em reavaliação em `docs/LORE.md`.
- Lore e campanha em `docs/LORE.md`. Instituições reais (Colégio Pedro II, UNIRIO, Fiocruz, Dataprev) são só referência; o jogo usa nomes fictícios.
- Escopo e decisões: `docs/ESCOPO.md`. Diferencie decisão do usuário, proposta e implementação.
