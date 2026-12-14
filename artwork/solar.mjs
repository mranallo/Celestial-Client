// Solar-specific sprites, designed against the Bedrock 16-pixel item grid.
export function render({canvas,dot,box,line,disk,edge,save,sprite,mix,white}){
  const steel='817f88'
  const block=name=>save('blocks/'+name)
  const outline=name=>{edge();save('items/'+name)}

  // Keep the red TNT band and a small copper rivet on a plain steel cart.
  canvas(16)
  box(3,2,10,6,'a63630');box(3,2,10,1,'dc5942');box(3,4,10,2,'e4d8bc')
  for(const i of [4,7,10])dot(i,5,'503638')
  box(1,7,14,2,'c9c6bf');box(2,9,12,2,steel);box(3,11,10,1,'494650')
  box(4,12,2,2,steel);box(10,12,2,2,steel)
  box(2,8,12,1,'545158');box(7,8,2,2,'b4774d');dot(7,8,'e5b57e')
  outline('minecart_tnt')

  // Leave transparent margins around the smaller, green-eyed figure.
  sprite('totem',['865727','bc863c','e8bb63','ffe493','27834a'],[
    '................','................','................','......0000......',
    '.....033320.....','.....042240.....','.....012210.....','...0031221300...',
    '...0233333320...','....00122100....','......0220......','......0120......',
    '.......00.......'])
  // Bedrock cycles both layers over 32 frames. Keep the upper ten rows clear.
  for(const soul of [false,true])for(const layer of [0,1]){
    const colors=soul?['086969','00aaaa','42e9e1','baffff']:['d03905','f66908','ffb317','fff478']
    const name=(soul?'soul_':'')+'fire_'+layer
    function flames(frames){
      canvas(16,16*frames)
      for(let f=0;f<frames;f++)for(let x=0;x<16;x++){
        const t=f*Math.PI/16+layer*Math.PI
        const a=x*Math.PI/8
        const height=Math.round(3.5+1.5*Math.sin(3*a+t)+Math.sin(5*a-2*t))
        for(let y=0;y<height;y++){
          const shade=Math.min(3,height-y-1)
          dot(x,16*f+15-y,colors[shade])
        }
      }
    }
    flames(32);block(name)
    if(!soul){flames(1);block(name+'_placeholder')}
  }
  for(const [kind,c] of Object.entries({potion_bottle_heal:'ff3e55',
    potion_bottle_regeneration:'ff80bc',potion_bottle_moveSpeed:'6fe8ff',potion_bottle_damageBoost:'d04128',
    potion_bottle_fireResistance:'ff9826',potion_bottle_poison:'53aa58',potion_bottle_weakness:'8987a4',
    potion_bottle_harm:'a23c6c',potion_bottle_slowFall:'eee9d5'})){
    for(const splash of [true,false]){
      canvas(16);disk(7,10,4.8,'a9c3dc');disk(7,10,3.8,mix(c,'afa6a0',.16))
      box(6,3,3,4,'e8edf6');box(5,3,5,1,steel)
      if(splash){line(6,4,9,1,'d5dee5',2);line(8,1,11,4,'a87552')}
      else box(6,1,3,2,'bc7142')
      box(5,8,1,2,white);box(7,13,2,1,mix(c,'493b48',.32));
      outline(splash?kind.replace('bottle_','bottle_splash_'):kind)
    }
  }
}
