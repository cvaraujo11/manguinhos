# Instruções para trabalhar no Manguinhos

Use português brasileiro na documentação e na interface. Diferencie propostas, implementações e resultados verificados.

## MouriscoOS e M5.2

- Antes de criar ou alterar cenas, temas, controles ou fluxos de interface do MouriscoOS, leia o [Design System](docs/mourisco-design-system.md). Ele define os padrões visuais, a adaptação a telas pequenas e a auditoria das capturas. Reutilize os tokens e componentes compartilhados. Mantenha o HUD e o celular fora da interface do desktop.
- Antes de executar uma etapa da M5.2, leia o [plano e os critérios de aceite](docs/QOL/M5.2.md). A M5.2.3.1 precede a M5.2.4. Preserve o histórico das etapas concluídas e registre as adequações na etapa responsável.
- Valide o fluxo alterado e as regressões. Para encerrar uma etapa, siga as [instruções da VM](docs/DESENVOLVIMENTO_VM.md), execute `~/bin/validar-manguinhos` na VM e inspecione as capturas aplicáveis conforme a seção 9 do Design System.
- Atualize o plano com resultados, caminhos das evidências e pendências. Se faltar validação ou houver divergência sem exceção aprovada, mantenha o item em aberto. Uma alteração exclusivamente documental exige conferir links e coerência, sem repetir a suíte do jogo.
