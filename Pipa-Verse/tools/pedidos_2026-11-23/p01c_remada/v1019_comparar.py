import json
exec(open('v1019_pos.py',encoding='utf-8').read())
A=json.load(open('medidas/antes_xl_remar_sai.json'))
def da(f,o): a,b=A[f-1]['pos'][o],A[f]['pos'][o]; return ((a[0]-b[0])**2+(a[1]-b[1])**2)**.5*1000
def dv(f,i): a,b=V1019[f-1][i],V1019[f][i]; return ((a[0]-b[0])**2+(a[1]-b[1])**2)**.5
print("q | tornD ap>v2 | bolaD ap>v2 | tornE ap>v2 | bolaE ap>v2   (* = v2 em contato e pior que aprovado+1)")
tot={k:[0,0] for k in range(4)}
for f in range(1,21):
    cR=V1019[f][2]<=1.0 and V1019[f-1][2]<=1.0; cL=V1019[f][5]<=1.0 and V1019[f-1][5]<=1.0
    row=[]
    for k,(o,i,c) in enumerate((('RightFoot',0,cR),('RightToeBase',1,cR),('LeftFoot',3,cL),('LeftToeBase',4,cL))):
        a=da(f,o); v=dv(f,i); tot[k][0]+=a
        if c: tot[k][1]+=v
        row.append(f"{a:5.1f}>{v:5.1f}{'*' if c and v>a+1 else ' '}{'' if c else '(ar)'}")
    print(f, ' | '.join(row))
print('somas', [(round(a,1),round(b,1)) for a,b in tot.values()])
