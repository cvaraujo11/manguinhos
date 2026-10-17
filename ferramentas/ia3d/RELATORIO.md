# Entrega — oito peças da Guanabara Jr.

Sem integração na cena, sem build .NET, sem execução do Godot e sem operações Git de alteração de histórico. Modelos produzidos no Colab L4 e finalizados no Blender 5.2.2.

| Peça | Modelo 3D | Faces | Medidas finais L × A × P (m) | Avaliação | Problemas visíveis |
|---|---|---:|---|---|---|
| carteira_formica | TRELLIS-image-large | 5606 | 0,606 × 0,800 × 0,690 | Boa com reparo | Encosto ondulado; suporte tubular da prancheta acrescentado localmente. |
| cadeira_plastico | TRELLIS-image-large | 5402 | 0,556 × 0,800 × 0,527 | Utilizável com ressalvas | Braços e bordas ondulados; três vãos do encosto abertos localmente. Evitar primeiro plano. |
| quadro_verde | TRELLIS-image-large | 3038 | 1,684 × 1,000 × 0,100 | Boa com reparo | Moldura com manchas; traseira aparada e canaleta acrescentada. Profundidade final de 0,10 m inclui canaleta. |
| gabinete_bege | TRELLIS-image-large | 5500 | 0,198 × 0,420 × 0,588 | Utilizável com ressalvas | Gabinete profundo demais (0,588 m); drive e botão pouco definidos. Evitar primeiro plano. |
| mochila | TRELLIS-image-large | 5500 | 0,337 × 0,420 × 0,233 | Boa para plano médio | Zíper e alças simplificados; cor azul recuperada no acabamento. |
| espada_sao_jorge | TRELLIS-image-large | 6499 | 0,599 × 0,900 × 0,585 | Boa | Folhas largas, lembrando agave, e volume maior que a referência; estilizada cria manchas de camuflagem. |
| ventilador_coluna | TRELLIS-image-large | 8000 | 0,694 × 1,300 × 0,501 | Reprovada após duas tentativas | Grade virou disco opaco irregular e cabeça ficou grande demais. GLBs retidos para comparação; não recomendar integração. |
| caixa_som_festa | TRELLIS-image-large | 5500 | 0,348 × 0,600 × 0,288 | Boa | Anel colorido pintado na textura, sem emissão de luz; detalhes finos simplificados. |

Consumo global observado: **2.26 unidades**; saldo inicial **198,50**, saldo final **196.24**. Diferença global do saldo: inclui uma sessão externa chamada cache, não criada nem alterada por esta tarefa. Não é possível isolar seu consumo pela leitura global do CLI. Apenas L4; nenhuma A100 ou Hunyuan. As duas sessões de produção `ia3d-sol` foram desligadas. Consulta final: **zero sessões ativas**, `colab sessions`: `[colab] No active sessions found on server.`.

Ocorrências e soluções:

1. Colab trouxe Python 3.13/CUDA 13. O ambiente isolado usou Python 3.11, Torch 2.6/CUDA 12.4, Transformers 4.49 e Diffusers 0.35.2; kernel reiniciado após instalar.
2. O download oficial do FLUX retornou 401 sem aceite/token. O espelho público foi verificado pelos SHA-256 dos sete pesos. A tentativa int8 falhou em `.to()`; NF4 resolveu. O nome legado do arquivo do scheduler exigiu carregamento explícito.
3. Pacotes de compilação CUDA 12.4 não estavam disponíveis no Colab. A exportação própria por RGB da malha dispensou compilação e renderizadores opcionais com restrições comerciais. TRELLIS permaneceu como gerador 3D.
4. Foram geradas 27 candidatas e 13 reconstruções: no máximo quatro imagens e duas tentativas 3D por peça. As segundas tentativas de carteira, cadeira, quadro e ventilador pioraram; a primeira foi preservada. O gabinete usa a segunda. Reparos locais corrigiram suporte da prancheta, encosto da cadeira e espessura/canaleta do quadro. O ventilador continuou ruim após duas tentativas: não recomendar integração.
5. O CLI perdeu conexões durante diagnósticos. Jobs e resultados foram mantidos em `/content`; os arquivos foram conferidos antes de repetir. Downloads incompletos exigiram escrita atômica do GLB antes de baixar. O EEVEE local precisou de Xvfb e renderização Mesa por software. O importador usa rotação quaternion: foi necessário mudar para Euler antes de aplicar os giros de frente.

Arquivos: 16 GLBs em `game/assets/modelos/ia/`, `LICENCAS.md`, oito imagens escolhidas e `prompts.json` em `entradas/`, 32 renders de 800 × 800, 16 comparações e um mosaico em `previas/`, scripts reexecutáveis, LEIAME, ambientes congelados e registros de consumo em `ferramentas/ia3d/`. As 27 candidatas, 13 GLBs brutos e logs ficam em `/tmp/ia3d-bruto/`, nos pacotes `ia3d_brutos.tar.gz` e `ia3d_brutos_rodada2.tar.gz` e na pasta extraída `rodada/`. Exceção aos caminhos do pedido: uma instrução obrigatória do ambiente exigiu Callboard, que criou `backlog.md` via ferramenta; nenhuma lista foi editada manualmente.

Verificação: `previas/validacao.json` confere teto de 10 mil triângulos, textura 1024 × 1024, paleta de até 12 cores, metálico zero explícito, escala aplicada e base centralizada no chão. As prévias são EEVEE 800 × 800 de frente e três quartos; cada comparação coloca as duas variantes lado a lado.

Recomendação: a variante estilizada aproxima as cores do Kenney, sobretudo no quadro e no gabinete, mas ainda destoa pela geometria orgânica, ondulações e manchas da iluminação incorporada à textura. A cadeira já usa uma cor uniforme, portanto as duas variantes são visualmente iguais. Preferir a textura original da planta: a quantização parece camuflagem. Carteira, mochila e caixa de som servem para plano médio, com as ressalvas da tabela. Não integrar o ventilador. A redução para 12 cores, sozinha, não garante unidade visual com o Kenney.
