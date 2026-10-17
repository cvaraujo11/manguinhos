"""Atualiza licenças e relatório usando GLBs validados e avaliação visual registrada."""
from pathlib import Path
import json
import re
import subprocess

PASTA=Path(__file__).resolve().parent
REPO=PASTA.parents[1]
DESTINO=REPO/'game/assets/modelos/ia'


def medida(valores):
    return ' × '.join(f'{v:.3f}'.replace('.',',') for v in valores)


def executar():
    validacao=json.loads((PASTA/'previas/validacao.json').read_text())
    prompts=json.loads((PASTA/'entradas/prompts.json').read_text())
    avaliacao=json.loads((PASTA/'avaliacao_visual.json').read_text())
    uso=subprocess.run(['colab','usage'],capture_output=True,text=True,check=True).stdout
    sessoes=subprocess.run(['colab','sessions'],capture_output=True,text=True,check=True).stdout
    assert 'ia3d-sol' not in sessoes, 'A sessão de produção continua ligada'
    saldo=float(re.search(r'Current balance:\s*([\d.]+)',uso).group(1))
    ativas=int(re.search(r'Active assignments:\s*(\d+)',uso).group(1))
    assert ativas==0, 'Há sessões ativas; conferir antes de declarar encerramento'
    consumo={'saldo_inicial':198.50,'saldo_final':saldo,'gasto':round(198.50-saldo,2),
        'teto':60,'gpu':'L4','sessao_producao_encerrada':True,'sessoes_ativas':ativas,
        'nota_medicao':'Diferença global do saldo: inclui uma sessão externa chamada cache, não criada nem alterada por esta tarefa. Não é possível isolar seu consumo pela leitura global do CLI.',
        'saida_sessions':sessoes.strip(),'saida_usage':uso.strip()}
    (PASTA/'consumo_final.json').write_text(json.dumps(consumo,indent=2,ensure_ascii=False))
    licencas=['# Licenças e proveniência das peças de IA','',
        'Produção em 17/10/2026, branch `ia3d-pecas`. As duas variantes de cada peça compartilham a mesma geometria e proveniência. Nenhuma peça usa Hunyuan. Não foram redistribuídos pesos de modelos.', '',
        'Fontes: [FLUX.1-schnell — Apache 2.0](https://huggingface.co/black-forest-labs/FLUX.1-schnell), [TRELLIS — MIT](https://github.com/microsoft/TRELLIS/blob/main/LICENSE), [pesos TRELLIS — MIT](https://huggingface.co/microsoft/TRELLIS-image-large), [FlexiCubes — Apache 2.0](https://github.com/MaxtirError/FlexiCubes/blob/815e075a2a400d06c48d94c347674344ed6ae5c5/LICENSE.txt).', '',
        'O FLUX foi baixado do espelho público `Niansuh/FLUX.1-schnell`, revisão `e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5`: sete arquivos de pesos idênticos por SHA-256 ao original, conforme `ferramentas/ia3d/entradas/proveniencia_flux.json`. Quantização NF4 feita durante a carga. O scheduler usa o mesmo conteúdo do espelho, cujo nome legado é `config.json`.', '',
        'TRELLIS: código `442aa1e1afb9014e80681d3bf604e8d728a86ee7`; pesos `25e0d31ffbebe4b5a97464dd851910efc3002d96`. A textura vem das cores RGB do decodificador de malha, transferidas para UV por rotina própria com Open3D/xatlas. Não foram usados os renderizadores opcionais Gaussian/Octree. As licenças acima são dos modelos e ferramentas; este registro não declara os assets como CC0.', '',
        'Medidas reais em L × A × P; escala uniforme pela altura. Contagem de triângulos no GLB final. A versão estilizada limita cada textura a 12 cores, sem dithering.', '',
        'Acabamento local registrado em `ajustes_finais.json`: cortes de chão, suporte da prancheta, vãos e branco da cadeira, aparamento da traseira e canaleta do quadro, azul-marinho da mochila e realce do anel colorido da caixa de som. As malhas geradas por IA foram preservadas como base dos reparos. “Só para prova” indica restrição de licença; a avaliação artística está no relatório. O ventilador tem licença permissiva, mas foi reprovado visualmente.', '',
        '| Peça (vale para original e estilizada) | Modelo de imagem / licença | Modelo 3D / licença | Seed imagem / 3D | Faces | Medidas finais (m) | Só para prova | Prompt exato |',
        '|---|---|---|---|---:|---|---|---|']
    relatorio=['# Entrega — oito peças da Guanabara Jr.','',
        'Sem integração na cena, sem build .NET, sem execução do Godot e sem operações Git de alteração de histórico. Modelos produzidos no Colab L4 e finalizados no Blender 5.2.2.', '',
        '| Peça | Modelo 3D | Faces | Medidas finais L × A × P (m) | Avaliação | Problemas visíveis |',
        '|---|---|---:|---|---|---|']
    for nome,prompt in prompts.items():
        visual=avaliacao[nome]
        if nome not in validacao:
            relatorio.append(f'| {nome} | TRELLIS (sem entrega) | — | — | Falhou | {visual["problemas"]} |')
            continue
        dados=validacao[nome]['original']
        geracao=json.loads((PASTA/f'previas/{nome}_geracao.json').read_text())
        licencas.append(f'| `{nome}.glb` / `{nome}_estilizada.glb` | black-forest-labs/FLUX.1-schnell / Apache 2.0 | microsoft/TRELLIS-image-large / MIT | {prompt["seed"]} / {geracao["seed_3d"]} | {dados["faces"]} | {medida(dados["medidas_lap_m"])} | Não | {prompt["prompt"].replace("|","/")} |')
        relatorio.append(f'| {nome} | TRELLIS-image-large | {dados["faces"]} | {medida(dados["medidas_lap_m"])} | {visual["boa"]} | {visual["problemas"]} |')
    relatorio.extend(['',f'Consumo global observado: **{consumo["gasto"]:.2f} unidades**; saldo inicial **198,50**, saldo final **{saldo:.2f}**. {consumo["nota_medicao"]} Apenas L4; nenhuma A100 ou Hunyuan. As duas sessões de produção `ia3d-sol` foram desligadas. Consulta final: **zero sessões ativas**, `colab sessions`: `{sessoes.strip()}`.', '',
        'Ocorrências e soluções:', '',
        '1. Colab trouxe Python 3.13/CUDA 13. O ambiente isolado usou Python 3.11, Torch 2.6/CUDA 12.4, Transformers 4.49 e Diffusers 0.35.2; kernel reiniciado após instalar.',
        '2. O download oficial do FLUX retornou 401 sem aceite/token. O espelho público foi verificado pelos SHA-256 dos sete pesos. A tentativa int8 falhou em `.to()`; NF4 resolveu. O nome legado do arquivo do scheduler exigiu carregamento explícito.',
        '3. Pacotes de compilação CUDA 12.4 não estavam disponíveis no Colab. A exportação própria por RGB da malha dispensou compilação e renderizadores opcionais com restrições comerciais. TRELLIS permaneceu como gerador 3D.',
        '4. Foram geradas 27 candidatas e 13 reconstruções: no máximo quatro imagens e duas tentativas 3D por peça. As segundas tentativas de carteira, cadeira, quadro e ventilador pioraram; a primeira foi preservada. O gabinete usa a segunda. Reparos locais corrigiram suporte da prancheta, encosto da cadeira e espessura/canaleta do quadro. O ventilador continuou ruim após duas tentativas: não recomendar integração.',
        '5. O CLI perdeu conexões durante diagnósticos. Jobs e resultados foram mantidos em `/content`; os arquivos foram conferidos antes de repetir. Downloads incompletos exigiram escrita atômica do GLB antes de baixar. O EEVEE local precisou de Xvfb e renderização Mesa por software. O importador usa rotação quaternion: foi necessário mudar para Euler antes de aplicar os giros de frente.', '',
        'Arquivos: 16 GLBs em `game/assets/modelos/ia/`, `LICENCAS.md`, oito imagens escolhidas e `prompts.json` em `entradas/`, 32 renders de 800 × 800, 16 comparações e um mosaico em `previas/`, scripts reexecutáveis, LEIAME, ambientes congelados e registros de consumo em `ferramentas/ia3d/`. As 27 candidatas, 13 GLBs brutos e logs ficam em `/tmp/ia3d-bruto/`, nos pacotes `ia3d_brutos.tar.gz` e `ia3d_brutos_rodada2.tar.gz` e na pasta extraída `rodada/`. Exceção aos caminhos do pedido: uma instrução obrigatória do ambiente exigiu Callboard, que criou `backlog.md` via ferramenta; nenhuma lista foi editada manualmente.', '',
        'Verificação: `previas/validacao.json` confere teto de 10 mil triângulos, textura 1024 × 1024, paleta de até 12 cores, metálico zero explícito, escala aplicada e base centralizada no chão. As prévias são EEVEE 800 × 800 de frente e três quartos; cada comparação coloca as duas variantes lado a lado.', '',
        avaliacao['_recomendacao'],''])
    (DESTINO/'LICENCAS.md').write_text('\n'.join(licencas)+'\n')
    (PASTA/'RELATORIO.md').write_text('\n'.join(relatorio))
    print(json.dumps(consumo,indent=2,ensure_ascii=False))


if __name__=='__main__':
    executar()
