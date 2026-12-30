"""Verify add-only storage in a temporary, isolated directory without ROMs."""
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest.mock import patch
import io,hashlib
import cartridges as c
game={'id':99,'code':'TEST','titleId':'0000000000000000'}
data=b'local-test'*240000
sha=hashlib.sha256(data).hexdigest()
def push(content,expected):
    return c.store(game,io.BytesIO(content),len(content),expected)
with TemporaryDirectory() as tmp, patch.object(c,'FOLDER',Path(tmp)):
    assert push(data,sha)[0]==422
    assert push(data,"not-a-digest")[0]==400
    assert c.details(game) is None
    with patch.object(c,'matches',return_value=True):
        assert push(data,"0"*64)[0]==422
        assert c.details(game) is None
        status,info=push(data,sha)
        assert status==200 and info==c.details(game)
        assert push(data,sha)[0]==409
        assert c.path_of(game,info).read_bytes()==data
        assert not list(Path(tmp).rglob('*.part'))
    print('PASS - header rejection, hash check, streamed data, atomic publish, overwrite refusal, cleanup')
