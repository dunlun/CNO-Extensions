const $=id=>document.getElementById(id)
const params=new URLSearchParams(location.search)
const modes=['Panel','Cockpit','Displays','Stores','Original','Engines']
let current,photo,mode=Math.max(0,modes.indexOf(params.get('view'))),swapped=false,cm=0,alt=false
if(params.has('export')){
 document.body.classList.add('export')
 $('typeControls').hidden=true
}
function button(parent,label,action){
 const b=document.createElement('button')
 b.textContent=label;b.onclick=action;$(parent).append(b)
}
function highlight(parent,label){
 for(const b of $(parent).children)b.setAttribute('aria-pressed',b.textContent===label)
}
// Project a rectangular canvas onto the four measured screen corners.
function place(c,[a,b,d,e,f,h,i,j]){
 const scale=parseFloat($('photo').dataset.scale)*devicePixelRatio
 const resized=document.createElement('canvas')
 resized.width=Math.max(1,Math.round(scale*Math.hypot(d-a,e-b)))
 resized.height=Math.max(1,Math.round(scale*Math.hypot(i-a,j-b)))
 const g=resized.getContext('2d')
 g.imageSmoothingQuality='high'
 g.drawImage(c,0,0,resized.width,resized.height)
 c=resized
 const u=d-f,v=i-f,m=e-h,n=j-h,p=a-d+f-i,q=b-e+h-j
 const det=u*n-v*m,rx=(p*n-v*q)/det,ry=(u*q-p*m)/det
 const w=c.width,H=c.height
 const mat=[(d-a+rx*d)/w,(e-b+rx*e)/w,0,rx/w,
            (i-a+ry*i)/H,(j-b+ry*j)/H,0,ry/H,0,0,1,0,a,b,0,1]
 c.style.transform=`matrix3d(${mat})`
 $('photo').append(c)
}
function load(i){
 current=fleet[(i+fleet.length)%fleet.length];swapped=alt=false;cm=0
 $('mirror').checked=false
 const a=current
 $('modes').lastElementChild.hidden=!instruments[a.id]
 if(mode===5&&!instruments[a.id])mode=0
 $('title').textContent=a.id+'  /  '+a.name
 highlight('aircraft',a.id)
 $('mirrorLabel').hidden=!a.crew
 $('config').hidden=!a.alternate
 a.initial=a.gun?.[0]||a.racks[Math.floor(a.racks.length/2)].split(':')[0]
 selectLoad()
 const pic=new Image()
 photo=pic
 pic.onload=()=>{if(photo===pic)render()}
 pic.src=a.img?`photos/${a.img}.jpg`:'../FS12.jpg'
}
function configuration(){
 return alt?{...current,gun:['57 MM',150],racks:current.alternate}:current
}
function selectLoad(){
 const a=configuration()
 $('config').textContent=alt?'Use 35 mm':'Use 57 mm'
 const options=new Set([...(a.gun?[a.gun[0]]:[]),...a.racks.map(s=>s.split(':')[0])])
 $('weapon').replaceChildren(...Array.from(options,s=>new Option(s,s)))
 if(!alt)$('weapon').value=a.initial
}
function render(){
 if(!photo?.naturalWidth)return
 const a=configuration(),m=modes[mode],mirror=$('mirror').checked
 highlight('modes',m)
 $('switch').textContent=a.crew?'Pilot: '+(swapped?'RWR':'TSD'):'Swap pages'
 $('cm').textContent='CM: '+cmNames[cm]
 $('note').textContent=(a.crew?(mirror?'Current routing: both seats share one page. ':'Concept: the copilot keeps RWR when the pilot changes pages. '):'')+a.note
 const el=$('photo'),detail=$('detail'),view=$('view')
 view.style.width='100%'
 el.replaceChildren(photo);detail.replaceChildren()
 const inspect=m==='Displays'||m==='Stores'||m==='Engines'
 const gauges=instruments[a.id]||[]
 const faces=gauges.map(spec=>engine(a,spec))
 detail.hidden=!inspect;el.hidden=inspect
 const screens=a.screens.map((corners,i)=>{
  const right=a.screens.length===4?i===1||i===2:i===1
  const isRwr=a.crew?(right&&!mirror)||swapped:right!==swapped
  return page(a,photo,right&&a.second||a.aspect,isRwr,cm)
 })
 const items=a.stores.map(([x,y,u,v,s,t,l,b])=>{
  const ratio=a.id==='AB-4'?10.8:(u-x+s-l)/(t-v+b-y)
  return stores(a,photo,ratio,$('weapon').value)
 })
 if(m==='Displays')detail.append(...screens.slice(0,2))
 else if(m==='Stores')detail.append(items[0])
 else if(m==='Engines'){
  detail.append(engineDetail(a,faces))
  $('note').textContent=a.id==='CI-22'?'Propeller RPM, propeller angle of attack and available power.':
   a.id==='EW-25'?'Green: actual nozzle angle. Amber: commanded angle. Sample shown during transition.':
   'Sample instrument readings. kN = thrust, THR = throttle. Arc scales are illustrative.'
 }
 if(inspect){
  view.style.aspectRatio='2.1'
  if(!params.has('export'))view.style.height='min(64vh, 52vw)'
  for(const c of detail.children){
   c.style.width=m==='Displays'?`${98*c.width/(screens[0].width+screens[1].width)}%`:'100%'
   c.style.height='100%'
  }
 }else{
  const corners=[...a.screens,...a.stores,...gauges.map(g=>g[4])].flat()
  const xs=corners.filter((_,i)=>!(i%2)),ys=corners.filter((_,i)=>i%2)
  let l=Math.min(...xs)-47,r=Math.max(...xs)+47,t=Math.min(...ys)-45,b=Math.min(1125,Math.max(...ys)+50)
  if(m==='Cockpit'){l=t=0;r=2000;b=1125}
  view.style.height='';view.style.aspectRatio=`${r-l}/${b-t}`
  const z=Math.min(view.clientWidth/(r-l),view.clientHeight/(b-t))
  el.dataset.scale=z
  if(m!=='Original'){
   screens.forEach((c,i)=>place(c,a.screens[i]))
   items.forEach((c,i)=>place(c,a.stores[i]))
   faces.forEach((c,i)=>place(c,gauges[i][4]))
  }
  el.style.transform=`translate(${(view.clientWidth-(l+r)*z)/2}px,${(view.clientHeight-(b+t)*z)/2}px) scale(${z})`
 }
 document.body.dataset.ready=a.id
}
fleet.forEach((a,i)=>button('aircraft',a.id,()=>load(i)))
modes.forEach((s,i)=>button('modes',s,()=>{mode=i;render()}))
button('tools','Loadout',()=>{alt=!alt;selectLoad();render()})
$('tools').lastElementChild.id='config'
$('mirror').onchange=$('weapon').onchange=render
$('switch').onclick=()=>{swapped=!swapped;render()}
$('cm').onclick=()=>{do{cm=(cm+1)%4}while(current.cm[cm]==null);render()}
onkeydown=e=>{
 if(e.target.tagName==='SELECT'||e.ctrlKey||e.altKey||e.metaKey)return
 const key=e.key.toLowerCase()
 if(key==='arrowright'||key==='arrowleft')load(fleet.indexOf(current)+(key==='arrowleft'?-1:1))
 if(key==='w'){$('weapon').selectedIndex=($('weapon').selectedIndex+1)%$('weapon').length;render()}
 if(key==='p')$('switch').click()
 if(key==='c')$('cm').click()
 if(key==='e'&&instruments[current.id])$('modes').lastElementChild.click()
 if(/^[1-5]$/.test(key))$('modes').children[Number(key)-1].click()
}
onresize=render
for(const [id,[label]] of Object.entries(typefaces))$('font').add(new Option(label,id))
$('font').onchange=async()=>{
 const chosen=$('font').value
 if(chosen)await document.fonts.load(`16px ${chosen}`)
 if(chosen===$('font').value){face=chosen;render()}
}
if(Object.hasOwn(typefaces,params.get('font'))){
 $('font').value=params.get('font')
 $('font').onchange()
}
load(Math.max(0,fleet.findIndex(a=>a.id===params.get('id'))))
