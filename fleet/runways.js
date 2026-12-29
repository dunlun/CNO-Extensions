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
const own={tag:'OWN',ink:cyan,half:15},enemy={tag:'ENEMY',ink:'#ff786c',half:21}
const unknown={tag:'?',ink:'#c4d2d7',half:6}
const p=pen(w,h),{canvas,g,box,line,arc,path,text}=p
const choices=[...document.querySelectorAll('.choice')]
const metric=()=>!el('units').selectedIndex
const course=a=>String((Math.round(a)%360+360)%360).padStart(3,'0')+'°'
const distance=(km,zoom=false)=>metric()?(zoom?km:km.toFixed(1))+' KM':(km/1.852).toFixed(1)+' NM'
const height=m=>Math.round(metric()?m:m/.3048)+(metric()?' M':' FT')
const speed=v=>Math.round(metric()?v:v/1.852)+(metric()?' KM/H':' KT')
let fields=[],terrain,km=40,mode=1,before=false,aligned=false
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
function setMap(){
 const i=el('world').selectedIndex,[file,width,depth,example]=maps[i]
 el('mission').textContent=maps[i][4]
 fields=window.runwayExamples[i].map(({name,strips,owner})=>{
  const lanes=strips.map(strip).filter(t=>t.length>0&&(t.landing||t.takeoff))
  lanes.sort((a,b)=>b.landing-a.landing||b.length-a.length)
  return {name,lanes,owner}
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
 el('heading').value=(Math.round(selected().lanes[0].a/rad)+360-24)%360
 render()
}
function viewpoint(){
 const [,width,depth]=maps[el('world').selectedIndex]
 const focus=selected().lanes[0],hdg=+el('heading').value,k=radius/(km*1000)
 const u=Math.sin(focus.a),v=Math.cos(focus.a)
 // Move the example aircraft until the runway center is about half a ring
 // ahead. Keep it within the edges of the rectangular game world.
 const dx=-u+(aligned?0:-.19*v),dz=-v+(aligned?0:.19*u)
 const space=(x,d,span)=>d===0?Infinity:(Math.sign(d)*span/2-x)/d
 const reach=Math.min(km*530,space(focus.x,dx,width),space(focus.z,dz,depth))
 const east=focus.x+dx*reach,north=focus.z+dz*reach
 const co=Math.cos(hdg*rad),si=Math.sin(hdg*rad)
 const project=(x,z)=>[c+k*((x-east)*co-(z-north)*si),cy-k*((x-east)*si+(z-north)*co)]
 const reference=focus.a/rad-24
 const traffic=el('traffic').checked?[
  [-59,.73,139,731,2650],[103,.8,223,586,1490],[210,.65,300,644,3340]
 ].map(([az,fraction,direction,v,alt])=>{
  const bearing=reference+az,a=(bearing-hdg)*rad
  return {x:c+radius*fraction*Math.sin(a),y:cy-radius*fraction*Math.cos(a),
   bearing,heading:reference+direction,v,alt,fraction}
 }):[]
 return {width,depth,east,north,k,hdg,project,focus,traffic}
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
// All three designs share one projected axis. Only the drawn symbol is
// enlarged at long range. Projection, heading and the aircraft stay fixed.
function mark(p,style,length,width,side){
 const {line,box,g}=p,{ink}=side
 const half=length/2,b=width/2
 if(style===0){
  for(const [color,t] of [[shade,3.8],[ink,1.65]]){
   line(0,-half,0,half,color,t)
   for(const s of [-1,1]){
    if(side===enemy){
     line(-b,s*(half-2),0,s*half,color,t)
     line(0,s*half,b,s*(half-2),color,t)
    }else line(-b,s*half,b,s*half,color,t)
   }
  }
  return
 }
 box(-b-1,-half-1,width+2,length+2,shade)
 if(side===enemy){
  p.path(`M0 ${-half}L${b} ${2-half}V${half-2}L0 ${half}L${-b} ${half-2}V${2-half}Z`,ink,shade,1.3)
 }else{
  box(-b,-half,width,length,ink)
  box(-b+1.15,-half+1.2,width-2.3,length-2.4,shade)
 }
 if(length>=18)for(const s of [-1,1])line(-b,s*(half-2.8),b,s*(half-2.8),ink,1.25)
 if(length>=23){
  g.setLineDash([2.6,2.3]);line(0,-half+5,0,half-5,ink,.88);g.setLineDash([])
 }
}
// One upright tag for the whole field. Try both sides, then above and
// below it. The label yields to cockpit information and all track readings.
function baseTags(view,groups,marks,occupied){
 occupied.push([c,cy,9,12])
 for(const t of view.traffic)occupied.push([t.x,t.y,23,20])
 for(const q of marks)occupied.push([q.x,q.y,q.rx,q.ry])
 for(let i=0;i<4;i++){
  const a=(i*90-view.hdg)*rad
  occupied.push([c+(radius-14)*Math.sin(a),cy-(radius-14)*Math.cos(a),6,7])
 }
 for(const group of groups){
  const {side}=group[0],{ink,half,tag}=side
  const left=Math.min(...group.map(q=>q.x-q.rx)),right=Math.max(...group.map(q=>q.x+q.rx))
  const top=Math.min(...group.map(q=>q.y-q.ry)),bottom=Math.max(...group.map(q=>q.y+q.ry))
  const midX=(left+right)/2,midY=(top+bottom)/2
  const candidates=[[right+half+2,midY],[left-half-2,midY],[midX,top-9],[midX,bottom+9]]
  for(const [x,y] of candidates){
   if(x-half<5||x+half>w-5||y<34||y>282)continue
   if(Math.abs(x-c)+half>104&&Math.abs(y-cy)>87)continue
   if(occupied.some(([a,b,rx,ry])=>Math.abs(x-a)<rx+half+1&&Math.abs(y-b)<ry+7))continue
   occupied.push([x,y,half,6])
   g.save();g.translate(x,y)
   if(side===enemy){
    path(`M${-half} 0l4 -6H${half-4}l4 6 -4 6H${4-half}Z`,'#3b1a1b','#230e12dc',.6)
    for(const s of [-1,1])path(`M${s*(half-4)} -5.5L${s*half} 0L${s*(half-4)} 5.5`,ink,null,1.35)
   }else{
    box(-half,-6,half*2,12,'#02151cdc')
    if(side===own)for(const s of [-1,1])path(`M${s*(half-3)} -5H${s*half}V5H${s*(half-3)}`,ink,null,1.25)
   }
   text(0,0,tag,10,ink,'center',half*2-7)
   g.restore()
   break
  }
 }
}
function runways(view){
 const {project,k,hdg,focus}=view
 const marks=[],groups=[],occupied=[]
 for(const field of fields){
  const side=affiliation(field)
  if(!side)continue
  const drawn=[]
  for(const t of field.lanes){
   const [x,y]=project(t.x,t.z),a=t.a-hdg*rad
   const length=Math.max(12,t.length*k),width=Math.max(5,Math.min(7,4.7+1.5*t.width*k))
   const sn=Math.abs(Math.sin(a)),cs=Math.abs(Math.cos(a))
   const rx=(length*sn+width*cs)/2+1,ry=(length*cs+width*sn)/2+1
   if(x+rx<4||x-rx>w-4||y+ry<26||y-ry>290)continue
   // Keep the 09B corner readouts unobstructed. Never slide a runway.
   if(Math.abs(x-c)+rx>103 && Math.abs(y-cy)+ry>94)continue
   // At 40 and 80 km, a single symbol shows the longest landing strip.
   // At close range keep crossing runways and combine overlapping parallels.
   if(km>=40&&drawn.length)break
   const overlap=drawn.some(q=>Math.abs(Math.sin(q.a-a))<.055 &&
    Math.abs((x-q.x)*Math.cos(a)+(y-q.y)*Math.sin(a))<width+1 &&
    Math.abs((x-q.x)*Math.sin(a)-(y-q.y)*Math.cos(a))<(q.length+length)/2)
   if(!overlap)drawn.push({x,y,a,length,width,t,rx,ry,side})
  }
  if(drawn.length)groups.push(drawn)
  marks.push(...drawn)
 }
 if(mode===2&&km<=20&&focus.landing&&affiliation(selected())===own){
  const q=marks.find(q=>q.t===focus)
  if(q){
   const start=q.length/2+1,end=start+5000*k
   g.save();g.translate(q.x,q.y);g.rotate(q.a)
   g.setLineDash([4,3]);line(0,start,0,end,shade,2.7);line(0,start,0,end,cyan,1.15);g.setLineDash([])
   g.restore()
   for(const side of [1,-1]){
    const x=q.x-(start+8)*Math.sin(q.a)+side*19*Math.cos(q.a)
    const y=q.y+(start+8)*Math.cos(q.a)+side*19*Math.sin(q.a)
    if(Math.hypot(x-c,y-cy)<21||view.traffic.some(t=>Math.abs(t.x-x)<39&&Math.abs(t.y-y)<25))continue
    if(marks.some(m=>Math.abs((x-m.x)*Math.cos(m.a)+(y-m.y)*Math.sin(m.a))<16 &&
       Math.abs((x-m.x)*Math.sin(m.a)-(y-m.y)*Math.cos(m.a))<m.length/2+12))continue
    g.save();g.shadowColor=shade;g.shadowBlur=4;text(x,y,course(focus.a/rad),10,cyan);g.restore()
    occupied.push([x,y,14,6])
    break
   }
  }
 }
 for(const q of marks.reverse()){
  g.save();g.translate(q.x,q.y);g.rotate(q.a)
  mark(p,mode,q.length,q.width,q.side);g.restore()
 }
 baseTags(view,groups,marks,occupied)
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
  b.textContent=distance(+b.value,true)
  b.setAttribute('aria-pressed',+b.value===km)
 }
 el('guide').textContent=`Adds a dashed line and course for a friendly runway at ${distance(20,true).toLowerCase()} or closer.`
 el('strips').hidden=!side
 el('strips').replaceChildren(...selected().lanes.map(t=>{
  const row=document.createElement('div')
  row.className='line'
  const dirs=course(t.a/rad)+(t.reversible?' / '+course(t.a/rad+180):'')
  row.innerHTML=`<span>${dirs}${t.landing?'':' · Takeoff only'}</span><span>${height(t.length).toLowerCase()}</span>`
  return row
 }))
 el('message').textContent=before?'Original terrain · Runway overlay hidden':
  `${'ABC'[mode]} · ${count} runway symbol${count===1?'':'s'} in view`+
  (km>=40?' · One per airfield':mode===2?(side===own?' · One friendly approach':' · No friendly approach at this field'):'')
}
function reset(){
 km=40;mode=1;before=false
 el('world').selectedIndex=el('units').selectedIndex=el('side').selectedIndex=0
 el('traffic').checked=true
 setMap()
}
for(const zoom of [5,10,20,40,80]){
 const b=document.createElement('button')
 b.value=zoom;b.onclick=()=>{km=zoom;render()};el('ranges').append(b)
}
choices.forEach((b,i)=>{
 const icon=pen(56,56)
 icon.g.translate(28,28);icon.g.rotate(.46)
 if(i===2){icon.g.translate(0,-8);icon.g.setLineDash([3,3]);icon.line(0,14,0,36,cyan,1.5);icon.g.setLineDash([])}
 mark(icon,i,i===2?27:36,7,own)
 icon.canvas.setAttribute('aria-hidden','true')
 b.prepend(icon.canvas)
 b.onclick=()=>{mode=i;before=false;render()}
})
if(window.runwayExamples){
 el('world').onchange=setMap
 el('base').onchange=setField
 el('side').onchange=el('owner').onchange=render
 el('heading').oninput=el('traffic').onchange=el('units').onchange=render
 el('before').onclick=()=>{before=!before;render()}
 el('align').onclick=()=>{
  if(aligned)return offsetApproach()
  aligned=true;el('heading').value=(Math.round(selected().lanes[0].a/rad)+360)%360;render()
 }
 el('reset').onclick=reset
 reset()
 document.fonts.ready.then(render)
}else{
 el('error').hidden=false
 el('error').textContent='Run tests/RunwayExamples.py on the installed NuclearOption_Data folder, then reload this preview.'
}
