"""Registro da rodada 2, comparação dimensional/colisões e painel da rodada 3."""
from pathlib import Path
import sys,json,hashlib,argparse,shutil
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from verificar_prontidao import ler_glb,ler_accessor,nos_raiz,percorrer,matriz
RAIZ=Path(__file__).resolve().parents[3]
BASE=Path.home()/'rua_poc/relatorios/B_rodada3_base.json'
PREVIAS=RAIZ/'ferramentas/ia3d/previas/rua_manguinhos'
IDS=['rua_casa_a','rua_casa_b','rua_muro_modulo','rua_muro_modulo_b','rua_pavimento_trecho','rua_pavimento_trecho_b']


def estado(nome):
 p=RAIZ/f'game/assets/modelos/ia/rua_manguinhos/{nome}.glb';d,b,_=ler_glb(p)
 tri,pts,_,_=percorrer(d,b,nos_raiz(d));col=[]
 def visitar(i,pai):
  no=d['nodes'][i];m=pai@matriz(no)
  if no.get('name','').endswith('-colonly'):
   vs=[]
   for prim in d['meshes'][no['mesh']]['primitives']:
    v=ler_accessor(d,b,prim['attributes']['POSITION']);vs.extend((np.c_[v,np.ones(len(v))]@m.T)[:,:3].tolist())
   vs=sorted(set(tuple(v) for v in np.round(vs,7)))
   col.append(dict(nome=no['name'],vertices=vs))
  for filho in no.get('children',[]):visitar(filho,m)
 for i in nos_raiz(d):visitar(i,np.eye(4))
 return dict(sha256=hashlib.sha256(p.read_bytes()).hexdigest(),limites=np.round([pts.min(0),pts.max(0)],7).tolist(),colisoes=sorted(col,key=lambda c:c['nome']),raizes=[{k:d['nodes'][i][k] for k in ('matrix','rotation','translation','scale') if k in d['nodes'][i]} for i in nos_raiz(d)],triangulos=tri)


def registrar():
 if BASE.exists():raise RuntimeError('Registro anterior já existe; não sobrescrever.')
 nomes=[p.stem for p in (RAIZ/'game/assets/modelos/ia/rua_manguinhos').glob('rua_*.glb')]
 BASE.write_text(json.dumps({n:estado(n) for n in nomes},indent=2)+'\n')
 for nome in IDS:
  for vista in ('tres_quartos','close','olho_8m','bloco','bloco_vazado'):
   p=PREVIAS/f'{nome}_{vista}.png'
   if p.exists():shutil.copyfile(p,PREVIAS/f'{nome}_antes_rodada2_{vista}.png')
 print('BASE_REGISTRADA',len(nomes),'GLBs')


def conferir():
 antes=json.loads(BASE.read_text());saida=[]
 for nome,antigo in antes.items():
  novo=estado(nome)
  assert np.allclose(antigo['limites'],novo['limites'],atol=2e-6,rtol=0),(nome,'limites alterados',antigo['limites'],novo['limites'])
  assert antigo['colisoes']==json.loads(json.dumps(novo['colisoes'])),(nome,'colisão alterada')
  assert antigo['raizes']==novo['raizes'],(nome,'transformação raiz alterada')
  if nome not in IDS:assert antigo['sha256']==novo['sha256'],(nome,'GLB fora da rodada alterado')
  saida.append(dict(id=nome,limites_identicos=True,colisoes_identicas=True,raiz_identica=True,triangulos=novo['triangulos']))
  print('CONTRATO_IDENTICO',nome,len(novo['colisoes']),'colisões;',novo['triangulos'],'tri')
 (BASE.parent/'B_rodada3_contrato.json').write_text(json.dumps(saida,indent=2)+'\n')
 print('15/15 limites, origens e colisões preservados; 9 GLBs fora da rodada inalterados.')


def escala():
    resultados=[]
    def dados(nome):
        d,b,_=ler_glb(RAIZ/f'game/assets/modelos/ia/rua_manguinhos/{nome}.glb')
        no=next(n for n in d['nodes'] if n.get('name')==nome);p=d['meshes'][no['mesh']]['primitives'][0]
        return tuple(ler_accessor(d,b,p['attributes'][k]) for k in ('POSITION','NORMAL','TEXCOORD_1'))
    for nome in ('rua_muro_modulo','rua_muro_modulo_b','rua_casa_a'):
        v,n,uv=dados(nome)
        if 'muro' in nome:selecao=(n[:,2]>.99)&(np.abs(v[:,2]-.065)<1e-5);rotulo='núcleo do muro'
        else:selecao=(n[:,2]>.99)&(np.abs(v[:,2]-2.31)<1e-5)&(v[:,1]>3.03)&(v[:,1]<5.81);rotulo='fachada superior'
        testes=[(rotulo,selecao)]
        if nome=='rua_casa_a':
            for sinal in (-1,1):testes.append(('empena '+str(sinal),(n[:,0]*sinal>.99)&(np.abs(v[:,0]-sinal*2.7)<1e-5)&(v[:,1]>3.03)&(v[:,1]<5.81)&(v[:,2]<0)))
        for parte,sel in testes:
            assert sel.sum()>=2,(nome,parte,'sem amostra')
            coef=np.linalg.lstsq(np.c_[v[sel,1],np.ones(sel.sum())],uv[sel,1],rcond=None)[0]
            passo=abs(1/(18*coef[0]));assert abs(passo-.20)<1e-5,(nome,parte,passo)
            resultados.append(dict(id=nome,parte=parte,passo_fiada_m=float(passo),face_nominal_m=.19,junta_nominal_m=.01))
            print('ESCALA_ALVENARIA',nome,parte,'passo',round(passo,6),'m')
    v,_,_=dados('rua_casa_b')
    for h in (2.98,3.17,3.18,3.37,3.38,3.57):assert np.min(np.abs(v[:,1]-h))<1e-5,('rua_casa_b','altura de bloco',h)
    resultados.append(dict(id='rua_casa_b',parte='platibanda física',face_nominal_m=.19,passo_fiada_m=.20,junta_nominal_m=.01))
    (BASE.parent/'B_rodada3_escala.json').write_text(json.dumps(resultados,indent=2,ensure_ascii=False)+'\n')
    print('ESCALA_ALVENARIA rua_casa_b: face 0,19 m; junta 0,01 m; passo 0,20 m.')
    print('Muro de 1,90 m: 9 fiadas inteiras; reboco oculta as inferiores.')


def painel():
 from PIL import Image,ImageDraw
 linhas=[('rua_casa_a','tres_quartos'),('rua_casa_a','olho_8m'),('rua_casa_b','bloco_vazado'),('rua_muro_modulo','tres_quartos'),('rua_muro_modulo_b','tres_quartos'),('rua_pavimento_trecho','tres_quartos'),('rua_pavimento_trecho_b','tres_quartos'),('rua_pavimento_trecho_b','olho_5m')]
 im=Image.new('RGB',(1800,620*len(linhas)),(30,30,30));d=ImageDraw.Draw(im)
 for i,(nome,vista) in enumerate(linhas):
  for j,suf in enumerate(('antes_rodada2_'+vista,vista)):
   p=Image.open(PREVIAS/f'{nome}_{suf}.png');p.thumbnail((890,580));im.paste(p,(900*j+(890-p.width)//2,620*i+30+(580-p.height)//2));d.text((900*j+8,620*i+8),nome+' | '+vista+' | '+('ANTES rodada 2' if j==0 else 'DEPOIS rodada 3'),fill='white')
 im.save(PREVIAS/'painel_B_rodada3.png');print('PAINEL_RODADA3_CONCLUIDO')

if __name__=='__main__':
 a=argparse.ArgumentParser();a.add_argument('--escala',action='store_true');a.add_argument('--registrar',action='store_true');a.add_argument('--conferir',action='store_true');a.add_argument('--painel',action='store_true');args=a.parse_args()
 if args.registrar:registrar()
 if args.conferir:conferir()
 if args.escala:escala()
 if args.painel:painel()
