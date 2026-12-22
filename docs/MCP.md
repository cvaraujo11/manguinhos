# Manguinhos — Blender MCP e Godot AI MCP

Use o Blender para produzir os modelos e o Godot para conferir como eles funcionam no jogo. Os dois conectores operam nos editores abertos pelo usuário. Antes de editar, confirme o destino e preserve o trabalho em andamento.

## 1. Verificação inicial em modo somente leitura

| Conector | Consultas, em ordem | O que conferir |
|---|---|---|
| Blender MCP (`mcp-for-blender`) | `get_addon_status` e `get_scene_info` com `fields=["settings","location","children"]` | Versão, arquivo, cena, escala, objetos e seleção ativa. Se a lista estiver truncada, consulte a hierarquia relevante com `root`. |
| Godot AI MCP (`godot-ai`) | `session_manage(op="list")` e `editor_state` | Projeto `Manguinhos`, caminho da pasta `game/`, cena atual, prontidão do editor e estado do jogo. |

Se houver várias sessões do Godot, identifique a correta pelo caminho completo do projeto e use o respectivo `session_id`. Antes de editar uma cena, confirme `readiness=ready` e `game_status.status=stopped`. Preserve uma partida que o usuário esteja executando.

**Referência verificada em 21/12/2026** — O Blender 5.3.1, com add-on 2.11, respondeu com a cena `Scene` ainda sem arquivo salvo, contendo `Cube`, `Light` e `Camera`. O Godot 4.8 .NET, com plugin e servidor 4.6.2, respondeu com [Quarto.tscn](../game/cenas/Quarto.tscn) aberto e o jogo parado. Essa verificação confirmou a leitura dos editores. A exportação de uma peça pelo fluxo integrado ainda precisa ser demonstrada.

## 2. Produção no Blender

1. Consulte a [identidade visual](IDENTIDADE_VISUAL.md), a planta do ambiente e o [inventário 3D](INVENTARIO_3D.json). Para o piloto, use a [planta do quarto](quarto/README.md). Registre as dimensões da peça atual e os pontos de contato com o cenário.
2. Antes de excluir objetos, substituir arquivos ou executar Python que altere a cena em massa, salve uma cópia recuperável do trabalho anterior. Confira o estado do Git e preserve também os arquivos ainda sem versão. Evite limpar a cena inteira para iniciar uma peça.
3. Modele em metros, com escala de unidade 1. Separe as peças móveis e posicione as origens nos eixos reais de movimento. Aplique rotação e escala antes de exportar. Confira dimensões, orientação, hierarquia, normais, UVs e materiais após a aplicação.
4. Trabalhe em incrementos. Use `look` para inspecionar o resultado e `get_scene_info` para conferir medidas. Ao usar `execute_blender_code`, limite o script aos objetos da tarefa.
5. Exporte apenas a peça e seus componentes em GLB para `game/assets/modelos/<grupo>/<peca>.glb`. Exclua câmeras e luzes de referência da seleção. Preserve a fonte editável, a autoria, a licença e as instruções de reprodução.

## 3. Integração no Godot e em C#

O diretório `game/` corresponde a `res://`. O GLB exportado aparece como `res://assets/modelos/<grupo>/<peca>.glb`.

- Aguarde a importação e consulte `scene_get_hierarchy` e `node_get_properties`. Identifique nós, recursos compartilhados, sinais, colisões e referências em scripts antes de substituir a malha.
- Confira também o que é criado em execução. No quarto, consulte [Quarto.cs](../game/scripts/Quarto.cs) e [MontagemQuarto.cs](../game/scripts/MontagemQuarto.cs). Evite duplicar na cena um componente que o código já instancia.
- Compare a peça antiga e a nova na mesma câmera. Verifique escala, orientação, apoio, pivôs, encaixes, colisões e alvos da mira. No gabinete, teste botão, tampa, baia SATA e cooler. Reimporte a peça e confira se os ajustes persistem.
- Mantenha apresentação, entrada e animações em `game/`. As regras determinísticas ficam em [Manguinhos.Motor](../src/Manguinhos.Motor/), independentes de Godot, disco, rede e relógio real.

**Sempre que alterar arquivos C#**, compile pelo terminal na raiz do repositório. O plugin não compila C# automaticamente.

```bash
dotnet build game/Manguinhos.csproj
```

Para alterações no motor, inclua testes das regras afetadas e execute `dotnet run --project tests/Manguinhos.Motor.Testes`. Se alterar outro projeto C#, compile também o respectivo `.csproj`.

## 4. Validação e entrega

- Registre capturas antes e depois, usando câmera, horário e perfil equivalentes. Para a [M5.4](QOL/M5.4.md), siga a [auditoria visual](../tests/godot/AUDITORIA_VISUAL.md) na RX 580 e guarde cada rodada em um diretório novo.
- Para alterações na interface do MouriscoOS, leia o [Design System](mourisco-design-system.md) antes de editar e confira as capturas conforme a seção 9.
- Para encerrar uma etapa do jogo, siga o [guia da VM](DESENVOLVIMENTO_VM.md), execute `~/bin/validar-manguinhos` na VM e inspecione as evidências aplicáveis. Quando houver entrega de builds, execute `~/bin/exportar-manguinhos` após a validação e confira os pacotes baixados.
- Atualize o plano da etapa com o que foi implementado, os resultados verificados, os caminhos das evidências e as pendências. Em mudanças exclusivamente documentais, confira links e coerência.

## 5. Se um conector não responder

Confira se o editor e o complemento estão ativos e se as ferramentas aparecem na sessão. Nesta instalação, o Blender usa `localhost:9876` e o Godot AI usa as portas locais `8642` e `9500`. Para verificar os processos que escutam nessas portas no Linux, use a consulta abaixo.

```bash
ss -ltnp '( sport = :9876 or sport = :8642 or sport = :9500 )'
```

Repita as consultas da seção 1 após restabelecer a conexão. Uma porta aberta ou o histórico de cenas do editor, por si só, não confirma qual arquivo está ativo. Informe qual consulta falhou antes de prosseguir com qualquer edição que dependa dela.
