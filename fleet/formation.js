// Browser-only layout study. The four panels share screen coordinates and
// simulated readings. The marker positions never depend on label placement.
const formationStyles=[
 ['Adaptive displacement','','Move each reading horizontally, keeping its height relative to the symbol.'],
 ['Leader lines','','Move both readings together and connect the pair to its symbol.'],
 ['Vertical stacking','','Stack speed above and altitude below without moving either sideways.'],
 ['Hybrid placement','','Try centered readings, small lateral shifts, then connected pairs in nearby free space.']
]
const formationMemory=[new Map(),new Map(),new Map(),new Map()]
let inspected=-1
function setupFormation(){
 document.title='09B · Close formation comparison'
 document.querySelector('h1').textContent='Close formations · Contact labels'
 $('switch').href='#tactical';$('switch').textContent='Aspect & closure'
 $('keys').textContent='Simulated tracks · Click to enlarge · A–D / Esc'
 for(const key of ['zoom','speed','hdg','alt','state','scope','vectorColor','readoutColor','traffic'])
  $(key).parentElement.hidden=true
 document.querySelector('nav').insertAdjacentHTML('afterbegin',`
  <label>Aircraft <select id="groupSize"><option>2</option><option selected>4</option><option>8</option><option>16</option></select></label>
  <label>Formation <select id="pattern"><option>Cluster</option><option>Line abreast</option><option>Trail</option><option>Diagonal</option></select></label>
  <label>Spacing <input id="spacing" type="range" min="0" max="100" value="28"><output id="spacingText"></output></label>
  <button id="merge">Exact overlap</button>
  <label>Selected <select id="selectedTrack"></select></label>
  <label>Position <select id="position"><option>Center</option><option>Left edge</option><option>Right edge</option></select></label>`)
 $('groupSize').onchange=()=>{setTrackOptions();draw()}
 for(const key of ['pattern','position','selectedTrack'])$(key).onchange=()=>draw()
 $('spacing').oninput=()=>{play(false);time=Math.acos(+$('spacing').value/50-1)*5/Math.PI;draw()}
 $('merge').onclick=()=>{$('spacing').value=0;$('spacing').oninput()}
 if(custom){
  document.title=document.querySelector('h1').textContent='0.13 · TSD reading size'
  $('switch').hidden=true
  $('keys').textContent='Preview only · Click a display to enlarge · A / B / Esc'
  document.querySelector('nav').insertAdjacentHTML('beforebegin',`
   <nav>
    <label>Selected aircraft <input type="range" id="primarySize" min="90" max="130" step="5" value="120"><output id="primaryPct"></output></label>
    <label>Other aircraft <input type="range" id="otherSize" min="90" max="130" step="5" value="110"><output id="otherPct"></output></label>
    <button id="defaults">Match installed sizes</button>
   </nav>`)
  $('primarySize').oninput=$('otherSize').oninput=()=>{formationMemory[1].clear();draw()}
  $('defaults').onclick=()=>{$('primarySize').value=$('otherSize').value=100;$('primarySize').oninput()}
 }
 setTrackOptions()
}
function setTrackOptions(){
 const prev=$('selectedTrack').selectedIndex
 $('selectedTrack').replaceChildren(...Array.from({length:+$('groupSize').value},(_,i)=>new Option('#'+(i+1),i)))
 $('selectedTrack').selectedIndex=Math.max(0,Math.min(prev,+$('groupSize').value-1))
 inspected=-1
 for(const m of formationMemory)m.clear()
}
function resetFormation(){
 if(custom){$('primarySize').value=120;$('otherSize').value=110}
 $('groupSize').value=4;$('pattern').selectedIndex=$('position').selectedIndex=$('units').selectedIndex=0
 $('spacing').value=28;time=Math.acos(-.44)*5/Math.PI;setTrackOptions();$('selectedTrack').selectedIndex=0
 unitsChanged();focus(-1)
}
function inspectFormation(p,i){
 p.canvas.onpointermove=e=>{
  if(playing)return
  const b=p.canvas.getBoundingClientRect()
  const x=(e.clientX-b.left)*w/b.width,y=(e.clientY-b.top)*h/b.height
  const hit=p.readings?.find(q=>Math.abs(q.x-x)<q.hw&&Math.abs(q.y-y)<q.hh)
  const id=hit?hit.t.id:-1
  if(inspected!==id){inspected=id;draw()}
 }
 p.canvas.onpointerleave=()=>{if(inspected!==-1){inspected=-1;draw()}}
}
function drawFormation(){
 if(custom){
  $('primaryPct').value=$('primarySize').value+'%'
  $('otherPct').value=$('otherSize').value+'%'
 }
 const n=+$('groupSize').value,pattern=$('pattern').selectedIndex,edge=$('position').selectedIndex
 const columns=pattern===0?Math.ceil(Math.sqrt(n)):pattern===2?1:n
 const rows=pattern===0?Math.ceil(n/columns):pattern===1?1:n
 if(playing){
  inspected=-1
   $('spacing').value=Math.round(50+50*Math.cos(time*Math.PI/5))
 }
 const spacing=+$('spacing').value/100
 const sw=Math.min(72,260/(columns-1)),sh=Math.min(66,170/(rows-1))
 const dx=sw*spacing,dy=sh*spacing
 const cx=edge===0?c+24:edge===1?16+(columns-1)*dx/2:w-16-(columns-1)*dx/2
 const midY=Math.max(104,72+(rows-1)*dy/2)
 const tracks=Array.from({length:n},(_,id)=>{
  const col=id%columns,row=pattern===3?id:Math.floor(id/columns)
  const x=cx+(col-(columns-1)/2)*dx,y=midY+(row-(rows-1)/2)*dy
  const speed=400+(id*47)%231,alt=7466+(id*1787)%22100
  return {x,y,id,speed,alt,selected:id===$('selectedTrack').selectedIndex,
   angle:(-28+id%4*11)*rad,values:[air(speed)+(metric()?' KM/H':' KT'),heightValue(alt)+(metric()?' M':' FT')]}
 })
 $('spacingText').value=Math.round(spacing*100)+'%'
 const primary=tracks.find(t=>t.selected)
 const dx0=primary.x-c,dy0=primary.y-cy,hdg=+$('hdg').value
 const bearing=hdg+Math.atan2(dx0,-dy0)/rad
 const vc=air(360*Math.cos((hdg-bearing)*rad)-primary.speed*Math.cos(primary.angle+(hdg+90-bearing)*rad))
 const d=primary.speed*.000514444*30*r/10
 $('note').textContent=inspected>=0?`Track #${inspected+1} · ${tracks[inspected].values.join(' · ')}`:
   custom?'Both displays use Hybrid D. Only the speed and altitude text changes size.':
   focusIndex>=0?formationStyles[focusIndex][2]:spacing?'Move spacing to zero or press Play to converge and separate.':'Exact overlap · All symbols share one position. Hover a reading to identify its pair.'
 tracks.sort((a,b)=>Number(b.selected)-Number(a.selected))
 panels.forEach((p,i)=>{
  if(tiles[i].hidden)return
  const {g,arc,path}=p
  g.drawImage(base.canvas,0,0,w,h)
  g.save();g.beginPath();g.rect(4,26,w-8,264);g.clip()
  vector(p,1,primary.x,primary.y,primary.angle,d,primary.speed)
  const labels=placeFormation(p,custom?3:i,tracks,hdg,i)
  p.readings=labels
  for(const q of labels)if(q.leader)leader(p,q)
  path(`M${c} 149l4 15 -4 -2 -4 2Z`,green,green)
  for(let j=n-1;j>=0;j--){
   const t=tracks[j]
   if(t.selected)arc(t.x,t.y,9.33,green,1.05)
   g.save();g.translate(t.x,t.y);g.rotate(t.angle)
   g.fillStyle=hostile;g.fill(targetShape);g.restore()
  }
  for(const q of labels){
   g.font=`${q.size}px Chakra, sans-serif`
   g.fillStyle=q.t.selected?green:hostile
   thinReading(g,q.value,q.x,q.y)
  }
  if(inspected>=0){
   const t=tracks.find(t=>t.id===inspected)
   arc(t.x,t.y,7,ice,1)
   for(const q of labels)if(q.t===t){
    p.line(q.x-q.hw,q.y+q.hh,q.x+q.hw,q.y+q.hh,ice,.85)
    if(!q.paired||q.leader)leader(p,q,ice)
   }
  }
  g.restore()
  corners(p,hdg,10,0,true,Math.hypot(dx0,dy0)*10/r,bearing,vc,'',i)
  const counter=tiles[i].querySelector('em')
  counter.textContent=`${labels.length} / ${2*n} readings`
  counter.style.color=labels.length===2*n?green:amber
 })
}
function leader(p,q,ink=q.t.selected?green:hostile){
 const {x,y}=q.t,endY=q.leader?q.y+q.hh:y<q.y?q.y-q.hh:q.y+q.hh
 const endX=q.x+Math.sign(x-q.x)*Math.min(q.hw,Math.abs(x-q.x))
 const dx=endX-x,dy=endY-y,len=Math.hypot(dx,dy),start=q.t.selected?10:6
 if(len>start)p.line(x+dx*start/len,y+dy*start/len,endX,endY,ink,.85)
}
function placeFormation(p,mode,tracks,hdg,panel=mode){
 const used=[{x:c,y:cy,hw:10,hh:12}],out=[],memory=formationMemory[panel]
 const selectedScale=custom&&panel===1?+$('primarySize').value/100:1
 const otherScale=custom&&panel===1?+$('otherSize').value/100:1
 for(const x of [44,w-44])for(const y of [47,269])used.push({x,y,hw:38,hh:19})
 for(let i=0;i<4;i++){
  const a=(90*i-hdg)*rad
  used.push({x:c+Math.sin(a)*(r-14),y:cy-Math.cos(a)*(r-14),hw:6,hh:7})
 }
 for(const t of tracks)used.push({x:t.x,y:t.y,hw:t.selected?10:6,hh:t.selected?10:6})
 const free=q=>q.x-q.hw>=5&&q.x+q.hw<=w-5&&q.y-q.hh>=27&&q.y+q.hh<=289&&
  !used.some(b=>Math.abs(b.x-q.x)<b.hw+q.hw&&Math.abs(b.y-q.y)<b.hh+q.hh)
 for(const t of tracks){
  const size=t.selected?8.91*selectedScale:7.695*otherScale,hh=size*.48+1,offset=(t.selected?12:7)+hh
  p.g.font=`${size}px Chakra, sans-serif`
  const pair=t.values.map((value,j)=>({t,value,size,hw:p.g.measureText(value).width/2+1.4,hh,x:t.x,y:t.y+(j?offset:-offset)}))
  const put=q=>{out.push(q);used.push(q)}
  const sign=t.x<tracks[0].x?-1:t.x>tracks[0].x?1:t.id%2?-1:1
  const close=mode===1&&tracks.some(b=>b!==t&&Math.abs(t.x-b.x)<42&&Math.abs(t.y-b.y)<35)
  if(!close&&pair.every(free)){pair.forEach(put);memory.delete(t.id);continue}
  if(mode===0||mode===2){
   pair.forEach((q,j)=>{
    const ox=q.x,oy=q.y
    for(let d=0;d<420;d+=3){
     for(const side of [sign,-sign]){
      if(mode===0)q.x=ox+d*side
      else q.y=oy+d*(j?1:-1)
      if(free(q)){put(q);return}
      if(mode===2)break
     }
    }
   })
   continue
  }
  if(mode===3){
   // Keep either original reading when both lines fit with small independent shifts.
   const local=pair.map((q,j)=>{
    if(t.selected){
     for(let dy=0;dy<=27;dy+=3){
      const vertical={...q,y:q.y+dy*(j?1:-1)}
      if(free(vertical))return vertical
     }
    }
    for(const dx of [0,5,-5,10,-10,15,-15]){
     const shifted={...q,x:q.x+dx*sign}
     if(free(shifted))return shifted
    }
   })
   if(local.every(Boolean)){local.forEach(put);memory.delete(t.id);continue}
  }
  const hw=Math.max(pair[0].hw,pair[1].hw)
  const slot={x:0,y:0,hw,hh:hh*2+1}
  function trySlot(dx,dy){
   slot.x=t.x+dx;slot.y=t.y+dy
   if(!free(slot))return false
   used.push(slot)
   pair.forEach((q,j)=>out.push({...q,x:slot.x,y:slot.y+(j?hh:-hh),hw,leader:j===0,paired:true}))
   memory.set(t.id,[dx,dy])
   return true
  }
  const previous=memory.get(t.id)
  if(playing&&previous&&trySlot(...previous))continue
  // Search expanding rings. Prefer lateral leaders, then try the gaps
  // above and below. Cache a successful relative anchor during playback.
  search:for(let radius=hw+(mode===1?23:10);radius<310;radius+=6){
   for(let j=0;j<24;j++){
    const a=(j%2?1:-1)*Math.ceil(j/2)*Math.PI/12
    if(trySlot(sign*radius*Math.cos(a),radius*Math.sin(a)))break search
   }
  }
 }
 return out
}
