"""Quarta e última candidata para três peças: formas mais simples e vãos maiores."""
import json
from pathlib import Path
import torch
from PIL import Image,ImageDraw
from gerar_imagens import RAIZ,MODELO,FONTE,REVISAO,conferir_pesos,carregar_pipeline

if __name__=='__main__':
    conferir_pesos()
    extras=json.loads(Path('/content/extras.json').read_text())
    pipeline=carregar_pipeline()
    registros={}
    painel=Image.new('RGB',(1152,414),'white')
    desenho=ImageDraw.Draw(painel)
    for i,(nome,extra) in enumerate(extras.items()):
        pasta=RAIZ/nome
        pasta.mkdir(exist_ok=True)
        destino=pasta/f'candidata_{extra["seed"]}.png'
        if not destino.exists():
            imagem=pipeline(prompt=extra['prompt'],height=768,width=768,guidance_scale=0.0,
                num_inference_steps=4,max_sequence_length=256,
                generator=torch.Generator('cpu').manual_seed(extra['seed'])).images[0]
            imagem.save(destino)
        registros[nome]={'prompt':extra['prompt'],'seed':extra['seed'],'modelo':MODELO,
            'fonte_pesos':FONTE,'revisao_fonte':REVISAO,'quantizacao_transformador':'NF4 bitsandbytes',
            'passos':4,'guidance_scale':0.0,'resolucao':[768,768],
            'arquivo':str(destino),'arquivo_local':f'ferramentas/ia3d/entradas/{nome}.png'}
        painel.paste(Image.open(destino).resize((384,384)),(i*384,30))
        desenho.text((i*384+8,8),f'{nome} — {extra["seed"]}',fill='black')
        (RAIZ/'extras_geradas.json').write_text(json.dumps(registros,indent=2,ensure_ascii=False))
        print('IMAGENS_CONCLUIDAS',nome,'quarta_candidata',flush=True)
    painel.save(RAIZ/'extras.png')
    (RAIZ/'extras_ok').touch()
