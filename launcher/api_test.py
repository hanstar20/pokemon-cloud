"""Live non-destructive checks. Never send new save content."""
import urllib.request as http
import json, hashlib,base64
from pathlib import Path
host=(Path(__file__).resolve().parents[1]/".local/server-ip.txt").read_text().strip()
api=f'http://{host}:18983/v1/'
opener=http.build_opener(http.ProxyHandler({}))
def call(path,body=None,status=200,headers={'X-Pokemon-Cloud':'1'}):
    try:
        with opener.open(http.Request(api+path,data=json.dumps(body).encode() if body else None,headers=headers),timeout=25) as r:
            assert r.status==status
            return json.load(r)
    except http.HTTPError as e:assert e.code==status,(path,e.code)
call('profile',headers={},status=403)
call('profile',headers={'X-Pokemon-Cloud':'1','Origin':'https://example.org'},status=403)
call('rom/999',status=404)
p=call('profile')
cards=call('romm/3ds')
print('RomM games',len(cards))
assert call('cartridges')==[]
for i in range(9,13):
    call(f'rom/{i}',status=404)
    call(f'romm/3ds/{i}/'+'0'*64,status=404)
for i in range(1,21):
    s=call(f'save/{i}')
    data=base64.b64decode(s['data'])
    assert (hashlib.sha256(data).hexdigest() if data else None)==s['sha']
    print(i,len(data),s['rev'])
print('PASS')
