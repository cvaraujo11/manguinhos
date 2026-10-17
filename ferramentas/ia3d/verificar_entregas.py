"""Verifica os GLBs exportados e monta comparações das variantes."""
from pathlib import Path
import io
import hashlib
import json
import struct
import numpy as np
from PIL import Image, ImageDraw, ImageFont

REPO = Path(__file__).resolve().parents[2]
MODELOS = REPO / 'game/assets/modelos/ia'
PREVIAS = Path(__file__).with_name('previas')


def ler_glb(caminho):
    bruto = caminho.read_bytes()
    magic,versao,tamanho = struct.unpack_from('<III',bruto)
    assert magic==0x46546c67 and versao==2 and tamanho==len(bruto)
    cursor=12
    documento=buffer=None
    while cursor<len(bruto):
        tamanho,tipo=struct.unpack_from('<II',bruto,cursor)
        trecho=bruto[cursor+8:cursor+8+tamanho]
        if tipo==0x4e4f534a:
            documento=json.loads(trecho)
        if tipo==0x004e4942:
            buffer=trecho
        cursor+=8+tamanho
    assert documento is not None and buffer is not None
    return documento,buffer


def verificar(caminho):
    doc,buffer=ler_glb(caminho)
    faces=0
    for malha in doc['meshes']:
        for primitiva in malha['primitives']:
            assert primitiva.get('mode',4)==4
            faces+=doc['accessors'][primitiva['indices']]['count']//3
            assert 'TEXCOORD_0' in primitiva['attributes']
    assert 0<faces<=10000
    for mat in doc['materials']:
        pbr=mat['pbrMetallicRoughness']
        assert pbr.get('metallicFactor',1)==0, 'Metálico não zerado'
        assert 'baseColorTexture' in pbr
    contagens=[]
    for imagem in doc['images']:
        vista=doc['bufferViews'][imagem['bufferView']]
        inicio=vista.get('byteOffset',0)
        img=Image.open(io.BytesIO(buffer[inicio:inicio+vista['byteLength']])).convert('RGB')
        assert img.size==(1024,1024)
        cores=img.getcolors(13)
        if '_estilizada' in caminho.stem:
            assert cores and len(cores)<=12, 'Paleta acima de 12 cores'
        contagens.append(len(cores) if cores else '>13')
    # Os meshes possuem posições em glTF y-up. O único objeto deve conservar
    # transformações identidade e base no chão; sem câmeras/luzes do estúdio.
    assert len(doc['meshes'])==1
    assert not doc.get('cameras')
    assert not doc.get('animations')
    for no in doc['nodes']:
        assert 'matrix' not in no
        assert np.allclose(no.get('translation',[0,0,0]),0,atol=1e-5)
        assert np.allclose(no.get('scale',[1,1,1]),1,atol=1e-5)
        assert np.allclose(no.get('rotation',[0,0,0,1]),[0,0,0,1],atol=1e-5)
    primitivas=doc['meshes'][0]['primitives']
    acessores=[doc['accessors'][p['attributes']['POSITION']] for p in primitivas]
    minimo=np.min([a['min'] for a in acessores],axis=0)
    maximo=np.max([a['max'] for a in acessores],axis=0)
    assert abs(minimo[1])<1e-5
    assert abs(minimo[0]+maximo[0])<1e-5
    assert abs(minimo[2]+maximo[2])<1e-5
    return {'faces':faces,'textura':[1024,1024],'cores_texturas':contagens,
        'medidas_lap_m':np.round((maximo-minimo)[[0,1,2]],5).tolist(),
        'bytes':caminho.stat().st_size,'metalico':0.0,'base_y_gltf':float(minimo[1])}


def comparar(nome):
    fonte=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',22)
    for angulo in ['frente','tres_quartos']:
        painel=Image.new('RGB',(1600,840),'#dedede')
        desenho=ImageDraw.Draw(painel)
        for x,variante,rotulo in [(0,'original','Textura original'),(800,'estilizada','Paleta de até 12 cores')]:
            img=Image.open(PREVIAS/f'{nome}_{variante}_{angulo}.png')
            assert img.size==(800,800)
            painel.paste(img.convert('RGB'),(x,40))
            desenho.text((x+20,9),f'{nome} — {rotulo}',fill='#242424',font=fonte)
        painel.save(PREVIAS/f'{nome}_comparacao_{angulo}.png')


if __name__=='__main__':
    pecas=json.loads(Path(__file__).with_name('pecas.json').read_text())
    resultado={}
    ajustes=json.loads(Path(__file__).with_name('ajustes_finais.json').read_text())
    prompts=json.loads(Path(__file__).with_name('entradas').joinpath('prompts.json').read_text())
    for nome in pecas:
        if not (MODELOS/f'{nome}.glb').exists():
            continue
        resultado[nome]={}
        for sufixo in ['','_estilizada']:
            resultado[nome]['estilizada' if sufixo else 'original']=verificar(MODELOS/f'{nome}{sufixo}.glb')
        original=resultado[nome]['original']
        estilizada=resultado[nome]['estilizada']
        assert original['faces']==estilizada['faces']
        assert np.allclose(original['medidas_lap_m'],estilizada['medidas_lap_m'])
        dados=json.loads((PREVIAS/f'{nome}_dados.json').read_text())
        assert dados['faces']==original['faces']
        assert np.allclose(dados['medidas_lap_m'],original['medidas_lap_m'],atol=1e-5)
        bruto=Path('/tmp/ia3d-bruto/rodada/ia3d')/nome/f'original_{ajustes[nome]["tentativa"]}.glb'
        assert hashlib.sha256(bruto.read_bytes()).hexdigest()==dados['sha256_entrada']
        geracao=json.loads((PREVIAS/f'{nome}_geracao.json').read_text())
        for campo in ['seed','prompt']:
            assert prompts[nome][campo]==geracao['entrada'][campo],(nome,campo)
        escolhida=Path(__file__).with_name('entradas')/f'{nome}.png'
        fonte=bruto.parent/f'candidata_{prompts[nome]["seed"]}.png'
        assert hashlib.sha256(escolhida.read_bytes()).digest()==hashlib.sha256(fonte.read_bytes()).digest()
        assert abs(resultado[nome]['original']['medidas_lap_m'][1]-pecas[nome]['altura'])<1e-4
        comparar(nome)
    assert len(resultado)==len(pecas),'Entrega incompleta'
    (PREVIAS/'validacao.json').write_text(json.dumps(resultado,indent=2,ensure_ascii=False))
    if resultado:
        nomes=list(resultado)
        linhas=(len(nomes)+1)//2
        geral=Image.new('RGB',(1600,linhas*420+48),'#dedede')
        desenho=ImageDraw.Draw(geral)
        fonte=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',24)
        desenho.text((20,10),'Original à esquerda | Estilizada à direita — prévias EEVEE',fill='#242424',font=fonte)
        for indice,nome in enumerate(nomes):
            img=Image.open(PREVIAS/f'{nome}_comparacao_tres_quartos.png').resize((800,420),Image.Resampling.LANCZOS)
            geral.paste(img,((indice%2)*800,(indice//2)*420+48))
        geral.save(PREVIAS/'visao_geral.png')
    print(json.dumps(resultado,indent=2,ensure_ascii=False))
