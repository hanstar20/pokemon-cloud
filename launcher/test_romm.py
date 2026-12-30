"""Non-executable test data only. No game content or real product IDs."""
import tempfile,time,os,hashlib
from pathlib import Path
import romm_library as lib

def sample():
    data=bytearray(65536)
    data[0x100:0x104]=b'NCSD'
    data[0x4100:0x4104]=b'NCCH'
    data[0x4150:0x4154]=b'TEST'
    data[0x418f]=4
    data[0x41a0]=8
    data[0x5000:0x5005]=b'.code'
    data[0x500c]=1
    return data

def test():
    game=dict(id=1,platform='3ds',titleId='0'*16,code='TEST')
    with tempfile.TemporaryDirectory() as tmp:
        root=lib.ROOT=Path(tmp)
        original=root/'unrelated name.cci'
        data=sample()
        original.write_bytes(data)
        rows=[dict(id=21,name=original.name)]
        assert not lib.catalog([game],[])
        assert not lib.catalog([dict(game,code='OTHER')],rows)
        assert not lib.catalog([dict(game,titleId='1'*16)],rows)
        assert not lib.catalog([game],[dict(id=5,name='../'+original.name)])
        if hasattr(os,'O_NOFOLLOW'):
            (root/'link.cci').symlink_to(original)
            assert not lib.catalog([game],[dict(id=8,name='link.cci')])
        def ready():
            for _ in range(200):
                record,=lib.catalog([game],rows)
                if not record['pending']:return record
                time.sleep(.01)
            raise AssertionError('Timeout')
        record=ready()
        sha=hashlib.sha256(data).hexdigest()
        assert record==dict(id=1,rommId=21,extension='.cci',size=len(data),pending=False,sha=sha)
        stream,size=lib.download(game,rows,sha)
        with stream:assert stream.read()==data and size==len(data)
        newer=root/'Version 2.3DS'
        data[-1]=88
        newer.write_bytes(data)
        rows.append(dict(id=23,name=newer.name))
        assert ready()['rommId']==23 and ready()['extension']=='.3ds'
        assert not lib.download(game,rows,sha)
        original.unlink()
        data[0x418f]=0
        data[0x5000]=0
        newer.write_bytes(data)
        assert ready()['rommId']==23
        newer.write_bytes(sample()[:0x4200])
        assert not lib.catalog([game],rows)
        print('PASS indexed-only, ID, code, path, encrypted 3ds, incomplete, selection, pinned download, replacement')

if __name__=='__main__':test()
