// Browser study. Coordinates are relative to the centerline of each atlas tile.
face='Chakra'
const $=id=>document.getElementById(id)
const profiles={'UH-90':{cm:[64,66]},'SAH-46':{cm:[72,33]},'VL-49':{cm:[144,66]}}
const aircraft=[...fleet,...['Ibis','Chicane','Tarantula'].map((name,i)=>({name,id:Object.keys(loadouts)[i]}))]
const rear=new Image(),rotor=new Image()
const colors=[green,amber,'#ff6359']
const zone=(name,code,shape,side=1)=>({name,code,shape,side})
const sides=(name,code,shape)=>[-1,1].map(s=>zone((s<0?'Left ':'Right ')+name,(s<0?'L ':'R ')+code,shape,s))
const wing=shape=>sides('wing','WING',shape)
const engines=shape=>sides('engine','ENG',shape)
const fins=shape=>sides('tail','TAIL',shape)
const tail=shape=>zone('Tail','TAIL',shape)
const rect=(x,y,w,h)=>`M${x} ${y}h${w}v${h}h${-w}Z`
const plans=[
 [...wing(rect(101,77,103,30)),...fins('M72 39H87L116 152H96Z'),zone('Propeller hub','HUB',rect(-15,91,30,30))],
 [...wing(rect(67,82,134,21)),...fins('M60 88L87 4H101L76 93Z'),...engines(rect(23,87,40,40))],
 [...wing('M25 86L202 98V117L54 99Z'),tail(rect(-9,6,18,77)),zone('Nozzle','NOZ',rect(-12,93,24,28))],
 [...wing(rect(112,82,96,39)),...engines(rect(24,46,61,68)),...fins('M73 33L91 25L126 112L108 120Z')],
 [...wing(rect(78,98,126,37)),tail(rect(-10,6,20,69))],
 [...wing(rect(55,88,147,17)),...fins('M47 88L101 5H122L60 90Z'),zone('Engine','ENG',rect(-34,85,68,44))],
 [...wing('M68 96L202 99V115L64 110Z'),...engines(rect(16,87,55,37))],
 [...wing(rect(48,96,154,14)),...fins('M77 98L104 3L124 19L93 102Z'),...engines(rect(23,103,39,30))],
 [...wing(rect(86,93,119,23)),...engines(rect(17,74,51,38)),...fins('M55 76H65L97 106H83Z')],
 [...wing(rect(89,74,114,42)),...fins('M28 103L36 51H49L45 105Z'),...sides('engine group','ENG',rect(36,102,58,18))],
 [...wing(''),...sides('engine group','ENG',''),tail('')],
 [...engines(rect(75,60,117,105)),zone('Rotor hubs','HUB',rect(-8,9,16,56)),...sides('fin','FIN',rect(186,61,19,99))],
 [...wing(rect(36,88,154,58)),zone('Rotor hub','HUB',rect(-7,8,14,57)),zone('Tail rotor','TAIL',rect(-26,73,52,53))],
 [...wing(rect(108,70,139,52)),...['Front','Rear'].flatMap((pos,i)=>[-1,1].map(s=>
   zone(pos+(s<0?' left':' right'),(i?'R':'F')+(s<0?'L':'R')+' ENG',rect(239,6,53,183),s)))]
]
const notes=[
 'The center hub and the two tail booms are separate from the wings.',
 'The upper wings, fins and twin engines can be marked independently.',
 'The single fin and main nozzle have separate cues.',
 'The propeller assemblies sit between the two fins.',
 'Flaps and ailerons are grouped with their wing.',
 'The engine includes the nozzle. Inner connectors stop at the exhaust edge.',
 'The two engine outlines stay clear of the selected stations.',
 'The radome stays visible above the wing and engine cues.',
 'The upper projection leaves the split inner bays and outer bays visible.',
 'Each engine group represents the engines on that side. The cargo row stays visible.',
 'The AB-4 has a compact strip. Damage labels flank the weapon icon; the overhead bay display stays unchanged.',
 'The upper and lower hubs share one cue. The two stores panels are shown together.',
 'The rotor mast and tail rotor have separate cues.',
 'Front and rear engines overlap in rear view. FL / FR identify the front pair, RL / RR the rear pair. The highest severity sets the shared outline color.'
]
const roots=[[80,103,92,108,92,103,80],[98,98,106,106,98,98],[91,108,108,108,108,91],
 [97,95,97,101,101,101,101,97,95,97],[54,56,63,63,56,54],[49.25,49,55.75,65,65,55.75,49,49.25],
 [58,59.5,65,64,64,65,59.5,58],[92,95,107,95,92]]
const states=plans.map(z=>z.map((_,i)=>+(i===0)))
const selections=plans.map(()=>0)
let index=0
const nav=document.querySelector('nav')
function button(parent,label,fn){
 const b=document.createElement('button')
 b.textContent=label;b.onclick=fn;parent.append(b);return b
}
aircraft.forEach(({id,name},i)=>{
 const b=button(nav,id,()=>go(i))
 b.innerHTML=`<b>${id}</b><span>${name}</span>`
 b.setAttribute('aria-label',id+' '+name)
})
function go(i){location.hash=aircraft[(i+aircraft.length)%aircraft.length].id}
function select(){
 index=Math.max(0,aircraft.findIndex(a=>a.id===location.hash.slice(1)))
 const a=aircraft[index]
 document.querySelector('h2').textContent=a.id+' '+a.name
 $('index').textContent=String(index+1).padStart(2,'0')+' / 14'
 Array.from(nav.children).forEach((b,i)=>b.setAttribute('aria-pressed',i===index))
 nav.children[index].classList.add('seen')
 $('zones').replaceChildren()
 plans[index].forEach((z,i)=>button($('zones'),z.name,()=>{
  const s=states[index];s[i]=(s[i]+1)%3;draw()
 }))
 const weapons=index>=11?loadouts[a.id].map(v=>v[0]):[...new Set([...a.racks.map(v=>v.split(':')[0]),...(a.gun?[a.gun[0]]:[])])]
 $('weapon').replaceChildren(...weapons.map(w=>new Option(w,w)))
 $('weapon').selectedIndex=selections[index]
 $('note').textContent=notes[index]
 $('type').textContent=index>=4&&index<=6?'Existing coverage · reference':'Proposed coverage'
 draw()
}
function projection(p,w){
 const {g,text}=p,rot=index>=11,wide=index===13
 const tall=[0,1,2,3,7,9].includes(index)
 const h=rot?100:index===8?44:index===9?68:tall?102:74
 const cy=rot?89:index===8?27:index===9?39:index===6?43:tall?73.54:38.76
 const width=rot?(wide?400:250):index===4?199.35:270
 const sh=rot?298.2:index===8?278.4:index===9?312:470.4
 const sw=rot?(wide?1200:750):1267.2
 const sx=rot?(1200-sw)/2:Math.floor(index/5)*1280+6.4
 const sy=rot?(index-11)*300+.9:(index%5)*480+(480-sh)/2
 const paint=()=>g.drawImage(rot?rotor:rear,sx,sy,sw,sh,(w-width)/2,cy-h/2,width,h)
 paint()
 const active=plans[index].map((z,i)=>({...z,level:states[index][i]})).filter(z=>z.level)
 for(const {shape,side,level} of [...active].sort((a,b)=>a.level-b.level)){
  g.save()
  g.translate(w/2,cy-h/2)
  const k=rot?850/1200:425/1280
  g.scale(side*width/(sw*k),h/(sh*k))
  g.translate(0,-(rot?.9:(480-sh)/2)*k)
  g.clip(new Path2D(shape))
  g.setTransform(3,0,0,3,0,0)
  g.filter=level===2?'hue-rotate(-139deg) saturate(3) brightness(.88)':'hue-rotate(-84deg) saturate(2)'
  paint();g.restore()
 }
 // Keep damage labels away from the gun, station boxes and bay controls.
 for(const side of [-1,1]){
  const list=active.filter(z=>z.side===side)
  const x=side<0?8:w-8,align=side<0?'left':'right'
  list.forEach(({code,level},i)=>{
   const y=rot?44+i*12:(tall?12:9)+i*(tall?12:10)
   const size=rot?10:tall?10:9
   const max=rot?(wide?66:58):index===0&&side<0?45:index===6?46:index===8?53:60
   p.box(side<0?x-1:x-max-1,y-size*.52,max+2,size+1,dark)
   text(x,y,code+(level===2?' CRIT':' DMG'),size,colors[level],align,max)
  })
 }
}
function icon(p,x,y,name,k){
 const {g,path}=p
 g.save();g.translate(x,y);g.scale(k,k)
 if(/MM|LASER/.test(name))path('M-34 -2H4L9 -6H30V6H9L4 2H-34Z M10 0H29 M-30 0H7',green)
 else if(/POD|KG|PAB|TUSKO|GPO/.test(name))path('M-30 0Q-26 -6 -18 -6H14L21 -2L29 -7V7L21 2L14 6H-18Q-26 6 -30 0Z',green)
 else path('M-36 0L-27 -3H-8L-1 -8H4L2 -3H25L30 -7H34V7H30L25 3H2L4 8H-1L-8 3H-27Z',green)
 g.restore()
}
function fixedPage(a,name){
 const tall=[0,1,2,3,7,9].includes(index),strip=index===10
 const split=tall?182:108,p=pen(strip?138:285,strip?170:tall?310:148)
 const {box,line,text,arc}=p
 const racks=a.racks.map(v=>v.split(':')),gun=a.gun?.[0]===name
 const qty=gun?a.gun[1]:racks.reduce((n,[v,q])=>n+(v===name?+q:0),0)
 function station(x,y,w,h,label,items){
  const on=items.some(i=>racks[i][0]===name)
  const n=items.reduce((sum,i)=>sum+Number(racks[i][1]),0)
  box(x,y,w,h,on?green:edge,on)
  text(x+w/2,y+h*.28,label,h<25?8:11,on?dark:dim,'center',w-3)
  text(x+w/2,y+h*.72,n||'–',h<25?10:15,on?dark:green)
 }
 if(strip){
  ;['FWD','AFT','HTR','WNG'].forEach((tag,i)=>station(4+33*i,5,30,44,tag,[[2],[3],[1,4],[0,5]][i]))
  box(2,59,134,51,edge,false);box(2,116,134,51,edge,false)
  text(69,75,name,18,green,'center',123);text(69,97,'QTY '+qty,17)
  icon(p,69,142,name,.78)
  for(const s of [-1,1]){
   let row=0
   plans[index].forEach(({code,side},i)=>{
    const level=states[index][i]
    if(level&&side===s)text(69+48*s,127+row++*14,code,9,colors[level],'center',34)
   })
  }
  return p.canvas
 }
 projection(p,285)
 if(index===8){
  station(10,53,56,48,'OUT L',[0]);station(219,53,56,48,'OUT R',[5])
  for(let i=0;i<2;i++){
   station(72+i*73,53,67,22,'FWD',[1+i*2]);station(72+i*73,79,67,22,'AFT',[2+i*2])
  }
 }else if(index===9){
  ;['FWD L','FWD R','AFT L','AFT R'].forEach((v,i)=>station(9+68*i,80,63,44,v,i<2?[i]:[]))
  ;['NOSE','CARGO','DORSAL'].forEach((v,i)=>station(9+91*i,130,85,44,v,[]))
 }else{
  const scale=index===4?199.35/270:1,pitch=176/racks.length
  const k=Math.min(.84,pitch*scale/(index===4?24:26))
  function badge(x,y,label,on,size){
   p.g.save();p.g.translate(x,y);p.g.scale(size,size)
   box(-9,-10,18,20,on?green:dim,on)
   if(on)for(const s of [-1,1])for(const t of [-1,1]){
    line(11*s,13*t,6*s,13*t,green,1.2);line(11*s,13*t,11*s,8*t,green,1.2)
   }
   text(0,0,label,15,on?dark:green,'center',17);p.g.restore()
  }
  const offset=index===0?76:index===2||index===4?29*scale:0
  badge(142.5-offset,tall?20:16,index===7?'L':'G',gun,tall?1:.78)
  racks.forEach(([v,q],i)=>{
   const u=(i-(racks.length-1)/2)*pitch,x=142.5+u*scale
   const y=(tall?122.54:index===6?76:71.76)-Math.abs(u)*.055
   const on=v===name,c=on?green:dim
   line(x,roots[index][i],x,y-3,c,1.4)
   for(const s of [-1,1])line(x-4*k,y+s*3*k,x+4*k,y-s*3*k,c,1.4)
   arc(x,y,3.3*k,c);badge(x,y+(tall?30:18),q,on,k)
  })
 }
 line(2,split,283,split,bright,1.5)
 if(tall){
  text(142.5,204,name,24);icon(p,142.5,242,name,1.9);text(142.5,282,qty,32)
 }else{
  line(108,113,108,142);line(200,113,200,142)
  text(55,118,'WPN',10,dim);text(55,135,name,14)
  text(242,122,qty,23);text(242,139,gun?'ROUNDS':'STORES',9,dim)
  icon(p,154,128,name,1)
 }
 return p.canvas
}
function draw(){
 const a=aircraft[index],s=states[index]
 const labels=[]
 Array.from($('zones').children).forEach((b,i)=>{
  const level=s[i],state=['Clear','Damaged','Critical'][level]
  b.dataset.level=level;b.setAttribute('aria-label',plans[index][i].name+': '+state)
  if(level)labels.push(plans[index][i].name+' · '+state)
 })
 $('status').textContent=labels.join('   /   ')||'No damage indicators'
 const canvas=index>=11?weaponPage(a.id,selections[index],projection):fixedPage(a,$('weapon').value)
 canvas.setAttribute('aria-label',a.id+' · '+$('weapon').value+' · '+$('status').textContent)
 $('glass').replaceChildren(canvas)
}
$('clean').onclick=()=>{states[index].fill(0);draw()}
$('hits').onclick=()=>{states[index].fill(0);states[index][0]=1;states[index][3]=2;draw()}
$('weapon').onchange=()=>{selections[index]=$('weapon').selectedIndex;draw()}
$('prev').onclick=()=>go(index-1)
$('next').onclick=()=>go(index+1)
rear.src='Runtime/Rear.png';rotor.src='Runtime/Rotor.png'
Promise.all([rear.decode(),rotor.decode(),document.fonts.load('16px Chakra')]).then(()=>{
 window.onhashchange=select
 document.onkeydown=e=>{
  if(e.target.tagName==='SELECT'||e.altKey||e.ctrlKey||e.metaKey)return
  if(e.key==='ArrowRight')go(index+1)
  if(e.key==='ArrowLeft')go(index-1)
 }
 select()
}).catch(e=>{$('glass').textContent='Preview unavailable: '+e.message})
