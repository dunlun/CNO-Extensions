// Browser study. Coordinates are relative to the centerline of each atlas tile.
face='Chakra'
const $=id=>document.getElementById(id)
const profiles={'UH-90':{cm:[64,66]},'SAH-46':{cm:[72,33]},'VL-49':{cm:[144,66]}}
const aircraft=[...fleet,...['Ibis','Chicane','Tarantula'].map((name,i)=>({name,id:Object.keys(loadouts)[i]}))]
const rear=new Image(),rotor=new Image()
// The Compass and Vagrant wing stations attach to the main wing above the tailplane.
const compassOffsets=[-94,-62,-176/12,176/12,62,94]
const roots=[[80,103,92,108,92,103,80],[82,83,106,106,83,82],[91,88,108,108,88,91],
 [97,95,97,101,101,101,101,97,95,97],[54,56,63,63,56,54],[49.25,49,55.75,65,65,55.75,49,49.25],
 [58,59.5,65,64,64,65,59.5,58],[92,95,107,95,92]]
const selections=aircraft.map(()=>0)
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
 const weapons=index>=11?loadouts[a.id].map(v=>v[0]):[...new Set([...a.racks.map(v=>v.split(':')[0]),...(a.gun?[a.gun[0]]:[])])]
 $('weapon').replaceChildren(...weapons.map(w=>new Option(w,w)))
 $('weapon').selectedIndex=selections[index]
 draw()
}
function projection(p,w){
 const {g}=p,rot=index>=11,wide=index===13
 const tall=[0,1,2,3,7,9].includes(index)
 const h=rot?100:index===8?44:index===9?68:tall?102:74
 const cy=rot?89:index===8?27:index===9?39:index===6?43:tall?73.54:38.76
 const width=rot?(wide?400:250):index===4?199.35:270
 const sh=rot?298.2:index===8?278.4:index===9?312:470.4
 const sw=rot?(wide?1200:750):1267.2
 const sx=rot?(1200-sw)/2:Math.floor(index/5)*1280+6.4
 const sy=rot?(index-11)*300+.9:(index%5)*480+(480-sh)/2
 g.drawImage(rot?rotor:rear,sx,sy,sw,sh,(w-width)/2,cy-h/2,width,h)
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
   const u=index===1?compassOffsets[i]:(i-(racks.length-1)/2)*pitch,x=142.5+u*scale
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
 const a=aircraft[index]
 const canvas=index>=11?weaponPage(a.id,selections[index],projection):fixedPage(a,$('weapon').value)
 canvas.setAttribute('aria-label',a.id+' · '+$('weapon').value)
 $('glass').replaceChildren(canvas)
}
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
