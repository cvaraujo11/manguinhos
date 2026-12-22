# Efeitos sonoros e ambientes

Todos os sons em `game/assets/sons/` são sintetizados matematicamente por código, sem amostras de terceiros, licenciados como **CC0 (obra própria)** para uso comercial irrestrito.

| Arquivo | Descrição | Licença | Origem |
|---|---|---|---|
| `tecla.wav` | Digitação no terminal, editor de arquivos e conversa da Cobra | CC0, obra própria | `ferramentas/gerar_sons.py` |
| `clique.wav` | Clique de botões e controles da interface | CC0, obra própria | `ferramentas/gerar_sons.py` |
| `porta.wav` | Porta na troca de cena e interação física com equipamentos (`[E]`) | CC0, obra própria | `ferramentas/gerar_sons.py` |
| `vibracao.wav` | Celular vibrando ao chegar mensagem ou ao abrir/guardar | CC0, obra própria | `ferramentas/gerar_sons.py` |
| `chamado.wav` | Aviso sonoro de chamado novo ou vencido | CC0, obra própria | `ferramentas/gerar_sons.py` |
| `ambiente_quarto.wav` | Ambiente do quarto: ventilador e rua suave de Manguinhos | CC0, obra própria | `ferramentas/gerar_sons.py` |
| `ambiente_grafica.wav` | Ambiente da gráfica: rua pela porta de enrolar, ventilador e copiadora | CC0, obra própria | `ferramentas/gerar_sons.py` |
| `ambiente_laboratorio.wav` | Ambiente do laboratório: ar-condicionado, coolers e rua distante do Centro | CC0, obra própria | `ferramentas/gerar_sons.py` |
| `bairro_transito.wav` | Passagens de veículos, motor e pneus | CC0, obra própria | `ferramentas/gerar_bairro.py` |
| `bairro_conversas.wav` | Murmúrio de vozes por síntese de formantes, sem palavras | CC0, obra própria | `ferramentas/gerar_bairro.py` |
| `bairro_passaros.wav` | Chamados de pássaros pela manhã | CC0, obra própria | `ferramentas/gerar_bairro.py` |
| `bairro_comercio.wav` | Sineta, passos e manuseio de pacotes | CC0, obra própria | `ferramentas/gerar_bairro.py` |
| `bairro_radio.wav` | Frase instrumental original de cordas e chocalho | CC0, obra própria | `ferramentas/gerar_bairro.py` |
| `bairro_tv.wav` | Vozes sintéticas e vinheta original de televisão | CC0, obra própria | `ferramentas/gerar_bairro.py` |
| `bairro_grilos.wav` | Dois cantos intercalados de grilos | CC0, obra própria | `ferramentas/gerar_bairro.py` |

Para recriar apenas as sete faixas do bairro, execute `python3 ferramentas/gerar_bairro.py` na raiz. Os arquivos mono usam PCM de 16 bits a 22.050 Hz. Mantenha a importação em repetição contínua no Godot.

## Equipamentos e MouriscoOS

As dez faixas abaixo são criações próprias CC0. Execute `python3 ferramentas/gerar_equipamentos.py` na raiz para reproduzir os WAV. O gerador reutiliza a síntese em Python das outras faixas, sem bibliotecas externas.

| Arquivos | Uso |
|---|---|
| `ventoinha.wav`, `servidor.wav` | Fluxo de ar e harmônicos de rotação distintos, em repetição |
| `encaixe.wav`, `desencaixe.wav` | Atrito e trava do conector de rede em ordens diferentes |
| `impressao.wav`, `atolamento.wav` | Roletes e papel saindo ou sequência curta de travamento |
| `disco_falhando.wav` | Estalos intermitentes do HD antigo do PC 05, em repetição |
| `mourisco_inicio.wav`, `mourisco_sucesso.wav`, `mourisco_falha.wav` | Motivo de entrada em sol maior, confirmação ascendente e recusa descendente |
