"""Check pack integrity, item sizes, model textures and sky continuity."""
import json,struct,zlib,zipfile
from pathlib import Path
def check(pack,solar):
    assert pack.testzip() is None
    header=json.loads(pack.read('manifest.json'))['header']
    assert header['version']==[1,2,1]
    assert header['name']=='Celestial PvP · '+('Solar' if solar else 'Eclipse')
    count=0
    for name in pack.namelist():
        if name.startswith(('textures/items/', 'textures/blocks/')):
            if solar and name.endswith('/respawn_anchor_top.png'):
                assert struct.unpack('>II',pack.read(name)[16:24])==(16,512)
                continue
            assert struct.unpack('>II',pack.read(name)[16:24])==(16,16),name
            count+=1
    assert count==(234 if solar else 180),count
    def dimensions(file,size):
        assert struct.unpack('>II',pack.read('textures/'+file+'.png')[16:24])==size,file
    if solar:
        def alpha(path):
            png=pack.read('textures/'+path+'.png')
            data=zlib.decompress(png[41:41+int.from_bytes(png[33:37],'big')])
            return [data[i+4:i+65:4] for i in range(0,len(data),65)]
        for item in ['mace','wind_charge','end_crystal','minecart_tnt','totem','apple_golden']:
            dimensions('items/'+item,(16,16))
        assert not any(n.startswith(('textures/blocks/fire_', 'textures/blocks/soul_fire_')) for n in pack.namelist())
        assert 'low fire' not in header['description'].lower()
        pixels=[(x,y) for y,row in enumerate(alpha('items/totem')) for x,a in enumerate(row) if a]
        assert pixels and all(3<=x<=12 and 3<=y<=12 for x,y in pixels)
        assert len(pack.namelist())==308
        print('Solar compact totem and default fire verified.')
    for material in ['diamond','iron','gold','copper','chain','netherite']:
        for layer in (1,2): dimensions(f'models/armor/{material}_{layer}',(64,32))
        for part in ('helmet','chestplate','leggings','boots'):
            item='chainmail' if material=='chain' else material
            dimensions(f'items/{item}_{part}',(16,16))
    for color in 'black blue brown cyan gray green light_blue lime magenta orange pink purple red silver white yellow'.split():
        dimensions('entity/bed/'+color,(64,64))
        dimensions('items/bed_'+color,(16,16))
        for prefix in ['concrete_', 'hardened_clay_stained_', 'wool_colored_']:
            dimensions('blocks/'+prefix+color,(16,16))
    for chest in ['normal','trapped','ender','double_normal','trapped_double']:
        dimensions('entity/chest/'+chest,(128 if 'double' in chest else 64,64))
    check_sky(pack)
    print(f'All {count} block and item sprites are 16×16. All twelve sky edges match.')

def check_sky(pack):
    def face(i):
        png=pack.read(f'textures/environment/overworld_cubemap/cubemap_{i}.png')
        assert struct.unpack('>II',png[16:24])==(512,512)
        assert png[37:41]==b'IDAT'
        data=zlib.decompress(png[41:41+int.from_bytes(png[33:37],'big')])
        rows=[data[i+1:i+2049] for i in range(0,len(data),2049)]
        assert len(rows)==512
        return [rows[0],b''.join(r[-4:] for r in rows),rows[-1],b''.join(r[:4] for r in rows)]
    faces=[face(n) for n in range(6)]
    def reverse(row):
        return b''.join(row[i:i+4] for i in range(len(row)-4,-1,-4))
    for i in range(4):
        assert faces[i][1]==faces[(i+1)%4][3]
    top,bottom=faces[4:]
    assert [f[0] for f in faces[:4]]==[top[2],reverse(top[1]),reverse(top[0]),top[3]]
    assert [f[2] for f in faces[:4]]==[bottom[0],bottom[1],reverse(bottom[2]),reverse(bottom[3])]

for name in ('Eclipse','Solar'):
    with zipfile.ZipFile('assets/Celestial-'+name+'.mcpack') as pack:
        check(pack,name=='Solar')

with zipfile.ZipFile('assets/Celestial-Button.mcpack') as pack:
    assert pack.testzip() is None
    manifest=json.loads(pack.read('manifest.json'))
    assert manifest==json.loads(Path('artwork/button.json').read_text())
    assert manifest['header']['name']=='Celestial PvP · Button'
    check_sky(pack)
    def size(path):
        return struct.unpack('>II',pack.read(path+'.png')[16:24])
    assert size('pack_icon')==(256,256)
    def pixels(path,x,y,width,height):
        # The sprite writer emits one unfiltered RGBA stream per PNG.
        png=pack.read('textures/'+path+'.png')
        stride=size('textures/'+path)[0]*4+1
        data=zlib.decompress(png[41:41+int.from_bytes(png[33:37],'big')])
        return [data[i+1+4*x:i+1+4*(x+width)] for i in range(y*stride,(y+height)*stride,stride)]
    for material in ['diamond','netherite']:
        for layer in [1,2]:
            assert size(f'textures/models/armor/{material}_{layer}')==(64,32)
        for part in ['helmet','chestplate','leggings','boots']:
            assert size(f'textures/items/{material}_{part}')==(16,16)
        mask=pixels(f'models/armor/{material}_1',8,8,8,8)
        assert mask==pixels(f'items/{material}_helmet',4,4,8,8)
        if material=='netherite':
            assert mask==pixels('items/totem',4,2,8,8)
    for material in ('wood','stone','copper','iron','gold','diamond','netherite'):
        for piece in (material+'_sword',material+'_axe','spear/'+material+'_spear'):
            assert size('textures/items/'+piece)==(16,16)
    for part in ['mace','trident','bow_standby','crossbow_standby','totem','ender_pearl','wind_charge']:
        assert size('textures/items/'+part)==(16,16)
    assert 'low fire' not in manifest['header']['description'].lower()
    for name in pack.namelist():
        assert not name.startswith(('textures/blocks/fire_', 'textures/blocks/soul_fire_')),name
        if name.startswith(('textures/items/','textures/blocks/')):
            assert size(name[:-4])==(16,16),name
    print('Button armor and totem masks match. Verified 16× sprites, default fire, pack icon and twelve sky seams.')
