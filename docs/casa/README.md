# Residência da Protagonista em Manguinhos

**Versão 1 · 18/10/2026 · Especificação de cenário expandido para o jogo.**
A casa residencial suburbana em Manguinhos representa o núcleo afetivo e material da protagonista: onde ela mora com a família, monta seu homelab no quarto, toma o café antes de ir para o Colégio Imperial e gerencia a rede doméstica.

![Planta da casa](planta.png)

[Coordenadas e elementos em JSON](planta.json) · [Quarto e Homelab](../quarto/README.md) · [Inventário geral de modelos 3D](../INVENTARIO_3D.json)

## 1. Concepção e Arquitetura Suburbana

A casa é uma construção típica unifamiliar térrea de alvenaria estrutural em lote de subúrbio carioca, com laje batida e preparação para segundo pavimento:
- **Dimensões da planta JSON**: 9,40 × 6,80 m, com 63,92 m² brutos, mais laje de cobertura. As áreas dos retângulos dos cômodos somam 53,83 m²; o campo de área útil geral do JSON ainda informa 52,34 m² e precisa de revisão arquitetônica.
- **Pé-direito**: 2,60 m uniforme em todos os cômodos internos.
- **Acabamentos**: Alvenaria mista (paredes externas e de divisa em bloco de concreto cinza aparente sem reboco; áreas sociais e íntimas com reboco desgastado e pintura clara; piso de cerâmica 40 × 40 cm).

## 2. Divisão dos Ambientes

| Código | Ambiente | Dimensão interna | Área útil | Função e Elementos |
|---|---|---|---:|---|
| **01** | **Quarto & Homelab** | 3,80 × 3,20 m | 12,16 m² | Cama de solteiro, bancada com PC homelab, servidor notebook, livros e janela voltada para o corredor lateral/laje vizinha. |
| **02** | **Corredor de Distribuição** | 1,30 × 3,20 m | 4,16 m² | Eixo de circulação entre quarto, banheiro e copa, com quadro geral de disjuntores e canaletas. |
| **03** | **Banheiro** | 1,60 × 2,20 m | 3,52 m² | Chuveiro elétrico com fiação isolada, pia compacta, vaso sanitário e espelho com armário plástico. |
| **04** | **Área de Serviço & Acesso à Laje** | 2,00 × 3,20 m | 6,40 m² | Tanque de cimento duplo, tanquinho, varal e acesso à laje. |
| **05** | **Cozinha / Copa** | 4,50 × 3,10 m | 13,95 m² | Mesa de 4 lugares, garrafa térmica, canecas, fogão com botijão de gás e geladeira. |
| **06** | **Sala de Estar / Entrada** | 4,40 × 3,10 m | 13,64 m² | Porta de saída, sofá de 2 lugares, rack com TV antiga e roteador de borda. |

## 3. Dinâmica de Gameplay e Progressão

1. **Despertar no Quarto**: A protagonista começa o dia, desliga o alarme e checa os logs do homelab no monitor.
2. **Café da Manhã na Copa**: Ao sair pela porta do quarto, encontra o bilhete deixado na porta e pode interagir com a garrafa térmica na mesa da cozinha para receber bônus de energia.
3. **Checagem de Infraestrutura**: Diagnóstico do roteador de borda na sala ou subida até a laje para alinhar a antena Wi-Fi direcionada da rede comunitária.
4. **Partida para o Colégio**: Saída pela porta da sala para iniciar o deslocamento pelo bairro de Manguinhos rumo ao Colégio Imperial.

## 4. Dez ativos essenciais

Os arquivos ficam em `game/assets/modelos/ia/casa/`. O [manifesto da leva](../../ferramentas/ia3d/casa.json) registra nomes, métodos, dimensões propostas, prompts e seeds. As medidas são de produção cenográfica e ainda dependem de revisão visual e de implantação; não são medidas extraídas de um fabricante.

| Grupo | Arquivo | Largura × altura × profundidade propostas |
|---|---|---|
| Cozinha | `geladeira_branca_suburbio.glb` | 0,60 × 1,55 × 0,65 m |
| Cozinha | `fogao_4bocas_botijao.glb` | 1,05 × 0,90 × 0,62 m, conjunto |
| Sala | `sofa_2lugares_estampado.glb` | 1,50 × 0,85 × 0,80 m |
| Sala | `rack_sala_tv_antiga.glb` | 1,10 × 1,12 × 0,55 m, inclui CRT |
| Banheiro | `chuveiro_eletrico_tradicional.glb` | 0,32 × 0,48 × 0,40 m |
| Banheiro | `lavatorio_espelho_plastico.glb` | 0,48 × 1,72 × 0,42 m, conjunto |
| Serviço | `tanque_cimento_duplo.glb` | 1,10 × 0,85 × 0,60 m |
| Serviço | `tanquinho_lavadora_plastico.glb` | 0,52 × 0,88 × 0,56 m |
| Laje | `caixa_dagua_azul_1000l.glb` | 1,55 × 1,10 × 1,55 m, inclui base |
| Corredor | `quadro_disjuntores_embutir.glb` | 0,40 × 1,55 × 0,12 m, inclui canaletas |

Todos usam metros, escala 1, origem no centro da base do conjunto e frente em +Z. No chuveiro, a base é a parte inferior da peça a ser elevada à parede; no quadro, é o pé das canaletas. Componentes dos conjuntos rígidos são nós separados, com um atlas próprio de 1024 px. As colisões simplificadas são montadas pela cena.

O sofá usa FLUX → TRELLIS → Blender; os nove ativos rígidos usam geometria e texturas procedurais próprias no Blender. Referências FLUX foram produzidas para os dez itens, mas não são apresentadas como origem da geometria procedural. Prévias, procedência e avaliação estão em [previas/casa](../../ferramentas/ia3d/previas/casa/) e [LICENCAS.md](../../game/assets/modelos/ia/casa/LICENCAS.md).

## 5. Cena experimental

A cena [Casa.tscn](../../game/cenas/Casa.tscn) é uma montagem cenográfica separada da partida principal. Contém cozinha/copa, sala, banheiro, serviço, corredor e quarto provisório; ainda não implementa os bônus de café nem o diagnóstico da infraestrutura descritos na seção de gameplay.

[Painel dos dez ativos](../../ferramentas/ia3d/previas/casa/painel_ativos.png) · [Relatório da produção](../../ferramentas/ia3d/previas/casa/RELATORIO.md) · [Cozinha](capturas/cozinha.png) · [Sala](capturas/sala.png) · [Banheiro](capturas/banheiro.png) · [Serviço](capturas/servico.png) · [Laje](capturas/laje.png).

A escada e o quarto provisório servem à revisão da montagem. A planta PNG acima antecede a correção da passagem aberta da área de serviço: agora ela tem 1,75 m de largura, centrada em X=1,325 m no JSON. Sua faixa oeste permite entrar no piso e a leste dá acesso à escada.

```bash
dotnet build game/Manguinhos.csproj
godot --path game --scene res://cenas/Casa.tscn
```

Em terminal SSH, configure `DISPLAY` e `XAUTHORITY` para a sessão gráfica da VM, conforme o README da raiz. Use WASD/setas e mouse. A cena inicial da campanha continua sendo o quarto original.
