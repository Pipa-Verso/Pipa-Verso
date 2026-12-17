import json,subprocess,ipaddress,pathlib
n=json.loads(subprocess.check_output(['docker','network','inspect','pvqa1512_default']))[0]
assert n['Internal'] and len(n['Containers'])==2
g=ipaddress.ip_address(n['IPAM']['Config'][0]['Gateway'])
assert g.is_private and not g.is_unspecified
p=pathlib.Path('teste.yml')
if 'URL_SIMULACAO' not in p.read_text():
    with p.open('a') as f:f.write('    - "URL_SIMULACAO=http://'+str(g)+':7771"\n')
p=pathlib.Path('voo.py')
p.write_text(p.read_text().replace('127.0.0.1',str(g)))
