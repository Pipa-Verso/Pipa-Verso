def ler(arq):
    P=[];cur=None
    for l in open(arq,encoding='latin-1'):
        c=l.split()
        if not c or c[0].startswith('#'): continue
        if c[0]=='P': cur={'tipo':c[2],'y':float(c[3]),'v':[],'t':[],'a':[]}; P.append(cur)
        elif c[0]=='v': cur['v'].append((float(c[1]),float(c[2])))
        elif c[0]=='t': cur['t'].append(tuple(map(int,c[1:])))
        elif c[0]=='a': cur['a'].append(tuple(map(int,c[1:])))
    return P
