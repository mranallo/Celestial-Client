// Native 16×16 inventory sprites. Use the same eight-pixel head on the
// figurine, inventory helmets and the front of each worn helmet.
export function render({canvas,dot,box,line,disk,star,edge,save,mix}){
  const ink='19171e', gold='ffca54', white='fff8eb'
  const tabby={
    '#':ink, d:'514b50', g:'81797a', s:'b2a9a4', w:white, c:'e1d7ce',
    r:'cd8581', p:'efa39b', a:'f6bc4a', t:'478d84', i:'d4d5cf'
  }
  const black={...tabby,d:'201f26',g:'313037',s:'47464c',w:'39383c',c:'292830',
    r:'975e66',p:'c57e7a',a:'c3d878',t:'775142',i:'e3b66a'}
  function stamp(x,y,rows,p){
    rows.forEach((row,j)=>[...row].forEach((ch,i)=>{
      if(ch==='.')return
      if(!p[ch])throw Error('Unknown palette key '+ch)
      dot(x+i,y+j,p[ch])
    }))
  }
  function item(name){edge(ink);save('items/'+name)}
  const face=[
    'gg####gg',
    'srggggrs',
    'ggswcggg',
    'ga#ww#ag',
    'ca#ww#ag',
    'wwwppwwc',
    'swwccwwg',
    'ccwwwwcc'
  ]
  const chest=[
    'sgwwwwgs','gttttttg','gwciicwg','gswddwsg',
    'dscwwcsd','ggcwwcgg','sgcwwcgs','sggccggs',
    'gggccggg','dggggggd','ddggggdd'
  ]
  const leg=['sggd','sggd','gggd','dggd','gggd','sggd','sggd','gggd','dggd','gggd','sggd']
  const sock=['gggd','sggd','cccc','wwww','wcwc']
  const sleeve=['sssg','sggg','ddgg','sggg','gggd']
  const paw=['.p.p.','p...p','..p..','.ppp.']
  canvas(16)
  stamp(4,2,face,tabby)
  stamp(5,10,['tttttt','gwiwwg','gwccwg','cw##wc'],tabby)
  item('totem')
  canvas(16)
  box(0,0,16,16,'29262a')
  disk(7.5,7.5,7,'856640');disk(7.5,7.5,6,'393336')
  stamp(4,3,face,tabby);stamp(5,11,['tttttt','gwiwwg','gwccwg'],tabby)
  star(2,5,1,gold);star(13,10,1,white);save('pack_icon',16)

  for(const [metal,p] of [['diamond',black],['netherite',tabby]]){
    const name=part=>metal+'_'+part
    canvas(16)
    stamp(4,4,face,p);item(name('helmet'))
    canvas(16)
    stamp(4,3,chest.slice(0,10),p)
    stamp(1,2,sleeve,p);stamp(11,2,sleeve,p)
    box(6,3,4,1,null);item(name('chestplate'))
    canvas(16)
    stamp(3,3,leg,p);stamp(9,3,leg,p)
    box(3,2,10,2,p.g);box(3,2,10,1,p.s);box(3,4,10,1,p.d)
    item(name('leggings'))
    canvas(16)
    for(const x of [2,10]){
      stamp(x,4,leg.slice(0,4),p)
      stamp(x,8,sock,p)
      box(x===2?1:14,10,1,3,p.c);dot(x===2?1:14,11,p.w)
    }
    item(name('boots'))

    // 64×32 armor atlas. Only the collar carries color, with plain fur
    // at the seams and a single pair of tabby stripes on each shoulder.
    canvas(64,32)
    box(8,0,8,8,p.g)
    for(const x of [9,11,14])box(x,2,1,4,p.d)
    for(const x of [0,16,24]){
      box(x,8,8,7,p.g)
      box(x,10,8,1,p.d);box(x,12,8,1,p.d)
      box(x,14,8,1,p.s)
    }
    stamp(8,8,face,p)
    box(20,16,8,4,p.g);box(22,17,4,2,null)
    box(16,20,24,11,p.g)
    stamp(20,20,chest,p)
    box(32,21,8,1,p.t)
    for(const x of [32,35,38])box(x,23,1,3,p.d)
    box(44,16,4,4,p.s)
    for(let x=0;x<16;x+=4){
      stamp(40+x,20,sleeve,p)
      stamp(x,27,sock,p)
    }
    stamp(8,16,['pccp','cccc','cppc','cppc'],p)
    save('models/armor/'+name('1'))
    canvas(64,32)
    box(16,29,24,3,p.g);box(16,29,24,1,p.d)
    box(4,16,8,4,p.g)
    for(let x=0;x<16;x+=4)stamp(x,20,leg,p)
    save('models/armor/'+name('2'))
  }

  // Two-tone claw silhouettes with a hooked tip and short hilt. The edge,
  // midtone and shadow identify the material at normal inventory scale.
  const metals={
    wood:['68412d','ad784c','e0b578'],stone:['514b4a','8e8881','c3bbb1'],
    copper:['814435','cd734e','ffbc84'],iron:['67646a','bababb','fffdf4'],
    gold:['905122','e7a537','fff18d'],diamond:['25716c','46c9b3','c3f8e8'],
    netherite:['473844','8e7787','e6d6db']
  }
  for(const [material,[d,m,h]] of Object.entries(metals)){
    const pal={d,m,h,w:'a27450',b:'613f32',a:gold}
    canvas(16)
    stamp(1,2,[
      '.........hhhhh',
      '.......hhmmd..',
      '......hmmdd...',
      '.....hmmd.....',
      '....hmmd......',
      '....hmd.......',
      '..h.hmd.......',
      '..mhmd........',
      '...dadmh......',
      '..wb..dm......',
      '.wb...........',
      'mb............',
      'd.............'
    ],pal)
    item(material+'_sword')
    canvas(16)
    stamp(1,1,[
      '........hm..',
      '......hhmmd.',
      '.....hmmmmdh',
      '....hmmdadm.',
      '....hmd.bwh.',
      '....hd.wb..h',
      '....h.wb....',
      '.....wb.....',
      '....wb......',
      '...wb.......',
      '..wb........',
      '.wb.........',
      'mb..........',
      'd...........'
    ],pal)
    item(material+'_axe')
    canvas(16)
    stamp(1,1,[
      '...........hhh','..........hmmd','.........hmmd.',
      '.........mmd..','........amd...','.......wb.....',
      '......wb......','.....wb.......','....wb........',
      '...wb.........','..wb..........','.wb...........',
      'wb............','d.............'
    ],pal)
    item('spear/'+material+'_spear')
  }
  canvas(16)
  stamp(1,1,[
    '.......h..h...','......hmhhmh..','.....hmssmsmh.',
    '....hmsddssmh.','.....msaadsmmh','....hmsaadsmh.',
    '.....hmsddmh..','.....bwhmmh...','....bw..hd....',
    '...bw.........','..bw..........','.bw...........',
    'mb............','d.............'
  ],{h:'f4e9d5',s:'847b7b',m:'b7ac9f',d:'484249',a:gold,b:'5d433a',w:'b67c52'})
  item('mace')

  // Tortoiseshell bow. A white, gold and orange wrap marks draw progress.
  for(let stage=-1;stage<3;stage++){
    canvas(16)
    const pull=Math.max(0,stage)
    const accent=['d8b679',white,gold,'ef7047'][stage+1]
    const wood='865438',tip='ebdaba'
    const x=6-pull,y=9+pull
    line(1,4,x,y,'b8ada4');line(x,y,11,14,'b8ada4')
    line(1,4,7,2,wood,2);line(7,2,12,7,wood,2);line(12,7,11,13,wood,2)
    line(2,4,7,2,'be8959');line(8,3,12,7,'c99d71')
    line(8,4,10,6,accent,2)
    dot(1,4,tip);dot(11,14,tip)
    if(stage>=0){
      line(x,y,13,2,tip)
      stamp(11,1,['.aa','.aa','a..'],{a:accent})
      dot(x-1,y,accent);dot(x,y+1,accent)
    }
    item(stage<0?'bow_standby':'bow_pulling_'+stage)
  }
  canvas(16)
  line(3,12,12,3,'976b50')
  stamp(10,1,['..hh','.hmm','hmm.','hd..'],{h:white,m:'c1b5aa',d:'78717a'})
  stamp(1,10,['..w.','.ww.','wwww','.ww.'],{w:'ece4d8'})
  item('arrow')

  for(const [state,draw] of Object.entries({standby:0,pulling_0:1,pulling_1:2,pulling_2:3,arrow:3,firework:3})){
    canvas(16)
    const wrap=['e4dbcd','f5d58b','f5a34b','ce5e39'][draw]
    line(3,2,8-draw,7+draw,'d7cec2')
    line(8-draw,7+draw,13,12,'d7cec2')
    line(2,12,10,4,'6e4738',2);line(1,12,9,4,'b08457')
    line(3,1,8,2,'936542',2);line(8,2,12,6,'936542',2);line(12,6,13,11,'936542',2)
    line(4,1,8,2,'e3c79d');line(13,6,14,10,'e3c79d')
    line(2,2,4,2,white);line(13,11,13,13,white)
    line(8,4,10,6,wrap)
    if(state==='arrow' || state==='firework'){
      line(5,10,12,3,white)
      if(state==='firework')stamp(10,1,['..rr','.rwr','rwr.','wr..'],{r:'d44238',w:white})
      else stamp(11,1,['.hh','hhh','h..'],{h:white})
    }
    item('crossbow_'+state)
  }
  canvas(16)
  line(1,14,10,5,'447e77');line(2,14,10,6,'74b5a0')
  line(7,4,11,8,'51877f',2)
  for(const [x,y] of [[7,4],[10,5],[11,8]]){
    line(x,y,x+3,y-3,'94d7bd')
    line(x+1,y,x+2,y-1,'4c9992');dot(x+3,y-3,white)
  }
  dot(8,7,gold);item('trident')
  canvas(16)
  disk(7.5,7.5,5.5,'7e8da7');disk(7,7,5,'c6cddd')
  stamp(3,4,['..wwww...','.w....ww.','w..www..w','w.w..sw.w','w.wsssw.w',
             '.w.www..w','.ww....w.','...wwww..'],{s:'94acc3',w:white})
  item('wind_charge')
  for(const cast of [false,true]){
    canvas(16)
    line(1,14,12,3,'896143');line(1,13,12,2,'bb9565')
    line(2,13,5,10,'513631');box(4,11,2,2,'a9a497')
    if(!cast){
      line(12,3,12,10,'d5d2cd');box(11,9,3,2,'bc4f39');box(11,11,3,1,white)
    }
    item(cast?'fishing_rod_cast':'fishing_rod_uncast')
  }

  // Compact consumables and a yarn snowball.
  canvas(16)
  disk(7.5,7.5,5.8,'275355');disk(7,7,5,'398d82')
  disk(6,6,3,'71c7ad')
  stamp(3,5,['..#####..','.haa#aah.','haaa#aaah','.haa#aah.','..#####..'],
    {'#':ink,a:gold,h:'ffe99c'})
  dot(5,4,white)
  item('ender_pearl')
  canvas(16)
  disk(7,7,5.5,'918c95');disk(7,6,5,'d7d4d6');disk(6,5,3,white)
  for(let i=0;i<2;i++){
    line(3,5+i*2,7,2+i*2,'bab6bf')
    line(5+i*3,10,9+i*3,6,'bab6bf')
  }
  box(8,12,5,1,'bcb6bb');dot(13,11,'bcb6bb')
  item('snowball')
  for(const [kind,c] of [['apple_golden',['aa5b24','eea635','ffdb68','fffac4']],
                         ['apple',['862b35','c74143','ef6754','ffd4a0']]]){
    canvas(16)
    line(7,5,9,1,'815438');line(6,3,4,2,'728d46',2)
    for(const x of [5,10]){
      disk(x,8,3.7,c[0]);disk(x,10,3,c[0]);disk(x,8,3,c[1])
      disk(x,7,2.8,c[2]);box(x===5?3:11,4,2,2,c[2])
    }
    box(5,6,6,6,c[2]);stamp(5,6,paw,{p:c[0]})
    box(4,6,1,2,c[3]);dot(5,5,c[3])
    item(kind)
  }
  for(const [metal,base,accent] of [['diamond','308e88','a0ead9'],['netherite','423943','92848b']]){
    canvas(16)
    box(0,0,16,16,mix(ink,base,.6));box(1,1,14,14,base)
    box(1,1,14,1,accent);box(1,1,1,14,accent)
    box(2,2,12,12,mix(base,accent,.32))
    stamp(5,6,paw,{p:base})
    save('blocks/'+metal+'_block')
  }

  // One continuous polar sky. Every cube edge uses the same 3D direction
  // on both faces. Keep stars and the constellation inside each face.
  let seed=109
  function random(){
    seed=(Math.imul(seed,1664525)+1013904223)>>>0
    return seed/4294967296
  }
  for(let f=0;f<6;f++){
    canvas(512)
    for(let j=0;j<512;j++)for(let i=0;i<512;i++){
      const u=(2*i-511)/511,v=(511-2*j)/511
      const [x,y,z]=[[u,v,1],[1,v,-u],[-u,v,-1],[-1,v,u],[u,1,-v],[u,-1,v]][f]
      const altitude=y/Math.hypot(x,y,z), a=Math.atan2(x,z)
      const ribbon=.28+.115*Math.sin(a*4)+.045*Math.sin(a*11)+.016*Math.sin(a*21)
      const d=altitude-ribbon
      const folds=.75+.13*Math.sin(a*63)+.07*Math.cos(a*167)+.05*Math.cos(a*301)
      const glow=folds*Math.exp(-Math.abs(d)*(d>0?6:32))
      const haze=Math.exp(-Math.abs(altitude)*3)
      let tone=mix('04091e','244174',haze)
      tone=mix(tone,'194174',.7*Math.exp(-Math.abs(d)*4))
      tone=mix(tone,'15ffcb',Math.min(1,glow*.83))
      dot(i,j,tone)
    }
    for(let k=0;k<1350;k++){
      const x=6+Math.floor(random()*500),y=6+Math.floor(random()*500)
      const color=[gold,'d3f6ff','83d7f4','95aafa'][k%4]
      if(k%85===0)star(x,y,k%170===0?3:2,color)
      else dot(x,y,mix('26517c',color,random()**3))
    }
    if(f===0){
      const outline=[[191,123],[194,51],[229,79],[272,77],[309,47],[315,126],
                     [280,158],[248,165],[213,151],[191,123]]
      for(let k=1;k<outline.length;k++)line(...outline[k-1],...outline[k],'beaa7e')
      for(const [x,y] of [...outline,[220,110],[279,109],[250,130]]){
        star(x,y,5,gold);star(x,y,2,white)
      }
    }
    save('environment/overworld_cubemap/cubemap_'+f)
  }
}
