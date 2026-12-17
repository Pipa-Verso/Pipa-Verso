# Agrupa os prédios em tipos novos (só lê medidas_predios.tsv) e grava a lista em JSON + tabela markdown.
import json, os
B=os.path.dirname(os.path.abspath(__file__))
pasta={'Predio_':'PrediosCentro/Reais/','T31_':'PrediosCentro/T31/','Predio1':'CasasNovas/'}
TIPOS={
 'A':'Sobrado comercial (térreo loja com porta de aço + 1–3 pav. residência, platibanda)',
 'B':'Predinho residencial de 5 pav. sem elevador (reboco pintado, janela de correr, caixa d\'água sobre a laje)',
 'C':'Prédio misto 6–7 pav. (lojas no térreo com marquise, sacadas pequenas, reboco + faixa de pastilha)',
 'D':'Residencial 8 pav. (pastilha, sacadas com guarda-corpo, casa de máquinas + caixa d\'água)',
 'E':'Residencial 9–10 pav. (pilotis/portaria, sacadas alternadas, pastilha + reboco)',
 'F':'Comercial/escritórios 11–12 pav. (janelas em fita de alumínio, peitoril em pastilha, térreo com lojas)',
 'G':'Edifício alto residencial 13–19 pav. (torre com sacadas, coroamento, caixa d\'água)',
 'H':'Edifício comercial alto 20–30 pav. (fachada de vidro com brises, embasamento de lojas)',
 'I':'Comercial baixo e largo 1–3 pav. (loja/galeria de rua, várias portas de aço, letreiros)',
 'J':'Conjunto residencial em lâmina (bloco comprido 6–10 pav., circulação aberta, caixa d\'água dupla)',
}
def tipo(l,p,h):
    big=max(l,p)
    if h<=14.5: return 'I' if l*p>=600 else 'A'
    if h>60: return 'H'
    if h>36: return 'G'
    if h>32: return 'F'
    if big>=30: return 'J'
    if h<=17: return 'B'
    if h<=23: return 'C'
    if h<=26: return 'D'
    return 'E'
alvo={'A':'2–3 mil','B':'2,5–3,5 mil','C':'3–4,5 mil','D':'3,5–5 mil','E':'4–5,5 mil','F':'4–6 mil','G':'5–7 mil','H':'6–8 mil','I':'2–3,5 mil','J':'5–8 mil'}
rows=[]
for l in open(os.path.join(B,'medidas_predios.tsv'),encoding='utf-8'):
    n,lx,lz,h,t,m=l.rstrip().split('\t'); lx,lz,h=float(lx),float(lz),float(h)
    sub=next((v for k,v in pasta.items() if n.startswith(k)),'PrediosCentro/')
    rows.append(dict(arq=n,pasta=sub,larg=lx,prof=lz,alt=h,andares=max(1,round((h-1.4)/3.0)),tri=int(t),mats=int(m),tipo=tipo(lx,lz,h)))
json.dump(dict(tipos=TIPOS,alvo=alvo,predios=rows),open(os.path.join(B,'predios_lista.json'),'w',encoding='utf-8'),ensure_ascii=False,indent=1)
from collections import Counter
c=Counter(r['tipo'] for r in rows); print(c, sum(r['tri'] for r in rows))
