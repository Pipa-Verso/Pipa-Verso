import json,sys
s=open(sys.argv[1],encoding='utf-8',errors='replace').read();i=s.index('{');j=json.JSONDecoder().raw_decode(s[i:])[0];print(j.get('result') or j.get('errorDetails'))
