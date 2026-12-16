export function lowFire({canvas,dot,save}){
  const block=name=>save('blocks/'+name)
  // The first-person view can crop out the bottom of the tile. Keep the
  // tips around the midpoint and the upper six rows completely clear.
  for(const soul of [false,true])for(const layer of [0,1]){
    const colors=soul?['086969','00aaaa','42e9e1','baffff']:['d03905','f66908','ffb317','fff478']
    const name=(soul?'soul_':'')+'fire_'+layer
    function flames(frames){
      canvas(16,16*frames)
      for(let f=0;f<frames;f++)for(let x=0;x<16;x++){
        const t=f*Math.PI/16+layer*Math.PI
        const a=x*Math.PI/8
        const height=Math.round(8.5+Math.sin(3*a+t)+.75*Math.sin(5*a-2*t))
        const core=Math.round(2+Math.sin(2*a-3*t))
        for(let y=0;y<height;y++){
          const shade=y<core ? 3 : Math.min(2,height-y-1)
          dot(x,16*f+15-y,colors[shade])
        }
      }
    }
    flames(32);block(name)
    if(!soul){flames(1);block(name+'_placeholder')}
  }
}

export function render({canvas,dot,save,mix}){
  lowFire({canvas,dot,save})
  const colors=['77cfff','b380ff','ffc45b','ff678c','45efb4']
  colors.forEach((color,i)=>{
    canvas(128)
    for(let x=0;x<128;x++)for(let y=0;y<128;y++){
      const u=x*Math.PI/64,v=y*Math.PI/64
      const band=(.5+.5*Math.sin(4*u+2*v+Math.sin(v*3)+.35*Math.cos(u*5)))**3
      const soft=(.5+.5*Math.sin(u*3-v*5))**2
      const level=.08+.68*band+.24*soft
      dot(x,y,mix('000000',color,level))
    }
    save('glint-'+(i+1))
  })
}
