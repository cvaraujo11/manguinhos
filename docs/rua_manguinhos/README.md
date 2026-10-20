# Rua de Manguinhos — exterior POC

**Planta de implantação v1 · 20/10/2026 · agente A. Aprovação visual pendente.**

Rua residencial fictícia de 80 m inspirada nas comunidades junto ao campus de Manguinhos, em particular Parque Oswaldo Cruz/Amorim. A casa 24, o pequeno comércio, os portões e as lajes organizam a experiência cotidiana. O castelo aparece como referência de orientação e vínculo com a trajetória da protagonista.

![Planta de implantação da rua](planta.png)

[Coordenadas completas](planta.json) · [Gerador e verificador](../../ferramentas/ia3d/rua_manguinhos/desenhar_planta.py) · [Casa existente](../casa/README.md)

## Referências e limites de conhecimento

- **[decisão / contrato]** Bairro real, retratado com cuidado; foco no cotidiano, escala humana e infraestrutura. Esta POC externa é isolada da campanha. A tarefa atual determina os materiais PBR e a qualidade externa; as propostas antigas de texturas chapadas de 256–512 px não substituem esse contrato.
- **[fonte documental]** [Referências de Manguinhos, seção 2](../../REFERENCIAS_MANGUINHOS.md#2-comunidades-e-tipos-de-moradia): Parque Oswaldo Cruz/Amorim é uma ocupação antiga junto ao campus; o território reúne moradias de épocas diferentes e conjuntos do PAC. A pesquisa existente cita Dicionário de Favelas, Fernandes e Costa e Anpuh. Isso sustenta a proximidade e a diversidade de implantação, sem confirmar as fachadas aqui desenhadas.
- **[fonte documental]** [Referências, seções 4 e 7](../../REFERENCIAS_MANGUINHOS.md): elevação ferroviária com parque linear e existência do Castelo Mourisco no campus. A pesquisa registra MoMA/Jáuregui e documentação da Fiocruz/Iphan. O tabuleiro distante e o marco institucional derivam desse repertório.
- **[fonte documental]** [Identidade visual, seções 2, 3.2, 4, 5 e 7](../IDENTIDADE_VISUAL.md) e [Lore, seção 4](../LORE.md#4-geografia-e-cenas): infraestrutura visível, residência em Manguinhos e instituição de pesquisa no bairro. As cores seguem a paleta proposta, sem alegar colorimetria de fotografia.
- **[inferência]** Reboco pintado, bloco cerâmico, grades, lajes, varais, caixas azuis e pequenos comércios com toldo são inferências já identificadas como tais nas referências. Não foram promovidas a fatos de um endereço real. Oiti/amendoeira orienta a silhueta da árvore; não há identificação botânica de uma rua pesquisada.
- **[ficção]** Todos os lotes, números, a “Mercearia da Esquina”, os dois acessos fechados, os recuos, a orientação da rua, as distâncias e a elevação do horizonte são composição de jogo. A rua não recebe nome de logradouro real. O campus fica junto às comunidades citadas; sua posição exata a leste-sudeste desta rua é ficcionalizada.

Foi utilizada a documentação local fornecida. Não houve pesquisa de rede, visita, navegação de Street View ou nova conferência fotográfica. Os links acima remetem ao levantamento existente, não a uma verificação independente das fontes externas.

## Coordenadas e circulação

Uma unidade corresponde a um metro. X cresce para leste, Z positivo representa norte e Y é a vertical. A pista ocupa X=0–80, Z=−3–3, com superfície em Y=0; as sarjetas de 0,30 m estão incluídas nos 6 m. As calçadas ocupam Z=3–4,8 e Z=−4,8–−3, com topo em Y=0,15. Os lotes começam em |Z|=4,8.

`posicao` é o centro da base; `bloqueio.tamanho` é **local**, na ordem largura × altura × profundidade. Aplicar o giro Y também ao bloqueio. Não há escala nem espelhamento. Casas e portões ao norte recebem 180°; ao sul, 0°. Muros de divisa usam 90°, de modo que seus 2 m se estendem em Z.

A área principal é 80 × 9,60 = 768 m². O campo `limites_jogaveis` representa a **união** de quatro retângulos, incluindo apenas estes acréscimos:

| Recuo | X | Z | Área adicional |
|---|---|---|---:|
| Comércio S5 | 26,30–33,70 | −7,90–−4,80 | 22,94 m² |
| Acesso curto N5 | 29,40–30,60 | 4,80–6,90 | 2,52 m² |
| Acesso curto S7 | 40,80–42,10 | −6,90–−4,80 | 2,73 m² |

Os acréscimos somam 28,19 m², aproximadamente 3,7% da faixa principal. Os acessos têm 2,10 m de profundidade e fecho de alvenaria; não abrem outro mapa. Seus pisos estão nas peças `*_piso_beco`. A entrada do comércio termina antes da fachada; o interior do prédio não é área explorável.

A mesa e as quatro cadeiras ficam integralmente no recuo S5. Seu envelope deixa 1,35 m até o alinhamento da calçada. O contêiner fechado e os engradados ficam junto à lateral, com a faixa frontal livre. Vasos da protagonista ficam afastados do eixo do portão. As touceiras pequenas ocupam a borda externa do passeio, deixando **1,30 m contínuos** de passagem pelo critério conservador do volume inteiro; não têm colisão. O verificador exige pelo menos 1,20 m contínuos junto à pista.

O spawn `[14.9, 0.15, 3.9]` indica os **pés**, no centro da calçada norte diante da casa 24. O giro −90° aponta o −Z local da jogadora para +X. A altura dos olhos é um deslocamento adicional de 1,60 m: Y mundial=1,75.

## Lotes e fachadas

Os dois lados fecham exatamente 80 m, sem lacunas ou sobreposição. Nenhuma largura se repete em lotes consecutivos do mesmo lado. As frentes ficam entre 5 e 8 m, com a exceção contratual da protagonista.

| Lote norte | X mínimo–máximo | Frente | Casa / uso |
|---|---|---:|---|
| N1 | 0–6,50 | 6,50 | A, sobrado |
| N2 | 6,50–12,50 | 6,00 | B, térrea |
| **N3** | **12,50–21,90** | **9,40** | **Casa 24, protagonista** |
| N4 | 21,90–29,10 | 7,20 | A |
| N5 | 29,10–35,10 | 6,00 | Recuo arborizado, acesso curto e B ao fundo |
| N6 | 35,10–42,40 | 7,30 | B |
| N7 | 42,40–48,40 | 6,00 | A |
| N8 | 48,40–55,50 | 7,10 | B |
| N9 | 55,50–62 | 6,50 | A |
| N10 | 62–67,80 | 5,80 | B |
| N11 | 67,80–74 | 6,20 | A |
| N12 | 74–80 | 6,00 | B |

| Lote sul | X mínimo–máximo | Frente | Casa / uso |
|---|---|---:|---|
| S1 | 0–7,50 | 7,50 | A |
| S2 | 7,50–13,50 | 6,00 | B |
| S3 | 13,50–20,50 | 7,00 | A |
| S4 | 20,50–26 | 5,50 | B |
| **S5** | **26–34** | **8,00** | **C, Mercearia da Esquina** |
| S6 | 34–40,50 | 6,50 | A |
| S7 | 40,50–47,70 | 7,20 | Recuo arborizado, acesso curto e B ao fundo |
| S8 | 47,70–53,50 | 5,80 | B |
| S9 | 53,50–61 | 7,50 | A |
| S10 | 61–67 | 6,00 | B |
| S11 | 67–74 | 7,00 | A |
| S12 | 74–80 | 6,00 | B |

Os lotes comuns têm 9,60 m de profundidade; o comércio, 10,50 m; N5 e S7, 11,80 m. As fachadas comuns começam em |Z|=6,90, atrás de um recuo privado de 2,10 m e do alinhamento de muros/portões. O comércio começa em Z=−8,10; as duas casas atrás de árvores começam em |Z|=9,60. Há casas de 3,60 e 6,30 m alternadas, comércio de 6,50 m e residência da protagonista com envelope de 3,05 m.

A protagonista usa `asset: "bloqueio"`, com **9,40 × 3,05 × 6,80 m**, base `[17.2, 0.15, 10.3]`, giro 180°. Largura e profundidade vêm de [docs/casa/planta.json](../casa/planta.json); a altura externa é proposta de envelope para pé-direito 2,60 m mais laje/parapeito. Não se instancia `Casa.tscn` nem seus interiores nesta etapa. Seu portão social é `N3_portao`, em `[14.9, 0.15, 4.9]`, acompanhado de dois vasos e número 24 procedural. Esta implantação externa não define uma transformação para reutilizar diretamente o sistema interno de coordenadas de `Casa.tscn`.

**Conflito registrado:** a exigência de lotes de 5–8 m não comporta a frente de 9,40 m expressamente exigida para a protagonista. N3 preserva os 9,40 m, sem reduzir ou girar artificialmente a casa.

O ritmo varia por largura, altura, posição do portão, presença de garagem, cor do reboco e ordem de acessórios. Tijolo, vidro e metal preservam seus materiais próprios. Os painéis de muro têm 2 m exatos; sobras são peças `bloqueio` com medida própria, sem escalar GLB. As numerações fictícias são pares 20–42 ao norte e ímpares 19–41 ao sul. Inscrições e letreiro são vetoriais/procedurais.

## Vegetação, postes e cabos

Duas árvores aparecem em reentrâncias do passeio: T1/N5 em `[32.85, 0.15, 7.1]` e T2/S7 em `[44.9, 0.15, -7.1]`. Cada copa cabe num envelope de 4,50 × 6,50 × 4,50 m, inteiramente atrás do alinhamento dos lotes; o canteiro é de 0,80 × 0,80 m. Essa implantação acomoda a árvore de calçada sem sacrificar a passagem de 1,80 m nem depender de uma colisão especial para o volume provisório. Os troncos ficam afastados dos acessos curtos. A copa deve começar acima dos muros no GLB definitivo.

Postes sul P1, P2 e P3 em X=5, 37 e 69, todos em Z=−5,80 e Y=0,15: espaçamento de **32 m**. Seus envelopes completos terminam em Z=−4,90, deixando a calçada livre. É uma proposta de recorte de serviço junto ao alinhamento, dentro dos recuos; não uma medição de implantação real de concessionária. A luminária olha para +Z.

Os dois vãos de cabos têm três condutores, flecha de 0,45 m e altura de fixação **Y mundial=7,35 m**, isto é, 7,20 m acima da base dos postes. A reserva local `[0, 7.2, 0]` está em cada poste. D cria as catenárias, com separação de 0,18 m em Z. B publica os pontos de fixação reais; qualquer divergência entre cruzeta e reserva precisa ser conferida na integração.

## Horizonte e sol

O castelo está em `[460, 14, -18]`: aproximadamente 460,35 m da origem e 399,60 m da câmera `horizonte` em XZ, a leste e ligeiramente ao sul. A colina cenográfica tem topo central em Y=14 e envelope 130 × 14 × 110 m. O envelope orientativo do castelo é local 30 × 36 × 52 m; **não é ordem para redimensionar a malha existente**.

**Exceção de orientação confirmada no código:** [CasteloMourisco.Criar()](../../game/scripts/lugares/CasteloMourisco.cs) tem frente em **+X**, não +Z, e inclui colina/vegetação abaixo de sua origem. O giro **180°** faz a fachada olhar para oeste, na direção da câmera. Não aplicar a convenção de GLB ao castelo nem somar outra colina sob seu modelo sem conferir a junção.

Casario em `[116, 0, 39]`, `[124, 0, -37]` e `[215, 1, 39]` compõe duas camadas. Três blocos baixos de padrão repetido ficam em `[165, 0, 76]`, `[202, 0, 83]` e `[184, 0, -76]`. São referências tipológicas do PAC, não reconstruções de edifícios identificados. Esses volumes deixam livre o corredor leste-sudeste, evitando uma parede de cenário a 80 m que esconda o castelo.

A ferrovia aparece ao norte, Z=190 m, com tabuleiro paralelo a X de 230 × 1,20 × 10 m e base em Y=6. Os apoios descem até Y=0; vegetação e percurso sob o tabuleiro sugerem o parque linear. A relação espacial com a rua é ficcional. Não há estação detalhada ou trecho ferroviário explorável nesta planta.

**[proposta]** Sol quente `#FFE3B6`, energia 1,25, elevação de 28°, vindo de noroeste (−X,+Z). Para `DirectionalLight3D`, rotações X=−28° e Y=−45°, sem rotação Z. O vetor de raios é aproximadamente `[0.624, -0.469, -0.624]`. A frente oeste do castelo recebe luz, em vez de aparecer em contraluz na câmera H. É uma escolha artística compatível com a direção solicitada; não uma efeméride de data ou estação específica. Ambiente de céu azulado e neblina leve ficam a cargo de D; não usar a neblina para esconder a ausência de fachadas.

## Câmeras de avaliação

As coordenadas e os alvos exatos estão no JSON. O FOV é vertical, como em `Camera3D` por padrão, com avaliação prevista em 16:9.

| Nome / marca | Posição X,Y,Z | FOV | Critério |
|---|---|---:|---|
| **geral / G** | 39; 37; −35 | 70° | Obrigatória: os 80 m e os dois lados em vista oblíqua alta |
| **olhos / O** | 16; 1,75; 3,90 | 70° | Obrigatória: 1,60 m sobre a calçada; ritmo e escala humana |
| **close_fachada / F** | 14,90; 1,75; 2,40 | 55° | Obrigatória: 2,50 m horizontais até o portão da casa 24 |
| **horizonte / H** | 61; 1,75; 3,90 | 60° | Obrigatória: alvo `[460,34,-18]`, castelo acima dos telhados |
| comercio / C | 27; 1,75; −3,90 | 65° | Opcional: toldo, letreiro, mesa e passagem |
| retorno / R | 75; 1,75; −3,90 | 70° | Opcional: contracampo oeste e repetição |
| lajes / L | 40; 11; −1 | 65° | Opcional: varais, caixas e silhuetas dos telhados |

## Geração e verificação

O PNG é um desenho técnico com Pillow; não é render do Godot. A vista principal usa 25 px/m, com norte, cotas, escala, legenda e identificação de câmeras. O mapa inferior usa uma escala própria uniforme para localizar o fundo distante. Não houve FLUX, TRELLIS, Blender ou uso de GPU nesta entrega. JSON, desenho e código são obra própria, **CC0 do projeto**; nenhuma imagem externa foi incorporada. A fonte DejaVu do sistema é usada apenas para rasterizar as inscrições técnicas do desenho, sem arquivo de fonte distribuído.

O Python do sistema desta VM não tem Pillow. Usar o ambiente já instalado:

```bash
~/ia3d-env/bin/python ferramentas/ia3d/rua_manguinhos/desenhar_planta.py --verificar
~/ia3d-env/bin/python ferramentas/ia3d/rua_manguinhos/desenhar_planta.py
```

`--planta OUTRO.json` permite conferir outra entrada e `--saida OUTRO.png` escolhe a saída. `--verificar` apenas verifica; a execução sem essa opção verifica antes de desenhar. Caminhos padrão independem do diretório de execução.

O verificador confere continuidade/sobreposição dos lotes, larguras, exceção da protagonista, identificadores, inventário e medidas de bloqueio, giros das casas, ocupação de lote/calçada, pista desimpedida, reserva contínua de 1,20 m, dez pavimentos, regiões caminháveis, spawn, postes dos cabos, câmeras obrigatórias e setor/distância do castelo. Ele usa o envelope inteiro das peças; mobiliário de uso é permitido dentro do recuo do comércio. Pisos de recuos são superfícies de apoio, não obstáculos. Não valida acessibilidade normativa completa, simulação de sombras, copa real, malhas, PBR, colisões internas dos GLB nem legibilidade final do horizonte.

## Pendências para integração e revisão

- O inventário define `rua_pavimento_trecho` com altura total de 0,15 m e exige pista Y=0/calçada Y=0,15. Uma caixa única de bloqueio com base Y=0 elevaria toda a pista. As medidas e a posição contratuais foram mantidas; D precisa desenhar o perfil da pista e das duas calçadas ao usar o bloqueio. Não é possível representar esse perfil com uma única caixa de altura positiva, base no mesmo Y e pista no topo Y=0.
- As medidas de caixa d'água são nominais de 1,50 m; o modelo existente da casa é documentado com 1,55 m. Conferir o GLB entregue por B, sem deformar a peça para forçar o nominal. Há folga nos telhados, mas o verificador desta planta confere o inventário nominal.
- Varal e feixe de ferros têm reservas de 2,40 × 1,60 × 1,20 m e 0,35 × 1,20 × 0,35 m, pois o inventário os deixa variáveis. D deve conferir os envelopes finais de B. Se as casas já incluírem acessórios, resolver a duplicação com as instâncias explícitas da planta.
- Tons indicados em `variante` dependem de materiais disponíveis. Uma string de variante não executa a troca de material no Godot. D e B precisam conferir a aplicação por superfície.
- A casa da protagonista e os arremates são volumes previstos pelo contrato; não foram produzidos novos GLB. A fidelidade do restante depende das entregas B/C e da montagem D. A planta sozinha não atinge o acabamento visual comercial pedido para a cena.
- O enquadramento do horizonte e a iluminação foram compostos geometricamente. Capturas reais nas câmeras obrigatórias, revisão de colisões e de performance no Godot cabem a D/orquestrador. **Não há aprovação visual nesta entrega.**

## Revisão D2 (20/10/2026)

Sincronizada pelo orquestrador a partir da cópia de execução, após revisão das capturas: Castelo e colina aproximados de x=460 para x=290 e elevados (base da colina com 20 m), câmera `horizonte` reapontada, e três elementos de fundo novos (`continuacao_leste`, `continuacao_oeste`, `entorno_quadras`) que prolongam a rua para além da área jogável. Motivo: na captura `horizonte`, o Castelo ocupava cerca de 3% da largura e a rua terminava contra o terreno em x=80. A composição continua ficcional, sem pretensão de topografia medida. O `planta.png` ainda mostra a versão 1.
