# Peças de IA da Guanabara Jr.

FLUX.1-schnell → TRELLIS-image-large no Colab L4; Blender 5.2 local. Não integra a cena. Prompts e seeds finais estão em `entradas/prompts.json`; ajustes e reparos locais, em `ajustes_finais.json`.

1. **Preparar:** `colab usage`, `colab new -s ia3d-sol --gpu L4`, `python3 ferramentas/ia3d/lancar_colab.py preparar_colab.py`. Aguarde `/content/preparacao_ok`; rode `colab restart-kernel -s ia3d-sol` antes das inferências. Dependências efetivas em `ambiente_requirements.txt`.
2. **Imagens:** `python3 ferramentas/ia3d/lancar_colab.py gerar_imagens.py`. Aguarde `/content/ia3d/imagens_ok`. São três candidatas 768 × 768 por peça. Para reproduzir as escolhas, envie `entradas/prompts.json` como `/content/ia3d/escolhas.json`. Para escolher outra, use `selecionar_imagem.py <peça> <seed> '<motivo>'`, que baixa o PNG e atualiza o manifesto.
3. **3D:** `python3 ferramentas/ia3d/lancar_colab.py lote_3d.py`. Aguarde `lote_3d_ok`; cada peça tem até duas tentativas. `repetir_3d.py <peças>` permite a segunda tentativa visual sem fazer terceira. Empacote com `lancar_colab.py empacotar_brutos.py` (use `--com-repeticoes` se iniciou repetições), baixe `/content/ia3d_brutos.tar.gz` para `/tmp/ia3d-bruto/` e desligue: `colab stop -s ia3d-sol`. Confirme com `colab sessions` e `colab usage`.
4. **Finalizar:** extraia o pacote em `/tmp/ia3d-bruto/rodada/` e rode `python3 ferramentas/ia3d/finalizar_lote.py`. Usa Xvfb/Mesa, EEVEE 800 × 800, duas vistas de cada variante, textura 1024 × 1024, metálico zero e origem central na base. A altura define a escala uniforme. Aceita `--somente <peças>`; requer Pillow no `python3` local.
5. **Verificar:** `python3 ferramentas/ia3d/verificar_entregas.py` valida os GLBs e monta comparações lado a lado. Após registrar a avaliação em `avaliacao_visual.json`, `documentar_entrega.py` atualiza licenças e relatório, consultando o saldo e confirmando a sessão encerrada.

Consulte `colab usage` a cada peça. `vigiar_consumo.py` monitora o limite de 55 unidades; nunca deixe a VM ligada durante pausas longas. Se o CLI perder conexão, confira logs e arquivos em `/content` antes de repetir um job.

O espelho público do FLUX tem os sete pesos idênticos por SHA-256 ao original; a carga usa NF4. O TRELLIS exporta RGB do decodificador de malha para UV com Open3D/xatlas, sem os renderizadores opcionais Gaussian/Octree. Revisões, licenças e hashes estão em `entradas/proveniencia_flux.json` e `game/assets/modelos/ia/LICENCAS.md`.

Para reproduzir a quarta candidata do gabinete selecionado, execute também `python3 ferramentas/ia3d/lancar_colab.py gerar_extras.py` após as imagens iniciais. O arquivo `extras.json` contém os três prompts adicionais; as extras da cadeira e do ventilador foram descartadas. Dependências locais: Pillow e NumPy. A segunda rodada tem ambiente registrado em `ambiente_rodada2.txt`.

Os reparos ficam explícitos nos ajustes: corte de piso gerado, suporte tubular da prancheta, branco uniforme e vãos do encosto da cadeira, traseira e canaleta do quadro, azul-marinho da mochila e realce da textura colorida da caixa de som. Não há emissão de LED. Nenhum reparo altera os scripts ou a cena do jogo. Brutos e candidatas descartadas permanecem fora do repositório. O ventilador foi reprovado visualmente após duas tentativas; seus GLBs são apenas uma referência para comparação.
