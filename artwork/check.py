"""Check pack integrity, item sizes, model textures and sky continuity."""
import json,struct,zlib,zipfile
from pathlib import Path
def check(pack,solar):
    assert pack.testzip() is None
    assert json.loads(pack.read('manifest.json'))['header']['version']==([1,2,0] if solar else [1,2,1])
    count=0
    for name in pack.namelist():
        if name.startswith(('textures/items/', 'textures/blocks/')):
            if solar and name.split('/')[-1] in ('respawn_anchor_top.png','fire_0.png','fire_1.png','soul_fire_0.png','soul_fire_1.png'):
                assert struct.unpack('>II',pack.read(name)[16:24])==(16,512)
                continue
            assert struct.unpack('>II',pack.read(name)[16:24])==(16,16),name
            count+=1
    assert count==(236 if solar else 180),count
    def dimensions(file,size):
        assert struct.unpack('>II',pack.read('textures/'+file+'.png')[16:24])==size,file
    if solar:
        def alpha(path):
            png=pack.read('textures/'+path+'.png')
            data=zlib.decompress(png[41:41+int.from_bytes(png[33:37],'big')])
            return [data[i+4:i+65:4] for i in range(0,len(data),65)]
        for item in ['mace','wind_charge','end_crystal','minecart_tnt','totem','apple_golden']:
            dimensions('items/'+item,(16,16))
        for fire in ['fire_0','fire_1','soul_fire_0','soul_fire_1']:
            rows=alpha('blocks/'+fire)
            assert len(rows)==512
            for i in range(0,512,16):
                assert not any(b''.join(rows[i:i+10])) and all(rows[i+15])
        pixels=[(x,y) for y,row in enumerate(alpha('items/totem')) for x,a in enumerate(row) if a]
        assert pixels and all(3<=x<=12 and 3<=y<=12 for x,y in pixels)
        assert len(pack.namelist())==314
        print('Solar compact totem and 128 low fire frames verified.')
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
    print(f'All {count} block and item sprites are 16×16. All twelve sky edges match.')

for name in ('Eclipse','Solar'):
    with zipfile.ZipFile('assets/Celestial-'+name+'.mcpack') as pack:
        check(pack,name=='Solar')
