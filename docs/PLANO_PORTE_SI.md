# Plano de Porte — Catálogo de Chamados para Segurança da Informação (Etapa 5)

**Registro:** 19/12/2026, horário de Brasília.  
**Status:** **proposta** de implementação no motor C# (`src/Manguinhos.Motor/`). A documentação de origem está em [ESCOPO.md](ESCOPO.md), [LORE.md](LORE.md) e [catalogo_chamados.html](../catalogo_chamados.html).

> **Princípio de escopo:** preservar as cenas 3D e props já existentes (quarto, gráfica, servidor, laboratório do colégio) e manter a arquitetura determinística (mundo imutável, evidência na geração atual, falso sucesso recusado).

## 1. Estado atual vs. alvo

| Status | Qtd. | IDs dos chamados |
|---|---:|---|
| **Já em SI (manter)** | 4 | `grafica-portal-fora` (`T39/T31`), `homelab-firewall` (`T32`), `homelab-pedidos` (`T48`), `lab-wifi` (`T35`) |
| **Proposta de porte (migrar)** | 9 | `grafica-portal`, `grafica-impressora`, `grafica-fila`, `grafica-disco`, `grafica-internet`, `homelab-queda-de-luz`, `lab-cabo-pc07`, `lab-projetor`, `lab-disco-pc05` |

## 2. Lotes de implementação no motor C#

### Lote 1 — Sábado · Homelab (1 chamado a migrar)
- **Arquivos alvo:** `src/Manguinhos.Motor/Homelab.cs`, `src/Manguinhos.Motor/Terminal.cs`, `src/Manguinhos.Motor/Cobra.cs`, `src/Manguinhos.Motor/AgendaHomelab.cs`.
- **`grafica-portal` (`T21/T22/T23` — Tier 1):**
  - Exigir verificação de integridade (`sha256sum`) de `/srv/portal/index.html` e acesso via **HTTPS/TLS local** com certificado válido.
  - Recusar falsos sucessos: subir só HTTP, usar `curl -k` (ignora validação TLS), pular checagem de hash.
- **Manter sem alteração:** `grafica-portal-fora` (`T39/T31`).
- **Estimativa:** 1–2 dias.

### Lote 2 — Sábado · Gráfica do bairro (4 chamados a migrar)
- **Arquivos alvo:** `src/Manguinhos.Motor/GraficaBairro.cs`, `src/Manguinhos.Motor/TerminalGrafica.cs`, `src/Manguinhos.Motor/Cobra.cs`, `src/Manguinhos.Motor/AgendaHomelab.cs`.
- **`grafica-impressora` (`T26/T28` — Tier 1/2):** além de atualizar o IP DHCP no CUPS, exigir restrição de acesso/autenticação (menor privilégio). Recusar atualização sem ACL/autenticação.
- **`grafica-fila` (`T38/T45` — Tier 1):** reenquadrar o arquivo travado como artefato suspeito vindo de pendrive (**Contenção — NIST SP 800-61**). Preservar os 3 pedidos legítimos e recusar `cancel -a` (destrói evidência e pedidos).
- **`grafica-disco` (`T13/T53` — Tier 1):** identificar planilhas/CPFs antigos em `Downloads`/Lixeira (**minimização e eliminação segura — LGPD**), liberando ≥ 20% do disco. Recusar checagem do pendrive, limpeza parcial e exclusão de `/home/balcao/pedidos`.
- **`grafica-internet` (`T39/T37/T31` — Tier 2/1):** enquadrar `nf_conntrack: table full, dropping packet` como DoS / exaustão de estado. Exigir inspeção de log antes do restart e evidência externa (`ping 8.8.8.8` a partir do PC do balcão).
- **Estimativa:** 3–5 dias.

### Lote 3 — Domingo · Servidor de Casa (1 chamado a migrar)
- **Arquivos alvo:** `src/Manguinhos.Motor/ServidorCasa.cs`, `src/Manguinhos.Motor/Terminal.cs`, `src/Manguinhos.Motor/Cobra.cs`.
- **`homelab-queda-de-luz` (`T52/T53` — Tier 1):** reenquadrar queda às 05:12 como **Continuidade de Negócios / DR (ISO 22301, RTO)**. Exigir `systemctl enable --now portal` e comprovação pós-recuperação (`curl`) na geração atual.
- **Manter sem alteração:** `homelab-firewall` (`T32`) e `homelab-pedidos` (`T48`).
- **Estimativa:** 0,5–1 dia.

### Lote 4 — Segunda · Colégio Imperial (3 chamados a migrar)
- **Arquivos alvo:** `src/Manguinhos.Motor/LaboratorioColegio.cs`, `src/Manguinhos.Motor/TerminalLaboratorio.cs`, `src/Manguinhos.Motor/Cobra.cs`.
- **`lab-cabo-pc07` (`T53/T31` — Tier 1):** reforçar narrativa de **segurança física / camada 1 (OSI)** (`NO-CARRIER` / `notconnect`) antes de mexer em regras lógicas; manter comprovação até `192.168.10.1`.
- **`lab-projetor` (`T02/T04` — Tier 2/1):** registrar incidente de **ativo/mídia não inventariada** (notebook externo alterou entrada) e exigir validação visual na tela de projeção.
- **`lab-disco-pc05` (`T44/T47/T53` — Tier 1/3):** correlacionar `dmesg` e `smartctl -A` (**preservação de evidência / RFC 3227**) após restaurar a imagem íntegra `lab-2026`. Manter recusa a `smartctl -H` isolado e à evidência antiga.
- **Manter sem alteração:** `lab-wifi` (`T35`).
- **Estimativa:** 2–3 dias.

### Lote 5 — Rastreabilidade e fechamento
- Adicionar campo opcional `TopicoEdital` (ex.: `"T21/T22/T23"`) nos metadados dos chamados em `AgendaHomelab.cs` e exibir nas justificativas da Cobra (`Cobra.cs`), sem quebrar saves antigos (`Save.cs`).
- Atualizar `catalogo_chamados.html` movendo cada chamado portado de `data-si="prop"` para `data-si="ok"`.
- **Estimativa:** 1 dia.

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
