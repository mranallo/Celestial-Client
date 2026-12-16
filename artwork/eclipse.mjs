// Original pixel sprites. Render with node artwork/eclipse.mjs from the project root.
import {mkdirSync,writeFileSync} from 'node:fs'
import {dirname} from 'node:path'
import {deflateSync} from 'node:zlib'
const solar=process.argv.includes('--solar')
const button=process.argv.includes('--button')
const visuals=process.argv.includes('--visuals')
const root=visuals?'assets/visuals/':button?'build/button/':solar?'build/solar/':'build/eclipse/'
function u32(n){let b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b}
function chunk(tag,payload){
  const bytes=Buffer.concat([Buffer.from(tag),payload])
  let crc=-1
  for(const b of bytes){crc^=b;for(let i=0;i<8;i++)crc=(crc>>>1)^((crc&1)?0xedb88320:0)}
  return Buffer.concat([u32(payload.length),bytes,u32(~crc)])
}
const ink=solar?'180f21':'080e20',white=solar?'fff9da':'efffff',ice=solar?'ffcf70':'96eaff',blue=solar?'f77637':'488fff'
const mix=(a,b,t)=>[0,2,4].map(i=>Math.round(parseInt(a.slice(i,i+2),16)*(1-t)+parseInt(b.slice(i,i+2),16)*t).toString(16).padStart(2,'0')).join('')
let w,h,pixels
function canvas(width=32,height=width){w=width;h=height;pixels=Array.from({length:h},()=>Array(w).fill(null))}
function dot(x,y,c){x=Math.round(x);y=Math.round(y);if(x>=0&&y>=0&&x<w&&y<h)pixels[y][x]=c}
function box(x,y,width,height,c){for(let j=y;j<y+height;j++)for(let i=x;i<x+width;i++)dot(i,j,c)}
function line(x,y,X,Y,c,n=1){
  const steps=Math.max(Math.abs(X-x),Math.abs(Y-y),1)
  for(let i=0;i<=steps;i++)box(Math.round(x+(X-x)*i/steps),Math.round(y+(Y-y)*i/steps),n,n,c)
}
function disk(x,y,r,c){
  for(let j=0;j<h;j++)for(let i=0;i<w;i++)if((i-x)**2+(j-y)**2<=r*r)dot(i,j,c)
}
function star(x,y,r,c=white){
  for(let j=-r;j<=r;j++)for(let i=-r;i<=r;i++)
    if(Math.abs(i)+Math.abs(j)+2*Math.min(Math.abs(i),Math.abs(j))<=r)dot(x+i,y+j,c)
}
function edge(c=ink){
  const src=pixels.map(row=>row.slice())
  src.forEach((row,y)=>row.forEach((v,x)=>{
    if(v)for(const [i,j] of [[0,1],[0,-1],[1,0],[-1,0]])if(!src[y+j]?.[x+i])dot(x+i,y+j,c)
  }))
}
function save(path,scale=1){
  const file=root+(visuals?'':path==='pack_icon'?'':'textures/')+path+'.png'
  const rows=[]
  for(const row of pixels){
    const data=Buffer.concat([Buffer.from([0]),...row.map(c=>Buffer.from((!c?'00000000':c.length===6?c+'ff':c).repeat(scale),'hex'))])
    for(let i=0;i<scale;i++)rows.push(data)
  }
  mkdirSync(dirname(file),{recursive:true})
  writeFileSync(file,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([u32(w*scale),u32(h*scale),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',deflateSync(Buffer.concat(rows))),chunk('IEND',Buffer.alloc(0))]))
}
// Native 16-pixel grids. Each palette has a shadow, midtone, highlight and glint.
function sprite(name,palette,rows){
  canvas(16)
  rows.forEach((row,y)=>[...row].forEach((v,x)=>{
    if(v!=='.')dot(x,y,v==='#'?ink:palette[Number(v)])
  }))
  save('items/'+name)
}
if(visuals){
  (await import('./visuals.mjs')).render({canvas,dot,save,mix})
}else if(button){
  (await import('./button.mjs')).render({canvas,dot,box,line,disk,star,edge,save,mix})
}else if(solar){
  (await import('./solar.mjs')).render({canvas,dot,box,line,disk,star,edge,save,sprite,mix,ink,white})
}else renderEclipse()

function renderEclipse(){
function moon(x,y,r){
  for(let j=0;j<h;j++)for(let i=0;i<w;i++){
    const d=Math.hypot(i-x,j-y),cut=Math.hypot(i-x-r*.39,j-y+r*.35)
    if(d<r&&cut>r*.84)dot(i,j,d>r-.95?ice:cut<r*.93?'436ee4':mix('e5fdff','5288fa',Math.max(0,(j-y+r)/(2*r))))
  }
}
canvas(64)
for(let y=0;y<h;y++)for(let x=0;x<w;x++){
  const d=Math.hypot(x-30,y-30)
  dot(x,y,mix('21488d','070c1d',Math.min(1,d/36)))
}
for(const [x,y] of [[6,9],[13,14],[20,6],[37,7],[50,8],[57,22],[54,34],[10,36],[24,29],[34,36],[45,40],[6,44],[30,51]])dot(x,y,'7cacf5')
moon(29,29,20)
star(42,21,8);star(42,21,4,ice);star(24,33,2);star(53,13,2);star(8,23,2)
for(let x=0;x<64;x++){
  let peak=Math.round(Math.min(50+Math.abs(x-10)*.65,42+Math.abs(x-51)*.68))
  line(x,peak,x,63,'203979');dot(x,peak,'6b99ef')
  line(x,Math.round(47+Math.min(x,63-x)*.45),x,63,'101e42')
  line(x,Math.round(54+Math.min(x,63-x)*.25),x,63,'070d20')
}
save('pack_icon',4)
const metals={
  diamond:['15417d','267cdb','62dffd','e1ffff'],netherite:['2d2050','6955b7','b49efa','f5eaff'],
  iron:['314367','718bb4','c1d8f4','ffffff'],gold:['89401b','e98a24','ffda65','fffee7'],
  copper:['793441','c05b46','fb9f74','ffebc8'],stone:['283249','536281','8897a9','d3dded'],
  wood:['4b2533','86513e','ca8653','ffcf89'],emerald:['075055','079478','4ce6ae','dcfff3']
}
for(const [name,palette] of Object.entries(metals)){
  if(name==='emerald')continue
  sprite(name+'_sword',palette,[
    '................',
    '............###.',
    '...........#32#.',
    '..........#321#.',
    '.........#3210#.',
    '........#3210#..',
    '...##..#3210#...',
    '...#2##3210#....',
    '...#12#210#.....',
    '....#2320#......',
    '...#1#121###....',
    '..#10##0122#....',
    '.#20#..####.....',
    '.#1#............',
    '..#.............',
    '................'])
}
for(const name of ['diamond','emerald'])sprite(name,metals[name],[
  '................','......####......','.....#3322#.....','....#332211#....',
  '...#33222110#...','..#3322221100#..','..#2333221100#..','..#2223221100#..',
  '..#1112221000#..','...#11121000#...','....#111000#....','.....#1100#.....',
  '......#10#......','.......##.......'])
for(const golden of [false,true])sprite(golden?'apple_golden':'apple',
  [...(golden?metals.gold:['841c3d','cf2e53','ff6070','ffeacc']),'6fdebf','268476'],[
  '.........####...', '......#.#445#...', '.....#0#445#....', '.....#055##.....',
  '...###00#.###...', '..#2221##1221#..', '.#223221122210#.', '.#233321121110#.',
  '.#123221111110#.', '.#112111111100#.', '..#1111111110#..', '..#0111111100#..',
  '...#01110110#...', '....#000#00#....', '.....###.##.....'])
sprite('ender_pearl',['142650','21509b','34c6ce','acfff5'],[
  '................','......####......','....##3222##....','...#32211112#...',
  '..#3210003012#..','..#2102000011#..','.#21002000122##.','.#2100022223333#',
  '.#11012233110##.','##12233100010#..','#333210000110#..','.##021111110#...',
  '...#0222220#....','....##0000##....','......####......'])
canvas(16);disk(7.5,7.5,6,'7299d6');disk(7,7,5.4,'b9dfff');disk(6,6,4,'def9ff')
star(5,5,2);edge();save('items/snowball')
// Quiet woven surfaces with a one-pixel seam for block placement.
const wool={white:'dfebfa',silver:'9caabd',gray:'515a72',black:'202338',red:'d63850',orange:'f38332',
yellow:'ffcf49',lime:'89cf46',green:'348859',cyan:'168da1',light_blue:'50b9f6',blue:'3954cd',
purple:'7f46c7',magenta:'cc4bba',pink:'f490bc',brown:'885541'}
for(const [name,c] of Object.entries(wool)){
  canvas(16)
  for(let y=0;y<16;y++)for(let x=0;x<16;x++){
    let value=(x+y)%4===0?.045:(x-y)%4===0?-.04:0
    if(!x||!y)value=.1
    if(x===15||y===15)value=-.16
    dot(x,y,mix(c,value>0?white:ink,Math.abs(value)))
  }
  save('blocks/wool_colored_'+name)
}
const ores={diamond:'50e6ff',emerald:'35eda3',gold:'ffcb43',iron:'ffc5a2',coal:'191e2b',redstone:'ff485e',lapis:'3666f6',copper:'ef845d'}
for(const [name,c] of Object.entries(ores))for(const deep of [false,true]){
  canvas(16)
  const base=deep?'35394b':'646b7c'
  box(0,0,16,16,mix(c,ink,.33));box(1,1,14,14,base)
  for(const [x,y,n] of [[3,2,5],[9,4,4],[2,7,4],[6,10,5],[8,13,4],[10,7,4],[2,12,3]])
    box(x,y,n,2,mix(base,ink,.14))
  for(const [x,y,r] of [[5,5,2],[11,10,2],[11,3,1],[4,12,1]]){
    star(x,y+1,r,mix(c,ink,.56));star(x,y,r,c);dot(x,y-1,mix(c,white,.5))
  }
  save('blocks/'+(deep?'deepslate/deepslate_':'')+name+'_ore')
}
for(const name of ['diamond','emerald','gold','iron','netherite','obsidian']){
  const [dark,mid,light,hi]=metals[name]||['100f23','1b1934','312459','8460ce']
  canvas(16);box(0,0,16,16,dark);box(1,1,14,14,mid)
  line(1,1,14,1,light);line(1,1,1,14,light);line(2,2,3,2,hi)
  line(12,13,13,13,dark);dot(13,12,dark)
  if(name==='obsidian'){
    star(4,4,1,hi);dot(12,5,light);dot(6,12,light);line(10,10,12,8,light)
  }else{
    star(8,8,5,dark);star(7,7,5,light);star(7,7,2,hi)
  }
  save('blocks/'+name+(name==='obsidian'?'':'_block'))
}
for(let i=0;i<9;i++){
  canvas(20,22);box(0,0,20,22,'0a1022db')
  line(0,0,19,0,'516a97');line(0,21,19,21,'293f65')
  line(0,1,0,20,'1d3151');line(1,1,19,1,'253958')
  line(8,20,11,20,'3f6194')
  save('ui/hotbar_'+i)
}
for(const side of ['start','end']){
  canvas(1,22);box(0,0,1,22,'516a97');save('ui/hotbar_'+side+'_cap')
}
canvas(24)
for(let i=0;i<4;i++){
  line(2,0,21,0,'214387');line(1,1,22,1,blue)
  line(1,1,6,1,ice);line(17,1,22,1,ice);line(1,2,4,2,white)
  pixels=pixels[0].map((_,i)=>pixels.map(r=>r[i]).reverse())
}
save('ui/selected_hotbar_slot')
for(const [type,palette] of Object.entries({heart:['183eb2','3c82ff','88dfff'],absorption_heart:['b96718','ffa932','ffea7d'],heart_flash:['325aca','84b9ff','d5f9ff']})){
  for(const half of [false,true]){
    canvas(9)
    const art=['.###.###.','#3323222#','#3W32222#','#3222221#','#2222211#','.#22211#.','..#211#..','...#1#...','....#....']
    art.forEach((row,y)=>[...row].forEach((v,x)=>{
      if(v!=='.'&&(!half||x<=4))dot(x,y,v==='#'?ink:v==='W'?white:palette[+v-1])
    }))
    save('ui/'+type+(half?'_half':''))
    if(type==='heart'&&!half){
      save('ui/heart_new')
      pixels=pixels.map(row=>row.map(v=>v&&v!==ink?'222d46':v))
      save('ui/heart_background')
    }
  }
}
// Eight lunar phases in Bedrock atlas order.
canvas(256,128)
for(let phase=0;phase<8;phase++){
  let x=32+64*(phase%4),y=32+64*Math.floor(phase/4)
  const a=phase*Math.PI/4
  for(let j=-16;j<=16;j++)for(let i=-16;i<=16;i++){
    let r=Math.hypot(i,j)
    if(r>15.8)continue
    let z=Math.sqrt(256-r*r)
    if(z*Math.cos(a)-i*Math.sin(a)<=0)continue
    const crater=Math.hypot(i+5,j-4)<3 || Math.hypot(i-6,j+7)<2 || Math.hypot(i-2,j-8)<1.8
    dot(x+i,y+j,r>14.6?'88baff':crater?'94b9ef':mix('f4ffff','abceff',(j+16)/32))
  }
  star(x+19,y-12,3,ice);star(x-18,y+10,2);dot(x-14,y-14,ice)
}
save('environment/moon_phases')
canvas(64)
for(let y=0;y<64;y++)for(let x=0;x<64;x++){
  const d=Math.hypot(x-31.5,y-31.5)
  if(d<23)dot(x,y,d<15?mix('ffffff','fff4cb',d/15):mix('ffd893','000000',(d-15)/8))
}
star(47,18,4);star(14,38,2,ice);save('environment/sun')

// Sample one continuous sky in direction space so adjacent faces share edges.
let seed=519492
function random(){
  seed=(Math.imul(seed,1664525)+1013904223)>>>0
  return seed/4294967296
}
const noiseGrid=Float32Array.from({length:64**3},random)
const grid=(x,y,z)=>noiseGrid[(x&63)+((y&63)<<6)+((z&63)<<12)]
const lerp=(a,b,t)=>a+(b-a)*t
const smooth=t=>t*t*(3-2*t)
function noise(x,y,z){
  let a=Math.floor(x),b=Math.floor(y),c=Math.floor(z)
  let u=smooth(x-a),v=smooth(y-b),t=smooth(z-c)
  function plane(k){
    return lerp(lerp(grid(a,b,k),grid(a+1,b,k),u),lerp(grid(a,b+1,k),grid(a+1,b+1,k),u),v)
  }
  return lerp(plane(c),plane(c+1),t)
}
function mist(x,y,z){
  let result=0
  for(let amp=.49; amp>.012; amp*=.54){
    result+=amp*noise(x,y,z)
    x=x*2.05+12;y=y*2.05-7;z=z*2.05
  }
  return result
}
const clamp=t=>Math.min(1,Math.max(0,t))
const rgb=(r,g,b)=>[r,g,b].map(v=>Math.round(clamp(v/255)*255).toString(16).padStart(2,'0')).join('')
const faceSize=512
for(let face=0;face<6;face++){
  canvas(faceSize)
  for(let j=0;j<h;j++)for(let i=0;i<w;i++){
    const u=2*i/(w-1)-1,v=1-2*j/(h-1)
    let [x,y,z]=[[u,v,1],[1,v,-u],[-u,v,-1],[-1,v,u],[u,1,-v],[u,-1,v]][face]
    const length=Math.hypot(x,y,z)
    x/=length;y/=length;z/=length
    const haze=mist(x*4,y*5,z*4)
    const dust=mist(x*19,y*24,z*19)
    const d=y-.39*x+.25*z+.35*(haze-.5)
    const band=Math.exp(-d*d*13)
    const lane=1-.82*Math.exp(-((d+.16*(dust-.5))**2)*650)
    const nebula=band*lane*Math.max(0,haze+.52*dust-.38)**2
    const horizon=Math.exp(-y*y*12)
    const tint=noise(x*2+7,y*2,z*2)
    let r=4+9*horizon+7*haze+nebula*(50+165*tint)
    let g=7+17*horizon+10*haze+nebula*(148-95*tint)
    let b=23+35*horizon+24*haze+nebula*257
    // Two inclined spiral galaxies with warm cores and blue outer arms.
    const galaxy=face===0?[.17,.45,.56,.37]:face===2?[-.32,.32,.37,-.59]:null
    if(galaxy){
      let [cx,cy,size,angle]=galaxy
      let dx=(u-cx)/size,dy=(v-cy)/size
      let a=dx*Math.cos(angle)+dy*Math.sin(angle)
      let b1=(dy*Math.cos(angle)-dx*Math.sin(angle))*(face===0?2.7:1.75)
      let radius=Math.hypot(a,b1)
      if(radius<1){
        const phase=Math.atan2(b1,a)*2-9*Math.log(1+radius*2.2)+2.7*(dust-.5)
        const arms=(.5+.5*Math.cos(phase))**3
        const grain=noise(i*.41,j*.41,face)
        const halo=(1-radius)**2
        const gas=halo*(.17+arms)*(.23+grain)*dust*3.6
        const core=Math.exp(-radius*radius*50)
        r+=271*core+gas*97+45*halo
        g+=218*core+gas*138+31*halo
        b+=164*core+gas*224+57*halo
      }
    }
    dot(i,j,rgb(r,g,b))
  }
  for(let n=0;n<2200;n++){
    const x=6+Math.floor(random()*(w-12)),y=6+Math.floor(random()*(h-12))
    const brightness=random()**3
    const color=['fff1da','ccedff','a9caff','f4fbff'][n%4]
    dot(x,y,mix(pixels[y][x],color,.12+.84*brightness))
    if(n%96===0){
      const radius=n%384===0?3:1
      star(x,y,radius,'829fee');star(x,y,radius-1,'c5eaff');dot(x,y,white)
    }
  }
  save('environment/overworld_cubemap/cubemap_'+face)
}

// Eclipse 1.2 • team games. Keep the armor colors legible at a distance.
const armor={diamond:metals.diamond,netherite:metals.netherite,iron:metals.iron,
  gold:metals.gold,copper:metals.copper,chainmail:['232f43','46546c','899bb0','e0f4ff']}
const silhouettes={
  helmet:[
    '....########....','...#33332222#...','..#3222232211#..','..#2222333211#..',
    '..#1111232110#..','..#0000121000#..','..#2###00###1#..','..#21#.##.#10#..',
    '..#21#....#10#..','..#10#....#00#..','...##......##...'],
  chestplate:[
    '..###......###..','.#322#....#221#.','#33221####12210#','#22211000011210#',
    '#11101233210110#','####21233212####','...#22122110#...','...#12211210#...',
    '...#01122100#...','...#11000010#...','...#22133110#...','...#00011000#...',
    '....########....'],
  leggings:[
    '..############..','..#2222332221#..','..#1111221110#..','..#0000000000#..',
    '..#2211##2110#..','..#2110##2110#..','..#1000##1000#..','..#2321##2321#..',
    '..#1210##1210#..','..#2110##2110#..','..#1000##1000#..','..#####..#####..'],
  boots:[
    '...####..####...','...#32#..#32#...','...#21#..#21#...','...#10#..#10#...',
    '...#21#..#12#...','..#321#..#123#..','.#3221#..#1223#.','.#1110#..#0111#.',
    '.#0000#..#0000#.','.######..######.']
}
for(const [name,pal] of Object.entries(armor)){
  const [shade,base,light,shine]=pal
  for(const [piece,rows] of Object.entries(silhouettes)){
    const grid=Array(Math.floor((16-rows.length)/2)).fill('').concat(rows)
    sprite(name+'_'+piece,pal,grid)
  }
  // Box UVs: helmet, torso, shoulder, boot and independent leggings layer.
  const layer=name==='chainmail'?'chain':name
  function panel(x,y,width,height,accent){
    box(x,y,width,height,shade)
    box(x,y,width-1,height-1,base)
    box(x,y,width-1,1,light)
    box(x,y+1,1,height-2,light)
    if(accent)box(x,y+height-2,width,1,light)
    if(name==='chainmail')
      for(let j=1;j<height-2;j++)for(let i=0;i<width;i++)
        if((i+j)%2===0)dot(x+i,y+j,ink)
  }
  canvas(64,32)
  panel(8,0,8,8,false)
  for(let x=0;x<32;x+=8)panel(x,8,8,7,true)
  // Open visor with temple guards and a bright central jewel.
  box(9,11,6,5,null);box(9,10,6,1,ink)
  line(8,9,10,9,light);line(13,9,15,9,light)
  box(11,9,2,2,shine);box(8,13,1,2,light);box(15,13,1,2,light)
  for(let x of [0,16,24])box(x,14,8,2,null)
  panel(20,16,8,4,false);box(22,17,4,2,null)
  for(const x of [16,28])panel(x,20,4,11,true)
  for(const x of [20,32]){
    panel(x,20,8,11,true)
    for(let i=0;i<4;i++){
      box(x+i,21+i,1,2,shade);box(x+7-i,21+i,1,2,shade)
      dot(x+i,26+Math.floor(i/2),light);dot(x+7-i,26+Math.floor(i/2),light)
    }
    star(x+3,24,2,light);star(x+3,24,1,shine)
    box(x+2,28,4,1,shade);box(x+3,29,2,1,shine)
  }
  panel(44,16,4,4,false)
  for(let x=0;x<16;x+=4){
    panel(40+x,20,4,5,true)
    panel(x,27,4,5,false)
    box(x,30,4,1,light);box(x,31,4,1,ink)
    dot(41+x,21,shine)
  }
  box(4,28,2,4,shade)
  save('models/armor/'+layer+'_1')
  canvas(64,32)
  box(16,29,24,3,shade);box(16,30,24,1,light);box(23,29,2,2,shine)
  box(4,16,8,4,shade)
  for(let x=0;x<16;x+=4){
    panel(x,20,4,11,false)
    box(x,23,4,1,shade);box(x,26,4,1,light);box(x,28,4,1,shade)
  }
  box(5,24,2,2,shine);box(5,26,2,1,base)
  save('models/armor/'+layer+'_2')
}
// Colored bed covers, matching inventory icons and bridge materials.
for(const [name,c] of Object.entries(wool)){
  const dark=mix(c,ink,.49),light=mix(c,white,.34),seam=mix(c,ink,.22)
  sprite('bed_'+name,[dark,seam,c,light,white,'725144'],[
    '','','','','..####..........','.#4444########..','.#444423332222#.','.#333322222211#.',
    '.#111111111110#.','.##############.','.#55#......#55#.','.####......####.'])
  canvas(64);box(0,0,64,64,'503c44')
  for(const y of [0,22]){
    box(0,y,44,22,dark)
    box(0,y+6,44,16,seam);box(6,y+6,16,16,c)
    box(6,y+6,1,16,light);box(21,y+6,1,16,seam)
    box(0,y+7,44,1,light)
  }
  box(7,6,14,6,'c7d7f5');box(8,6,12,5,'f3f7ff')
  box(6,12,16,1,seam);box(6,13,16,1,light)
  moon(13,18,3.9);star(17,16,1)
  star(14,35,4,light);star(14,35,2,white);dot(9,32,white);dot(18,38,white)
  box(6,41,16,1,light);box(6,43,16,1,dark)
  save('entity/bed/'+name)
  canvas(16);box(0,0,16,16,mix(c,ink,.11));box(1,1,14,14,c)
  line(1,1,4,1,mix(c,white,.09));line(11,14,14,14,mix(c,ink,.08))
  save('blocks/concrete_'+name)
  const clay=mix(c,'996552',.31)
  canvas(16);box(0,0,16,16,clay)
  for(const [x,y,n] of [[2,2,5],[10,6,4],[5,9,3],[0,12,5],[8,14,6]])
    line(x,y,x+n,y,mix(clay,ink,.08))
  box(0,15,16,1,mix(clay,ink,.14));box(15,0,1,16,mix(clay,ink,.14))
  save('blocks/hardened_clay_stained_'+name)
}
for(const [name,c] of Object.entries({oak:'bc905d',spruce:'825942',birch:'e8ce91',jungle:'b77958',acacia:'be5d37',big_oak:'533831'})){
  canvas(16)
  for(let y=0;y<16;y+=4){
    const base=mix(c,ink,y===8?.08:y===4?.04:0)
    box(0,y,16,3,base);box(0,y,16,1,mix(c,white,.12))
    box(0,y+3,16,1,mix(c,ink,.36))
    const joint=(y*2+4)%16
    box(joint,y,1,3,mix(c,ink,.28))
    box((joint+3)%16,y+1,4,1,mix(c,ink,.09));dot(joint-1,y+2,mix(c,white,.23))
  }
  save('blocks/planks_'+name)
}
for(const [name,c] of Object.entries({end_stone:'ded9a3',sandstone_top:'ead4a0',sandstone_bottom:'cab47f',stone:'777e90'})){
  canvas(16);box(0,0,16,16,c)
  for(const [x,y,l] of [[2,2,3],[10,1,2],[6,6,3],[12,8,3],[2,9,2],[4,13,4],[11,14,2]]){
    box(x,y,l,1,mix(c,ink,.12));box(x+1,y+1,l-1,1,mix(c,white,.22))
    if(name==='end_stone')box(x+1,y-1,l-1,1,mix(c,ink,.07))
  }
  save('blocks/'+name)
}
for(const [name,c] of Object.entries({stonebrick:'777e91',cobblestone:'646d80',sandstone_normal:'e0c995',brick:'ac6554',end_bricks:'d8d09d'})){
  canvas(16);box(0,0,16,16,mix(c,ink,.4))
  for(let y=0;y<16;y+=4)for(let x=-8+(y%8);x<16;x+=8){
    const base=mix(c,ink,((x+y+12)%12)*.012)
    box(x,y,7,3,base);line(x+1,y,x+5,y,mix(c,white,.12))
    if(name==='cobblestone'){dot(x,y,mix(c,ink,.4));dot(x+6,y+2,mix(c,ink,.4))}
  }
  save('blocks/'+name)
}
canvas(16);box(0,0,16,16,'8c263d')
for(let x=0;x<16;x+=4){box(x,0,3,16,'e4484d');box(x,0,1,16,'ff8367')}
box(0,4,16,8,ink);box(0,5,16,1,'ffce81');box(0,11,16,1,'ffce81')
for(let x of [2,11]){box(x,6,3,1,white);box(x+1,6,1,4,white)}
box(6,6,1,4,white);box(9,6,1,4,white);line(6,6,9,9,white)
save('blocks/tnt_side')
canvas(16);box(0,0,16,16,'641d37')
for(let x=0;x<16;x+=4)for(let y=0;y<16;y+=4){
  box(x,y,3,3,'df3944');dot(x+1,y+1,'ff9165')
}
save('blocks/tnt_bottom')
disk(7.5,7.5,4,ink);star(7,7,2,'ffce63');dot(7,7,white)
save('blocks/tnt_top')
canvas(16)
for(let x of [2,12]){box(x,0,2,16,'855735');box(x,0,1,16,'eeb676')}
for(let y=1;y<16;y+=4){box(1,y,14,2,'8c5d3b');box(1,y,14,1,'e4b77d');dot(3,y,ink);dot(12,y,ink)}
save('blocks/ladder')
// Shop currencies, gathering tools and utility items.
for(const name of ['gold','iron','copper','netherite']){
  sprite(name+'_ingot',metals[name],[
    '','','','.......#######..','......#3333221#.','.....#33222221#.','....#332222210#.',
    '...#3322222100#.','..#3322222100#..','.#2222222100#...','.#111111100#....','.#00000000#.....','..########......'])
}
for(const name of ['wood','stone','iron','diamond','gold','copper','netherite']){
  const [shade,base,light,shine]=metals[name]
  for(const tool of ['axe','pickaxe']){
    canvas(16)
    line(2,12,11,3,'654139',2);line(2,12,11,3,'e7b577');dot(3,12,base)
    if(tool==='pickaxe'){
      line(4,2,9,2,base,2);line(10,3,12,5,base,2);box(12,6,2,5,base)
      line(4,2,9,2,light);line(10,3,13,6,light);line(13,7,13,11,light)
      dot(3,3,light);dot(5,2,shine);dot(13,9,shine);dot(12,10,shade)
    }else{
      line(7,2,11,6,base,3);line(6,3,10,7,light,2)
      line(5,4,9,8,shine);box(8,2,3,2,base);box(11,5,2,3,base)
      line(8,2,12,6,shade);dot(10,5,shine)
    }
    edge();save('items/'+name+'_'+tool)
  }
}
for(const [type,c] of Object.entries({empty:'344566',water:'46adff',lava:'ff802e',milk:'f5f3eb'})){
  sprite('bucket_'+type,[...metals.iron,c],[
    '','','..############..','.#332222222221#.','.#244444444441#.','.#344444444441#.',
    '..#2222222221#..','..#3100111100#..','..#2101221100#..','...#21122100#...',
    '...#21111100#...','...#21111100#...','....#322221#....','.....######.....'])
}
canvas(16);disk(7.5,8,5.5,'8e253c');disk(7,8,4.5,'f3622b');disk(7,8,3.5,'ffb02f')
line(4,6,5,2,'f86c2d',2);line(10,6,12,2,'ff9832');star(7,8,3,'fff7ae');star(7,8,1,white)
edge();save('items/fireball')
canvas(16);disk(8,8,5,'ad855f');disk(8,6,4,'d9b57a');disk(7,8,4.5,'efd7a4')
disk(7,6,3,'ffefcb');star(6,5,1);edge();save('items/egg')
canvas(16);line(3,12,12,3,'64403b',2);line(3,12,12,3,'d99859');edge();save('items/stick')
canvas(16);line(2,10,9,3,'a54522',4);line(2,10,9,3,'f4a33d',3)
for(let i=0;i<3;i++)line(4+i*2,8-i*2,5+i*2,9-i*2,'ffe299')
edge();save('items/bread')
canvas(16);disk(7,8,6,'145940');disk(7,7,5,'50bc65');disk(6,6,3,'95ec70')
star(5,5,2,'ddffd4');edge();save('items/slimeball')
canvas(16);star(7,7,6,'5b87eb');star(7,7,4,ice);star(7,7,2);edge();save('items/nether_star')
canvas(16);line(3,3,10,10,'758aac',2);line(3,3,10,10,white)
line(4,10,11,3,'97add0',2);line(4,10,11,3,white);dot(7,7,ink)
for(const x of [4,11]){disk(x,11,2.4,'dc4450');disk(x,11,1,ink);dot(x,9,'ff997d')}
edge();save('items/shears')
for(const [type,c] of Object.entries({normal:'a25343',enchanted:'9358cf'})){
  canvas(16);line(2,8,8,2,'e8d0bb',6);line(2,7,8,1,c,6);line(2,7,8,1,'fbbd63')
  line(5,11,11,5,'ffca74');star(8,6,2,type==='normal'?'ffcc70':ice)
  edge();save('items/book_'+type)
}
// Keep chest lids and clasps distinct in low light.
for(const type of ['normal','trapped','ender','double_normal','trapped_double']){
  const double=type.includes('double'),ender=type==='ender',trapped=type.startsWith('trapped')
  const length=double?30:14
  const wood=ender?'184359':'965638',trim=ender?'41e5d3':trapped?'fc505f':'ffd378'
  canvas(double?128:64,64);box(0,0,w,h,ink)
  for(const [x,size] of [[0,14],[14,length],[14+length,14],[28+length,length]]){
    for(const [y,height] of [[14,5],[33,10]]){
      box(x+1,y+1,size-2,height-2,wood)
      box(x+1,y+1,size-2,1,mix(wood,white,.21))
      for(let i=2;i<size-2;i+=5)box(x+i,y+2,1,height-3,mix(wood,ink,.3))
      for(let i of [1,size-2])dot(x+i,y+height-2,trim)
    }
    star(x+Math.floor(size/2),37,2,trim)
  }
  for(const x of [14,14+length]){
    box(x+1,1,length-2,12,wood);box(x+2,2,length-4,10,mix(wood,ink,.25))
    moon(x+length/2-1,7,4);star(x+length/2+2,5,1,trim)
  }
  box(0,0,6,5,trim);box(1,1,2,1,white);box(1,3,2,1,ink)
  save('entity/chest/'+type)
}
for(const cast of [false,true]){
  canvas(16);line(2,13,12,3,'839fc6');line(3,13,13,3,'3459a7')
  line(1,13,5,9,'714664',2);line(1,13,5,9,'c48265')
  box(6,11,2,2,ice);dot(13,2,white)
  if(!cast){box(13,4,1,7,'b0bfd2');box(12,10,3,2,'ec444c');box(12,9,3,1,white)}
  edge();save('items/fishing_rod_'+(cast?'cast':'uncast'))
}
canvas(16);line(2,13,12,3,'ceb88e')
for(let i=0;i<4;i++){line(9+i,2+i,13,2+i,'7da6e3');dot(13,2+i,white)}
line(9,2,13,2,white);box(2,10,1,4,ice);box(2,13,4,1,ice);dot(4,11,blue)
edge();save('items/arrow')
for(let frame=-1;frame<3;frame++){
  canvas(16)
  const tip=frame+1, string=frame<0?7:7-frame*2
  line(1,6+tip,5,3,'4280cf',2);line(5,3,10,3,'4280cf',2)
  line(10,3,12,6,'4280cf',2);line(12,6,12-tip,13,'4280cf',2)
  line(1,6+tip,5,3,ice);line(5,3,10,3,ice);line(10,3,12,6,ice)
  line(12,6,12-tip,13,ice);line(9,3,12,6,'865671',2)
  edge()
  line(1,7+tip,string,15-string,'acc5e2');line(string,15-string,13-tip,14,'acc5e2')
  if(frame>=0){
    line(string,15-string,13,2,'efe0bf')
    box(12,2,2,2,[ice,'ffdc6c','ff647e'][frame]);dot(14,1,white)
  }
  save('items/bow_'+(frame<0?'standby':'pulling_'+frame))
}
}
