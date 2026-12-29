// Browser study only. Initial mission ownership is a fixture, never a live
// source for the plugin. No clearance or runway availability is inferred.
face='Chakra'
const el=id=>document.getElementById(id)
const maps=[
 ['terrain-local.png',81920,81920,'Maris Airport','Escalation'],
 ['terrain-local-ignus.png',163840,81920,'Feldspar International Airport','Terminal Control'],
 ['terrain-local-inverno.png',163840,163840,'Borealis International Airport','Cold Front']
]
const w=421.4847,h=296,c=w/2,cy=158,radius=125.5,rad=Math.PI/180
const cyan='#86efff',shade='#031921',red='#ff806c'
const own={ink:cyan},enemy={ink:'#ff786c'},unknown={ink:'#c4d2d7'}
const p=pen(w,h),{canvas,g,box,line,arc,path,text}=p
const choices=[...document.querySelectorAll('.choice')]
const metric=()=>!el('units').selectedIndex
const course=a=>String((Math.round(a)%360+360)%360).padStart(3,'0')+'°'
const distance=(km,zoom=false)=>metric()?(zoom?km:km.toFixed(1))+' KM':(km/1.852).toFixed(1)+' NM'
const measure=m=>Math.round(metric()?m:m/.3048)
const height=m=>measure(m)+(metric()?' M':' FT')
const speed=v=>Math.round(metric()?v:v/1.852)+(metric()?' KM/H':' KT')
const mapScale=range=>radius/(range*1000)
const trueWidth=()=>el('widthMode').value==='true'
let fields=[],terrain,km=10,mode=1,before=false,aligned=false
const selected=()=>fields[el('base').selectedIndex]
function affiliation(field){
 const owner=field===selected()&&el('owner').value||field.owner
 if(owner==='hidden')return null
 if(owner!=='Boscali'&&owner!=='Primeva')return unknown
 return owner===el('side').value?own:enemy
}
canvas.setAttribute('role','img')
el('monitor').append(canvas)

function strip([x,z,endX,endZ,width,reversible,landing,takeoff]){
 const length=Math.hypot(endX-x,endZ-z)
 const a=Math.atan2(endX-x,endZ-z)
 return {x:(x+endX)/2,z:(z+endZ)/2,length,width,a,reversible,landing,takeoff}
}
// Set up an example flight on the approach side of the main strip.
// For coastal fields, use the reciprocal approach if the original would
// put the preview aircraft on top of the icon at the widest range.
function approach(t,width,depth,aligned){
 const u=Math.sin(t.a),v=Math.cos(t.a)
 const dx=-u+(aligned?0:-.19*v),dz=-v+(aligned?0:.19*u)
 const space=(x,d,span)=>d===0?Infinity:(Math.sign(d)*span/2-x)/d
 const limit=s=>Math.min(space(t.x,s*dx,width),space(t.z,s*dz,depth))
 const reverse=t.reversible&&limit(1)<16000&&limit(-1)>limit(1)
 const sign=reverse?-1:1
 return {dx:dx*sign,dz:dz*sign,limit:limit(sign),a:t.a+(reverse?Math.PI:0)}
}
function setMap(){
 const i=el('world').selectedIndex,[file,width,depth,example]=maps[i]
 el('mission').textContent=maps[i][4]
 fields=window.runwayExamples[i].map(({name,strips,owner})=>{
  const lanes=strips.map(strip).filter(t=>t.length>0&&(t.landing||t.takeoff))
  lanes.sort((a,b)=>b.landing-a.landing||b.length-a.length)
  const paths=lanes.length?[false,true].map(onAxis=>approach(lanes[0],width,depth,onAxis)):[]
  return {name,lanes,owner,paths}
 }).filter(f=>f.lanes.length)
 el('base').replaceChildren(...fields.map(f=>new Option(f.name)))
 el('base').value=example
 const image=terrain=new Image()
 image.onload=()=>{
  if(terrain!==image)return
  if(image.naturalWidth*depth!==image.naturalHeight*width)image.onerror()
  else render()
 }
 image.onerror=()=>{
  if(terrain!==image)return
  el('error').hidden=false
  el('error').textContent='The local terrain is unavailable. Showing the runway geometry on a blank scope.'
  terrain=null
  render()
 }
 el('error').hidden=true
 image.src=file
 setField()
}
function setField(){
 el('owner').value=''
 offsetApproach()
}
function offsetApproach(){
 aligned=false
 el('heading').value=(Math.round(selected().paths[0].a/rad)+360-24)%360
 render()
}
function viewpoint(){
 const [,width,depth]=maps[el('world').selectedIndex]
 const focus=selected().lanes[0],hdg=+el('heading').value,k=mapScale(km)
 const {dx,dz,limit,a}=selected().paths[+aligned]
 const reach=Math.min(km*530,limit)
 const east=focus.x+dx*reach,north=focus.z+dz*reach
 const co=Math.cos(hdg*rad),si=Math.sin(hdg*rad)
 const project=(x,z)=>[c+k*((x-east)*co-(z-north)*si),cy-k*((x-east)*si+(z-north)*co)]
 const reference=a/rad-24
 const traffic=el('traffic').checked?[
  [-59,.73,139,731,2650],[103,.8,223,586,1490],[210,.65,300,644,3340]
 ].map(([az,fraction,direction,v,alt])=>{
  const bearing=reference+az,a=(bearing-hdg)*rad
  return {x:c+radius*fraction*Math.sin(a),y:cy-radius*fraction*Math.cos(a),
   bearing,heading:reference+direction,v,alt,fraction}
 }):[]
 return {width,depth,east,north,k,hdg,project,focus,traffic,approachAngle:a-hdg*rad}
}
function scope({width,depth,east,north,k,hdg}){
 box(0,0,w,h,dark);box(1,1,w-2,h-2,edge,false)
 g.save();g.beginPath();g.rect(4,26,w-8,264);g.clip()
 box(0,0,w,h,'#030e12')
 if(terrain?.naturalWidth){
  g.save();g.translate(c,cy);g.rotate(-hdg*rad)
  g.imageSmoothingQuality='high'
  g.drawImage(terrain,(-width/2-east)*k,(north-depth/2)*k,width*k,depth*k)
  g.restore()
  g.globalCompositeOperation='multiply';box(0,0,w,h,'#24945f')
  g.globalCompositeOperation='screen';box(0,0,w,h,'#021014')
  g.globalCompositeOperation='source-over'
 }
 g.beginPath();g.moveTo(c,cy);g.arc(c,cy,radius,-125*rad,-55*rad);g.closePath()
 g.fillStyle='#23e6bd13';g.fill()
 for(let j=1;j<4;j++)arc(c,cy,radius*j/4,'#67c28a73',.83)
 g.setLineDash([3.8,2.7]);arc(c,cy,radius,dim,1);g.setLineDash([])
}
// Terrain, endpoints and pavement all use the same metres-to-page conversion.
// The optional visibility aid widens thin strips without moving either end.
function dimensions(t,k){
 const length=t.length*k,width=t.width*k
 if(trueWidth())return {length,width}
 const visible=Math.min(5,Math.max(1.2,.82*Math.sqrt(length)))
 return {length,width:Math.max(width,visible)}
}
function mark(p,style,length,width,side){
 const {box,g}=p,{ink}=side
 const h=length/2,b=width/2
 // Filled paths have no end caps extending past the projected thresholds.
 if(side===enemy){
  const tip=Math.min(b,length*.21)
  g.beginPath();g.moveTo(0,-h);g.lineTo(b,-h+tip);g.lineTo(b,h-tip)
  g.lineTo(0,h);g.lineTo(-b,h-tip);g.lineTo(-b,-h+tip);g.closePath()
  g.fillStyle=ink;g.fill()
 }else box(-b,-h,width,length,ink)
 if(side===unknown){
  if(width>=1.8)box(-b*.3,-h,.6*b,length,shade)
  return
 }
 if(style===0||length<7)return
 if(width>=2.4){
  const inset=Math.min(1.2,width*.27),cap=side===enemy?b+inset:inset
  box(-b+inset,-h+cap,width-2*inset,length-2*cap,shade)
  if(side===enemy){
   if(width>=4&&length>=14)box(-.48,-length*.17,.96,length*.34,ink)
  }else if(length>=13){
   for(const s of [-1,1])box(-b,s*(h-2.6*inset)-inset/2,width,inset,ink)
  }
 }else if(length>=14&&width>=.8){
  // At true scale a runway can be only a few pixels wide, even up close.
  for(const s of [-1,1])box(-b,s*(h-1.6)-.35,width,.7,shade)
 }
}
// Oriented rectangles let nearby bases remain distinct as the map rotates.
function bounds(x,y,rx,ry,a=0){
 return {x,y,rx,ry,a,s:Math.sin(a),co:Math.cos(a)}
}
function overlaps(a,b){
 const de=b.x-a.x,dn=b.y-a.y
 const cs=Math.abs(a.co*b.co+a.s*b.s),sn=Math.abs(a.co*b.s-a.s*b.co)
 return Math.abs(de*a.co+dn*a.s)<=a.rx+b.rx*cs+b.ry*sn&&
        Math.abs(dn*a.co-de*a.s)<=a.ry+b.ry*cs+b.rx*sn&&
        Math.abs(de*b.co+dn*b.s)<=b.rx+a.rx*cs+a.ry*sn&&
        Math.abs(dn*b.co-de*b.s)<=b.ry+a.ry*cs+a.rx*sn
}
function reserved({hdg,traffic}){
 const keep=[bounds(c,cy,5.5,10)]
 for(let j=0;j<4;j++){
  const a=(j*90-hdg)*rad,u=Math.sin(a),v=-Math.cos(a)
  keep.push(bounds(c+(radius-14)*u,cy+(radius-14)*v,5.5,6.5),
            bounds(c+(radius-3.5)*u,cy+(radius-3.5)*v,1.6,4.5,a))
 }
 for(const t of traffic){
  const primary=t===traffic[0],r=primary?11:7
  keep.push(bounds(t.x,t.y,r,r),bounds(t.x,t.y-14,primary?23:21,5.5),
            bounds(t.x,t.y+14,primary?22:20,5.5))
 }
 return keep
}
function runwayMarks(view,keep=reserved(view)){
 const {project,hdg,k}=view
 const marks=[]
 for(const field of fields){
  const side=affiliation(field)
  if(!side)continue
  // One fixed reference per airfield, including crossing and parallel strips.
  const t=field.lanes[0],[x,y]=project(t.x,t.z),a=t.a-hdg*rad
  const {length,width}=dimensions(t,k)
  let q=bounds(x,y,width/2,length/2,a)
  const sn=Math.abs(q.s),cs=Math.abs(q.co)
  const blocked=()=>{
   const rx=q.rx*cs+q.ry*sn,ry=q.rx*sn+q.ry*cs
   return x-rx<4||x+rx>w-4||y-ry<26||y+ry>290||
    (Math.abs(x-c)+rx>103&&Math.abs(y-cy)+ry>94)||
    keep.some(r=>overlaps(r,q))||marks.some(m=>overlaps(m,q))
  }
  // Give up the extra width before hiding a field near the compass or a track.
  if(blocked()){
   if(width<=t.width*k)continue
   q=bounds(x,y,t.width*k/2,length/2,a)
   if(blocked())continue
  }
  marks.push({...q,length,width:q.rx*2,t,side})
 }
 return marks
}
function runways(view){
 const keep=reserved(view),marks=runwayMarks(view,keep)
 if(mode===2&&km<=20){
  const q=marks.find(q=>q.t===view.focus&&q.t.landing&&q.side===own)
  if(q){
   const start=q.length/2+3,end=q.length/2+5000*view.k,a=view.approachAngle
   g.save();g.translate(q.x,q.y);g.rotate(a)
   for(let d=start;d<end;d+=7){
    const stop=Math.min(end,d+4),mid=(stop+d)/2
    const dash=bounds(q.x-mid*Math.sin(a),q.y+mid*Math.cos(a),1.5,(stop-d)/2,a)
    if(keep.some(r=>overlaps(r,dash))||marks.some(m=>overlaps(m,dash)))continue
    line(0,d,0,stop,shade,2.7);line(0,d,0,stop,cyan,1.15)
   }
   g.restore()
  }
 }
 for(const q of marks){
  g.save();g.translate(q.x,q.y);g.rotate(q.a)
  mark(p,mode,q.length,q.width,q.side);g.restore()
 }
 return marks.length
}
function instruments({hdg,traffic}){
 for(let j=0;j<4;j++){
  const a=(90*j-hdg)*rad,u=Math.sin(a),v=-Math.cos(a)
  line(c+radius*u,cy+radius*v,c+(radius-7)*u,cy+(radius-7)*v,dim,1.3)
  text(c+(radius-14)*u,cy+(radius-14)*v,'NESW'[j],10,dim)
 }
 const target=traffic[0]
 if(target){
  for(const t of traffic){
   const {x,y,heading,v,alt}=t,primary=t===target
   const ink=primary?green:red,size=primary?8.91:7.695
   g.save();g.translate(x,y);g.rotate((heading-hdg)*rad)
   const reach=v/120*radius/km
   if(reach>16.4){
    line(0,-11,0,-reach,ink,1.25)
    for(let i=1;i<=2;i++)if(i*reach/3>13)line(-2.2,-i*reach/3,2.2,-i*reach/3,ink)
    path(`M-3 ${5-reach}L0 ${-reach}L3 ${5-reach}`,ink)
   }
   path('M0 -5.7L4.7 3.5L0 2.5L-4.7 3.5Z',red,red,.7)
   g.restore()
   if(primary)arc(x,y,9.33,green,1.05)
   text(x,y-14,speed(v),size,ink);text(x,y+14,height(alt),size,ink)
  }
 }
 path(`M${c} 149l4 15 -4 -2 -4 2Z`,green,green)
 g.restore()
 p.caution(c,80,2,22,false,true,true)
 box(5,4,46,15,green,false);text(28,12,'TSD',10)
 text(c-105,12,'G +1.0',10);text(c+105,12,'MAX 2.4',10,dim);text(c,12,'HDG UP',11,cyan)
 for(const [x,v] of [[w-40.5,'−'],[w-15.5,'+']]){box(x-10.5,4.5,21,15,edge,false);text(x,12,v,11)}
 const rail=Math.hypot(c-76,cy-62)
 const vc=target&&Math.round((410*Math.cos((target.bearing-hdg)*rad)-
  target.v*Math.cos((target.heading-target.bearing)*rad)) / (metric()?1:1.852))
 for(const [s,y,a,b] of [[-1,31,course(hdg),speed(410)],[1,31,distance(km,true),height(1420)],
  [-1,254,target?'FS-20':'--',target?distance(target.fraction*km):'--'],
  [1,254,target?'BRG '+course(target.bearing):'BRG --',target?'VC '+(vc>0?'+':'')+vc:'VC --']]){
  const ink=y===31?green:amber,x=c+s*(c-9),align=s<0?'left':'right'
  const reach=t=>c+s*Math.sqrt(rail**2-(t-cy)**2)
  line(x,y+31,x,y,ink,1.35);line(x,y,reach(y),y,ink,1.35)
  for(let j=0;j<31;j++)line(reach(y+j),y+j,reach(y+j+1),y+j+1,ink,1.35)
  text(x-s*5,y+10,a,13,ink,align,60);text(x-s*5,y+25,b,11,dim,align,60)
 }
}
function render(){
 if(!fields.length)return
 const view=viewpoint()
 scope(view)
 const count=before?0:runways(view)
 instruments(view)
 const side=affiliation(selected())
 el('affiliation').textContent=side===own?'Your side':side===enemy?'Enemy':side?'Unknown':'Hidden'
 el('affiliation').style.color=side?.ink||unknown.ink
 canvas.setAttribute('aria-label',`${selected().name}: ${el('affiliation').textContent}, heading ${course(view.hdg)}, range ${distance(km,true)}, ${count} runway symbols`)
 el('hdg').value=course(view.hdg)
 el('align').textContent=aligned?'Offset approach':'Align with runway'
 el('before').setAttribute('aria-pressed',before)
 el('before').textContent=before?'Show runways':'Original TSD'
 choices.forEach((b,i)=>b.setAttribute('aria-pressed',!before&&mode===i))
 for(const b of el('ranges').querySelectorAll('button')){
  b.querySelector('span').textContent=distance(+b.value,true)
  b.setAttribute('aria-pressed',+b.value===km)
  // Range swatches compare the same strip at one common miniature scale.
  const {g:ctx}=b.swatch
  ctx.clearRect(0,0,46,22)
  if(side){
   const length=view.focus.length*mapScale(+b.value)*.5
   b.swatch.box(23-length/2,10,length,2,side.ink)
  }
 }
 el('guide').textContent=`Adds a dashed extension for one friendly runway at ${distance(20,true).toLowerCase()} or closer.`
 el('strips').hidden=!side
 el('strips').replaceChildren(...selected().lanes.map(t=>{
  const row=document.createElement('div')
  row.className='line'
  const dirs=course(t.a/rad)+(t.reversible?' / '+course(t.a/rad+180):'')
  row.innerHTML=`<span>${dirs}${t.landing?'':' · Takeoff only'}</span><span>${measure(t.length)} × ${measure(t.width)} ${metric()?'m':'ft'}</span>`
  return row
 }))
 el('widthHint').hidden=!side
 el('widthHint').textContent=trueWidth()?
  'Actual runway length and width. Thin strips may fade at long range.':
  'Actual runway length. Only the width is increased for visibility.'
 el('message').textContent=before?'Original terrain · Runway overlay hidden':
  `${'ABC'[mode]} · ${count} airfield${count===1?'':'s'} in view · ${trueWidth()?'True scale':'True length · Enhanced width'}`
}
function reset(){
 km=10;mode=1;before=false
 el('world').selectedIndex=el('units').selectedIndex=el('side').selectedIndex=el('widthMode').selectedIndex=0
 el('traffic').checked=true
 setMap()
}
function sample(side,length,style){
 const icon=pen(26,24)
 icon.g.clearRect(0,0,26,24)
 icon.g.translate(13,12);icon.g.rotate(.46)
 mark(icon,style,length,6,side)
 icon.canvas.setAttribute('aria-hidden','true')
 return icon.canvas
}
function samples(){
 document.querySelectorAll('.key span:not(#mission)').forEach((label,i)=>{
  label.querySelector('canvas')?.remove()
  label.prepend(sample([own,enemy,unknown][i],18,mode))
 })
}
for(const zoom of [5,10,20,40,80]){
 const b=document.createElement('button')
 b.swatch=pen(46,22)
 b.swatch.canvas.setAttribute('aria-hidden','true')
 b.append(b.swatch.canvas,document.createElement('span'))
 b.value=zoom;b.onclick=()=>{km=zoom;render()};el('ranges').append(b)
}
choices.forEach((b,i)=>{
 const icon=pen(56,56)
 icon.g.translate(28,28);icon.g.rotate(.46)
 if(i===2){icon.g.translate(0,-8);icon.g.setLineDash([3,3]);icon.line(0,14,0,36,cyan,1.5);icon.g.setLineDash([])}
 mark(icon,i,i===2?27:36,i===0?2.5:8,own)
 icon.canvas.setAttribute('aria-hidden','true')
 b.prepend(icon.canvas)
 b.onclick=()=>{mode=i;before=false;samples();render()}
})
if(window.runwayExamples){
 el('world').onchange=setMap
 el('base').onchange=setField
 el('side').onchange=el('owner').onchange=el('widthMode').onchange=render
 el('heading').oninput=el('traffic').onchange=el('units').onchange=render
 el('before').onclick=()=>{before=!before;render()}
 el('align').onclick=()=>{
  if(aligned)return offsetApproach()
  aligned=true;el('heading').value=(Math.round(selected().paths[1].a/rad)+360)%360;render()
 }
 el('reset').onclick=()=>{reset();samples()}
 reset();samples()
 document.fonts.ready.then(render)
}else{
 el('error').hidden=false
 el('error').textContent='Run tests/RunwayExamples.py on the installed NuclearOption_Data folder, then reload this preview.'
}
