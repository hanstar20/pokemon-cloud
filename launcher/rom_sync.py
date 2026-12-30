"""RomM 5.5.2 save handling for the launcher's allowlisted DS, GBA and 3DS games."""
import asyncio, base64, hashlib, io, json, sys
from pathlib import Path
from handler.database import db_platform_handler, db_snapshot_handler as snaps, db_rom_handler, db_user_handler, db_save_handler
from handler.auth.rom_visibility import UNRESTRICTED
from handler.filesystem import fs_asset_handler
from handler.filesystem.assets_handler import hash_save_content
from handler.snapshots.legacy import channel_label
from handler.snapshots.write import ChannelTarget, SnapshotWrite, UploadPart, write_snapshot
from handler.snapshots.manifest import Manifest, SaveEntry
from models.assets import SaveShape, SaveFormat
from models.user import User, Role


def check(ok, reason):
    if not ok:
        raise ValueError(reason)


def library_rows():
    folder=Path('/romm/library/roms/3ds')
    platform=db_platform_handler.get_platform_by_fs_slug('3ds')
    if not platform or not folder.is_dir() or folder.is_symlink():return []
    names={p.name for p in folder.iterdir() if p.suffix.lower() in ('.3ds','.cci') and not p.is_symlink() and p.is_file()}
    if not names:return []
    rows=[]
    for item in db_rom_handler.get_roms_by_fs_name(platform.id,list(names)).values():
        if item.fs_name not in names or item.fs_path!='roms/3ds':continue
        rom=db_rom_handler.get_rom(item.id)
        if (rom and rom.has_file_on_disk and rom.fs_name==item.fs_name and rom.fs_path=='roms/3ds'
                and len(rom.files)==1 and rom.files[0].file_name==rom.fs_name):
            rows.append(dict(id=rom.id,name=rom.fs_name))
    return rows


def select_rom(req,owner):
    original=int(req['id'])
    links=req.get('links',[])
    if not links:
        check(not req.get('titleId') or req['op']=='read','no compatible RomM entry')
        return original,req['rom']
    check(req.get('titleId'),'title')
    # Preserve an existing autosave, even after a differently named re-upload.
    names={original:req['rom']}
    names.update({row['id']:row['name'] for row in links})
    heads=snaps.slot_heads(owner.id,{(i,'autosave') for i in names},include_hardcore=False)
    anchors=[i for i in names if heads.get((i,'autosave'))]
    check(len(anchors)<=1,'multiple save histories')
    selected=anchors[0] if anchors else links[0]['id']
    for other in names:
        if other!=selected:
            check(not db_save_handler.get_saves(owner.id,rom_ids=[other],visibility=UNRESTRICTED)
                  and not snaps.get_channels_for_rom(other,owner.id),'other save history')
    return selected,names[selected]


def main(req):
    owner, = db_user_handler.get_users(only_fields=[User.id,User.enabled,User.role,User.username])
    check(owner.enabled and owner.role == Role.ADMIN, 'owner')
    selected,name=select_rom(req,owner)
    rom = db_rom_handler.get_rom(selected)
    check(rom and rom.has_file_on_disk and rom.fs_name==name, 'title')
    slug=rom.platform.fs_slug
    if req.get('titleId'):
        check(slug=='3ds' and rom.fs_path=='roms/3ds' and name.lower().endswith(('.3ds','.cci')),'3ds')
    else:
        check(slug in ('nds','gba') and name.lower().endswith('.'+slug),'platform')
    size,emulator,core,version = ((131072,'mgba','mgba','0.11-199-0756cfb') if slug=='gba'
                                   else (524288,'melonds','melondsds','1.4.0'))
    if slug=='3ds':
        size={'0004000000055d00':0x65600,'0004000000055e00':0x65600,
              '000400000011c400':0x76000,'000400000011c500':0x76000}[req['titleId']]
        emulator,core,version='azahar','azahar','2127.1.1'
        if req.get('engine')=='azaharplus':
            emulator,core,version='azaharplus','azaharplus','2127.1-A'
    def valid(data):
        return (len(data)==size and len(set(data))>2 and
                (slug!='3ds' or data[-0x1f0:-0x1ec]==b'FEEB'))
    romfile, = rom.files
    check(romfile.file_name==rom.fs_name, 'file')
    slot = (rom.id,'autosave')
    def read():
        head=snaps.slot_heads(owner.id,{slot},include_hardcore=False).get(slot)
        if not head:
            check(not db_save_handler.get_saves(owner.id,rom_ids=[rom.id],visibility=UNRESTRICTED),'unmapped')
            check(not snaps.get_channels_for_rom(rom.id,owner.id),'other channel')
            return None, b''
        s=head.save
        check(s.user_id==owner.id and s.rom_id==rom.id and not s.missing_from_fs,'missing')
        check(s.file_name.lower().endswith(('.srm','.sav')) and s.file_size_bytes==size, 'format')
        data=fs_asset_handler.validate_path(s.full_path).read_bytes()
        check(valid(data),'empty')
        check(not s.content_hash or hash_save_content(io.BytesIO(data))==s.content_hash,'checksum')
        return head,data
    head,data=read()
    def state():
        return dict(rev=head.snapshot_id if head else None,
                    sha=hashlib.sha256(data).hexdigest() if data else None)
    if req['op']=='read':
        return dict(status='read',data=base64.b64encode(data).decode(),**state())
    check(req['op']=='push','bad operation')
    new=base64.b64decode(req['data'],validate=True)
    check(valid(new),'invalid')
    check(hashlib.sha256(new).hexdigest()==req['sha'],'checksum')
    if data==new:
        return dict(status='unchanged',**state())
    if state()!=req['base']:
        return dict(status='conflict',**state())
    label=channel_label('autosave')
    target=ChannelTarget(expected_current_id=head.snapshot_id if head else None,
                         id=head.channel_id if head else None,label=None if head else label)
    entry=SaveEntry(hash=hash_save_content(io.BytesIO(new)),shape=SaveShape.SINGLE,format=SaveFormat.NATIVE)
    request=SnapshotWrite(author=owner,rom=rom,rom_file=romfile,visibility=UNRESTRICTED,
        manifest=Manifest(save=entry,emulator=emulator,core=core,core_version=version),
        channel=target,parts={'save':UploadPart(new,rom.fs_name_no_ext+('.sav' if slug=='3ds' else '.srm'))})
    result=asyncio.run(write_snapshot(request))
    if result.conflict:
        return {'status':'conflict'}
    head,data=read()
    check(data==new,'postcheck')
    return dict(status='saved',**state())


if __name__=='__main__':
    print('PCLOUD:'+json.dumps(main(json.loads(sys.stdin.buffer.read(850000)))))
