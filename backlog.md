- [x] Cache do pipeline IA 3D no Google Drive (venv + pesos TRELLIS + FLUX), após o worker ia3d terminar <!-- id:B-v9aj by:claude at:2026-10-17T02:51 done:2026-10-17T10:42 done-by:claude -->
  Drive tem 2 TB (usuário). Cabe tudo, inclusive FLUX. Plano: colab new L4 -> drivemount -> instalar como em ferramentas/ia3d -> tar de /content/ia3d-env + HF cache para Drive/manguinhos-ia3d/ -> testar restauração numa VM nova e medir tempo -> colab stop. Não tocar na VM ia3d-sol do worker.
  Medido: ambiente do zero leva ~4 min (venv 46s, FLUX 91s, TRELLIS 8s, DINOv2 25s, u2net 60s; 44 GB). Cache no Drive não compensa. drivemount falhou 3x; rclone gdrive: funciona. Registrado em pipeline.md seção 5.
  Medido: não compensa (4 min do zero). Registrado no pipeline.md §5.
- [x] Mover finalizar_blender.py para rodar na VM do Colab (Cycles GPU), após o worker ia3d terminar <!-- id:B-v4o2 by:claude at:2026-10-17T03:37 done:2026-10-17T10:42 done-by:claude -->
  Avaliação do usuário (17/10): peças realistas de IA destoam do Kenney na POC. Próximo passo de direção de arte: substituir o Kenney pela mesma linha realista (ou testar a variante _estilizada).
  Feito: Blender 5.2 na VM, Cycles OptiX, 8-15 s por peça. pipeline.md §5b.
- [x] Refazer a samambaia_vaso do laboratório (procedural ficou jiboia de folhas planas) e reforçar o desenho do quadro_branco <!-- id:B-ja05 by:claude at:2026-10-17T12:39 done:2026-10-17T13:40 done-by:claude -->
- [x] Reforçar o desenho de marcador do quadro_branco do laboratório (fraco para ler de longe) <!-- id:B-omu7 by:claude at:2026-10-17T13:40 done:2026-10-17T16:06 done-by:claude -->
- [x] Antes da demo pública (M6): tirar ou trocar pôsteres de bandas e bandeira do Botafogo (só para prova) e fazer o publicar_itch.sh recusar build pública com eles <!-- id:B-nnmt by:claude at:2026-10-17T13:59 done:2026-10-17T16:24 done-by:claude -->
  publicar_itch.sh --publica já recusa build com as peças (referência no código ou arquivo em game/assets), main 2bb47b4. Falta tirar ou trocar as peças antes do M6.
  Feito em m4-dia (commit acima): peças trocadas por fictícias e removidas do repo; --publica não recusa mais. Falta confirmar os nomes provisórios (nomes_ficticios.json).
