# Plano de Porte — Catálogo de Chamados para Segurança da Informação (Etapa 5)

**Registro:** 19/12/2026, horário de Brasília.  
**Atualização de 20/12/2026** — Os nove portes foram implementados no motor C# durante a [M5.2.5.1](QOL/M5.2.md#m5251--aplicativos-de-segurança-e-porte-dos-chamados). Os nove percursos passaram pela recusa inicial, solução, salvamento, restauração e conclusão com recompensa única nos testes do motor. A etapa registra as 1.269 verificações aprovadas na VM e a auditoria visual. A documentação de origem está em [ESCOPO.md](ESCOPO.md), [LORE.md](LORE.md) e [catalogo_chamados.html](../catalogo_chamados.html).

> **Princípio de escopo:** preservar as cenas 3D e props já existentes (quarto, gráfica, servidor, laboratório do colégio) e manter a arquitetura determinística (mundo imutável, evidência na geração atual, falso sucesso recusado).

## 1. Distribuição dos 13 chamados

| Status | Qtd. | IDs dos chamados |
|---|---:|---|
| **Preservados** | 4 | `grafica-portal-fora` (`T39/T31`), `homelab-firewall` (`T32`), `homelab-pedidos` (`T48`), `lab-wifi` (`T35`) |
| **Portados na M5.2.5.1** | 9 | `grafica-portal`, `grafica-impressora`, `grafica-fila`, `grafica-disco`, `grafica-internet`, `homelab-queda-de-luz`, `lab-cabo-pc07`, `lab-projetor`, `lab-disco-pc05` |

### Aplicativos disponíveis no MouriscoOS

Em **Atividades → Segurança**, abra **Integridade** para comparar o arquivo salvo com a referência da página do portal. O cálculo usa os bytes UTF-8 do mundo simulado. Os demais arquivos exibem o hash sem atribuir confiança. **Incidentes** exibe as últimas consultas HTTP, verificações de TLS e integridade, impressão, espaço, conectividade, projeção, kernel e SMART de acordo com o equipamento. Cada ambiente tem sua geração.

O jogo simula o serviço HTTPS e a confiança no certificado local pelo Terminal. Não há conexão externa, emissão de certificados nem alteração de arquivos reais. A limpeza e o isolamento ocorrem no mundo do jogo. O roteiro abaixo descreve os controles cobrados no atendimento.

## 2. Lotes de implementação no motor C#

### Lote 1 — Sábado · Homelab (1 chamado)
- **Arquivos de referência:** `src/Manguinhos.Motor/Homelab.cs`, `src/Manguinhos.Motor/Terminal.cs`, `src/Manguinhos.Motor/Cobra.cs`, `src/Manguinhos.Motor/AgendaHomelab.cs`.
- **`grafica-portal` (`T21/T22/T23` — Tier 1):**
  - Exige verificação de integridade (`sha256sum`) de `/srv/portal/index.html` e acesso via **HTTPS/TLS local** com certificado válido pelo PC usando `curl https://portal.lab`. O botão **Registrar verificação** em Integridade equivale à coleta com `sha256sum`.
  - Recusar falsos sucessos: subir só HTTP, usar `curl -k` (ignora validação TLS), pular checagem de hash.
- **Manter sem alteração:** `grafica-portal-fora` (`T39/T31`).

### Lote 2 — Sábado · Gráfica do bairro (4 chamados)
- **Arquivos de referência:** `src/Manguinhos.Motor/GraficaBairro.cs`, `src/Manguinhos.Motor/TerminalGrafica.cs`, `src/Manguinhos.Motor/Cobra.cs`, `src/Manguinhos.Motor/AgendaHomelab.cs`.
- **`grafica-impressora` (`T26/T28` — Tier 1/2):** além de atualizar o IP DHCP no CUPS, restringir a fila com `lpadmin -p multifuncional -u allow:balcao` e imprimir a página de teste a partir do PC.
- **`grafica-fila` (`T38/T45` — Tier 1):** reenquadrar o arquivo travado como artefato suspeito vindo de pendrive (**Contenção — NIST SP 800-61**). Preservar os 3 pedidos legítimos e bloquear `cancel -a`. O cancelamento individual retém o registro do PDF travado em `EstadoSeguranca.Isolado`.
- **`grafica-disco` (`T13/T53` — Tier 1):** identificar com `du -sh /home/balcao/*` as planilhas antigas com CPFs em `Downloads`/Lixeira (**minimização e eliminação segura — LGPD**), liberando ≥ 20% do disco. Recusar checagem do pendrive, limpeza parcial e exclusão de `/home/balcao/pedidos`.
- **`grafica-internet` (`T39/T37/T31` — Tier 2/1):** enquadrar `nf_conntrack: table full, dropping packet` como DoS / exaustão de estado. Exigir `logread` antes do reinício e evidência externa (`ping 8.8.8.8` a partir do PC do balcão).

### Lote 3 — Domingo · Servidor de Casa (1 chamado)
- **Arquivos de referência:** `src/Manguinhos.Motor/ServidorCasa.cs`, `src/Manguinhos.Motor/Terminal.cs`, `src/Manguinhos.Motor/Cobra.cs`.
- **`homelab-queda-de-luz` (`T52/T53` — Tier 1):** reenquadrar queda às 05:12 como **Continuidade de Negócios / DR (ISO 22301, RTO)**. Exigir `systemctl enable --now portal` e comprovação pós-recuperação (`curl`) na geração atual.
- **Manter sem alteração:** `homelab-firewall` (`T32`) e `homelab-pedidos` (`T48`).

### Lote 4 — Segunda · Colégio Imperial (3 chamados)
- **Arquivos de referência:** `src/Manguinhos.Motor/LaboratorioColegio.cs`, `src/Manguinhos.Motor/TerminalLaboratorio.cs`, `src/Manguinhos.Motor/Cobra.cs`.
- **`lab-cabo-pc07` (`T53/T31` — Tier 1):** reforçar narrativa de **segurança física / camada 1 (OSI)** (`NO-CARRIER` / `notconnect`) com `ip addr` ou `show interfaces` antes da crimpagem. Manter comprovação até `192.168.10.1`.
- **`lab-projetor` (`T02/T04` — Tier 2/1):** registrar com `incidente notebook` no PC do professor o incidente de **ativo/mídia não inventariada** (notebook externo alterou entrada) e exigir validação visual na tela de projeção.
- **`lab-disco-pc05` (`T44/T47/T53` — Tier 1/3):** correlacionar `dmesg` e `smartctl -A` (**preservação de evidência / RFC 3227**) após restaurar a imagem íntegra `lab-2026`. Manter recusa a `smartctl -H` isolado e à evidência antiga.
- **Manter sem alteração:** `lab-wifi` (`T35`).

### Lote 5 — Rastreabilidade e fechamento
- A agenda contém `TopicoEdital` nos 13 chamados. A Cobra usa a referência nas justificativas de recusa dos novos fluxos. O catálogo marca os 13 itens com `data-si="ok"`, indicando implementação no motor.
- O save `seguranca-1` atualiza descrições e requisitos pendentes. Preserva a conclusão e as recompensas anteriores. Se o reparo já eliminou a falha, a migração dispensa repetir a inspeção do enlace, a leitura do log, o inventário de dados eliminados ou o isolamento de uma fila já liberada. O teste técnico final continua obrigatório.

## 3. Critérios de aceite e validação

1. **Testes do motor:** cada lote inclui testes unitários cobrindo o caminho feliz e cada falso sucesso recusado (ex.: `curl -k`, `cancel -a`, `setenforce 0`, `smartctl -H`).
2. **Retrocompatibilidade de save:** verificar carregamento de saves existentes ou incrementar versão de conteúdo em `Save.cs` se o estado estrutural mudar.
3. **Validação na VM:** ao encerrar cada lote de código, seguir [DESENVOLVIMENTO_VM.md](DESENVOLVIMENTO_VM.md), executar `~/bin/validar-manguinhos` na VM e inspecionar capturas aplicáveis conforme a seção 9 de [mourisco-design-system.md](mourisco-design-system.md).
4. **Regra de ouro pedagógica:** leis e normas (`T13`, `T16`, `T17`, `T18`) permanecem no contexto de negócio, triagem e falas da Cobra; comandos e evidências de terminal cobram controles técnicos.
5. **Fora de escopo nesta etapa:** tópicos exclusivos do mid/end game (`T03`, `T05`, `T06`, `T08`, `T09`, `T10`, `T14`–`T20`, `T40`–`T43`, `T46`, `T49`–`T51`, `T54`), que ficam para UFGB, Fundação Manguinhos e Empresa Pública.

## 4. Referências

- [ESCOPO.md](ESCOPO.md) — arquitetura e primeiro marco
- [LORE.md](LORE.md) — ethos e campanha
- [catalogo_chamados.html](../catalogo_chamados.html) — catálogo visual com os 13 chamados
- [DESENVOLVIMENTO_VM.md](DESENVOLVIMENTO_VM.md) — rotina de validação na VM
- `/home/eu/Documentos/Comites GSI/ACERVO_SI/INDICE_COBERTURA.md` — matriz dos 54 tópicos e 29 editais
