"""RomM 5.5.2 server task, run over the owner's existing SSH connection."""
import asyncio, base64, hashlib, io, json, sys
from handler.database import db_snapshot_handler as snaps, db_rom_handler, db_user_handler, db_save_handler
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


def main(req):
    owner, = db_user_handler.get_users(only_fields=[User.id,User.enabled,User.role,User.username])
    check(owner.enabled and owner.role == Role.ADMIN, 'owner')
    rom = db_rom_handler.get_rom(int(req['id']))
    check(rom and rom.has_file_on_disk and rom.platform.fs_slug=='nds' and rom.fs_name==req['rom'], 'title')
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
        check(s.file_name.lower().endswith(('.srm','.sav')) and s.file_size_bytes==524288, 'format')
        data=fs_asset_handler.validate_path(s.full_path).read_bytes()
        check(len(data)==524288 and len(set(data))>2,'empty')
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
    check(len(new)==524288 and len(set(new))>2,'invalid')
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
        manifest=Manifest(save=entry,emulator='melonds',core='melondsds',core_version='1.4.0'),
        channel=target,parts={'save':UploadPart(new,rom.fs_name_no_ext+'.srm')})
    result=asyncio.run(write_snapshot(request))
    if result.conflict:
        return {'status':'conflict'}
    head,data=read()
    check(data==new,'postcheck')
    return dict(status='saved',**state())


if __name__=='__main__':
    print('PCLOUD:'+json.dumps(main(json.loads(sys.stdin.buffer.read(850000)))))
