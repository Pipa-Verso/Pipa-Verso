import sys,io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding='utf-8',errors='replace')
t=open(sys.argv[1],encoding='utf-8',errors='replace').read()
i=t.find('"result":"'); j=t.find('"}',i)
print(t[i+10:j].replace('\r\n','\n').replace('\n','\n').replace('\\"','"') if i>0 else t[:4000])
