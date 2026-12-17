from pathlib import Path
import os,secrets
os.umask(0o077)
def key(): return secrets.token_hex(24)
if not Path('.env').exists():
    Path('.env').write_text('DBQA='+key()+'\n')
    Path('teste.yml').write_text(f"""name: pvqa
socket:
  server_key: {key()}
session:
  encryption_key: {key()}
  refresh_encryption_key: {key()}
console:
  password: {key()}
  signing_key: {key()}
runtime:
  js_entrypoint: index.js
  http_key: {key()}
  env:
    - "TESTE_RELOGIO=1"
    - "SEGREDO_SITE={key()}"
    - "SEGREDO_CIDADE={key()}"
    - "URL_INTERNA=http://127.0.0.1:7350"
""")
    p=Path('teste.yml')
    p.write_text(p.read_text()+'    - "CHAVE_SERVIDOR='+p.read_text().split('server_key: ')[1].splitlines()[0]+'"\n')

