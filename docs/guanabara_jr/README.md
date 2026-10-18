# Planta da Sede Ampliada da Guanabara Jr. na Urca

**Versão 2 · 18/10/2026 · especificação de cenário para o jogo.** Conjunto ampliado das **Salas 204 e 206** do Instituto de Computação da Universidade Federal da Guanabara (UFGB), no campus Urca. Sede da empresa júnior de computação que presta serviços para a Fundação Manguinhos e para o Programa de Pós-Graduação em Informática (PPGI), agora integrada ao Laboratório Técnico de Redes da cooperação com a Fundação.

![Planta dimensionada da sede ampliada da Guanabara Jr.](planta.png)

[Abrir desenho vetorial](planta.svg) · [Coordenadas e elementos em JSON](planta.json) · [Inventário geral de modelos 3D](../INVENTARIO_3D.json)

## Cena navegável

A [cena SalaGuanabaraJr.tscn](../../game/cenas/poc/SalaGuanabaraJr.tscn) implementa o conjunto arquitetônico ampliado no Godot: piso de granilite claro com juntas a cada 40 cm, barrado verde institucional até 1,20 m, quatro setores funcionais integrados por portas de passagem, infraestrutura de bancadas de desenvolvimento, laboratório de redes de telecomunicações com a Fundação Manguinhos, sala diretiva de alinhamento e hall universitário de recepção.

Para inspecionar diretamente a cena no Godot:

```sh
dotnet build game/Manguinhos.csproj
godot-mono --path game res://cenas/poc/SalaGuanabaraJr.tscn
```

Ao iniciar, a jogadora surge no **Hall UFGB** diante da porta de entrada da Sala 204 ($x = -3,00\text{ m}, z = +2,70\text{ m}$), olhando para a circulação interna, murais acadêmicos e portas de acesso ao NOC/Dev e à Sala de Reunião da Diretoria.

O quadro branco na parede frontal do NOC registra o kanban real de projetos da lore:
- **A Fazer**: *Fundação Manguinhos: inventário dos switches do prédio 3* e *Backup do NAS da secretaria*.
- **Fazendo**: *Portal do PPGI: certificado vence dia 30* e *Reunião com a Fundação sexta 14h*.
- **Feito**: *Wi-Fi da sala 204 ✔*.

O Laboratório de Redes da Fundação Manguinhos na Sala 206 conta com bancada técnica de crimpagem e medição de cabos UTP, equipamentos de teste, monitoramento de enlaces via MouriscoOS/Zabbix e rack com switches gerenciáveis interligados à infraestrutura de pesquisa de Manguinhos.

## Distribuição

Conjunto ampliado de **12,00 × 6,40 m**, totalizando **76,80 m² de área bruta** e pé-direito de **2,80 m**. A área livre interna útil soma **~72 m² úteis** (70,30 m² livres contabilizados nos ambientes), descontadas as alvenarias perimetrais e divisórias de 12 cm.

| Ambiente / Setor | Dimensão interna livre | Área livre | Ocupação proposta |
|---|---|---:|---|
| 01 · NOC e Desenvolvimento (Sala 204) | 5,82 × 3,82 m | 22,23 m² | Duas ilhas com quatro postos de trabalho (Dev 1 a Dev 4), monitores LCD, PCs, notebooks, telefonia IP, rack local de switches, servidor de backup, canto do café com frigobar, garrafa térmica e quadro Kanban. |
| 02 · Lab de Redes Fundação Manguinhos (Sala 206) | 5,82 × 3,82 m | 22,23 m² | Duas bancadas técnicas de laboratório para homologação e medições, posto de monitoramento NMS/Zabbix, kit de crimpagem RJ45, caixas de cabo Cat6, ferramentas, rack enterprise da Fundação Manguinhos e nobreak 3kVA. |
| 03 · Hall de Integração UFGB (Sala 204) | 5,82 × 2,22 m | 12,92 m² | Hall de recepção e circulação universitária, mural institucional da UFGB, bebedouro de galão, bancos/cadeiras de espera, cabideiro com mochilas, extintor de incêndio e porta principal de acesso pelo corredor. |
| 04 · Sala de Reunião da Diretoria (Sala 206) | 5,82 × 2,22 m | 12,92 m² | Mesa executiva de alinhamento com cadeiras fixas, notebook de apresentação de projetos, armário de aço com arquivo de contratos 2024-2027, ar-condicionado de janela e porta de acesso ao corredor. |

## Circulação e portas de passagem

O conjunto dispõe de seis portas estrategicamente posicionadas, garantindo circulação fluida sem becos sem saída:

1. **Porta principal da Sala 204** ($x = -3,00\text{ m}, z = +3,20\text{ m}$): Vão de 0,90 m com placa "Sala 204 · Guanabara Jr.", comunicando o corredor da universidade ao Hall UFGB.
2. **Porta de acesso da Sala 206** ($x = +3,00\text{ m}, z = +3,20\text{ m}$): Vão de 0,90 m com placa "Sala 206 · Lab Fundação Manguinhos / Diretoria", comunicando o corredor à Sala de Reunião.
3. **Porta de passagem Hall ↔ NOC/Dev** ($x = -3,00\text{ m}, z = +0,80\text{ m}$): Vão de 0,90 m na divisória horizontal, permitindo acesso direto da recepção aos postos de desenvolvimento.
4. **Porta de passagem Hall ↔ Sala de Reunião** ($x = 0,00\text{ m}, z = +2,00\text{ m}$): Vão de 0,90 m na parede central divisória, integrando o atendimento aos clientes e reuniões.
5. **Porta de passagem NOC/Dev ↔ Lab de Redes** ($x = 0,00\text{ m}, z = -1,20\text{ m}$): Vão de 0,90 m na divisória central, viabilizando trânsito técnico imediato entre os desenvolvedores de software e os analistas de redes.
6. **Porta de passagem Sala de Reunião ↔ Lab de Redes** ($x = +3,00\text{ m}, z = +0,80\text{ m}$): Vão de 0,90 m, permitindo que a diretoria e pesquisadores da Fundação Manguinhos acessem as bancadas do laboratório.

## Arquitetura e presença institucional da universidade

O projeto arquitetônico captura a atmosfera de uma empresa júnior acadêmica em um campus federal litorâneo:
- **Piso e barrado**: Granilite claro com juntas metálicas de 40 cm; barrado em tom verde musgo até 1,20 m com filete escuro superior, padrão do campus da Urca da UFGB.
- **Fachada panorâmica com basculantes**: Duas janelas de alumínio de 3,00 × 1,30 m com peitoril a 1,00 m e basculantes superiores inclinados a -25°, voltadas para a enseada.
- **Paisagem externa da Urca**: Modelagem tridimensional da Baía de Guanabara, Morro da Urca e Pão de Açúcar ([VistaUrca.cs](../../game/scripts/lugares/VistaUrca.cs)) posicionados a 2,3 km sobre o nível do mar, visíveis tanto pelo NOC/Dev quanto pelo Laboratório de Redes.
- **Cultura e cooperação técnica**: Garrafa térmica com aviso "quem tomar o último faz o próximo", caneca do Flamengo, vaso de cacto e suculentas no peitoril, aviso de linha de ônibus "107 → Central / Metrô Botafogo", plaquetas metálicas de patrimônio da universidade, painéis de cooperação da Fundação Manguinhos e horário de plantão (seg-sex 9h-17h).

## Mobiliário e coordenadas para o Godot

O arquivo `planta.json` lista todas as 56 instâncias de modelos do acervo e periféricos integrados às salas.

A planta adota $X$ para a direita e $Z$ apontando para a porta de entrada. A transformação para o sistema de coordenadas do Godot (com origem no centro do conjunto) é:

```text
Godot.X = planta.X - 6.00
Godot.Y = altura_de_apoio
Godot.Z = planta.Z - 3.20
```

A rede interna atende aos dois segmentos de atuação:
- **Rede Guanabara Jr.**: `10.20.4.0/24` (SSID: `GUANABARA-JR`, Gateway: `10.20.4.1`)
- **Rede Lab Fundação Manguinhos**: `10.20.6.0/24` (VLAN 100/200, SSID: `MANGUINHOS-LAB`, Gateway: `10.20.6.1`)
- **Servidores e NAS locais**: `10.20.4.250` (backup Guanabara) e `10.20.6.250` (homologação Fundação)
- **Postos de desenvolvedores**: `10.20.4.10` a `10.20.4.14`
- **Bancadas de redes e monitoramento**: `10.20.6.10` a `10.20.6.15`

## Verificação e reprodução

Para reproduzir os arquivos técnicos:

```sh
python3 ferramentas/gerar_plantas_cenas.py
rsvg-convert docs/guanabara_jr/planta.svg -o docs/guanabara_jr/planta.png
```

Para inspecionar e validar a cena e suas interações no motor de testes:

```sh
godot-mono --path game res://cenas/poc/SalaGuanabaraJr.tscn
```
