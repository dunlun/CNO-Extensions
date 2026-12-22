// Demo stations: lateral position, longitudinal position, weapon index, quantity.
const profile={
 names:['GUN 20MM ROT','AAM-29','IR-MSL','BOMB 250'],
 icons:['Gun20.png',null,null,null],
 half:'M0 4 Q5 8 7 28 L10 40 17 45 20 57 71 86 71 96 24 88 16 96 30 116 30 123 9 116 7 124 0 124',
 stations:[
  [0,33,0,750],[-13,69,1,2],[13,69,1,2],
  [-63,88,2,1],[63,88,2,1],[-38,81,3,1],[38,81,3,0]
 ]
}
const green='#82fa9d',dim='#399564',bg='#03090b'
const text=(x,y,v,size,c=green)=>`<text x="${x}" y="${y}" fill="${c}" font-size="${size}">${v}</text>`
function badge(id,n,selected){
 const active=selected===id&&n>0
 const size=id&&n>99?9:id&&n>9?12:15
 return `<rect x="-9" y="-10" width="18" height="20" rx="1" fill="${active?green:bg}" stroke="${active?green:n?'#58c885':dim}"/>
 ${active?`<path d="M-11 -7V-13H-5 M5 -13H11V-7 M-11 7V13H-5 M5 13H11V7" fill="none" stroke="#92ffb2" stroke-width="1.5"/>`:''}
 ${text(0,size*.34,id===0?'G':n||'–',size,active?bg:n?green:dim)}`
}
function demoProfile(count){
 if(count===6)return profile
 const stations=[profile.stations[0]]
 for(let i=0;i<count;i++){
  const d=i-(count-1)/2,offset=Math.floor(Math.abs(d))
  const id=[1,3,2][offset%3]
  stations.push([d*150/count,68+Math.abs(d)*42/count,id,id===1?2:1])
 }
 return {...profile,stations}
}
// Reserve the full selection frame (23.5 x 27.5) on every station, even when empty.
function stationLayout(count,span=1){
 const pitch=Math.min(34,156/Math.max(count,1))*span
 const stagger=pitch<19.5
 const k=stagger?Math.min(.73,2*pitch/26):Math.min(1+(span-1)*.14,pitch/26)
 return Array.from({length:count},(_,i)=>{
  const x=(i-(count-1)/2)*pitch
  const y=stagger?56:62-Math.abs(x)/(6*span)
  return {x,y,k,stagger,label:stagger?73+(i%2)*22:y+21*Math.max(1,k)}
 })
}
function aftView(p,selected,span=1){
 const body=1+(span-1)*.45
 const order=p.stations.filter(s=>s[2]!==0).sort((a,b)=>a[0]-b[0])
 const gun=p.stations.find(s=>s[2]===0)
 const slots=stationLayout(order.length,span)
 const pylons=slots.map(({x,y,k,label},i)=>{
  const [,,id,n]=order[i],active=selected===id&&n>0
  const ink=active?green:n?'#58c885':dim
  return `<path d="M${x} 33V${y-4*k}" stroke="${ink}" stroke-width="1.8"/>
  ${n?`<g transform="translate(${x} ${y}) scale(${k})" stroke="${ink}">
   <path d="M-5 -3L5 3M5 -3L-5 3" stroke-width="2"/><circle r="3.5" fill="${active?green:bg}"/></g>`:''}
  ${label-y>24?`<path d="M${x} ${y+5}V${label-11*k}" stroke="${ink}" stroke-width=".8"/>`:''}`
 }).join('')
 const labels=slots.map(({x,label,k},i)=>`<g transform="translate(${x} ${label}) scale(${k})">${badge(order[i][2],order[i][3],selected)}</g>`).join('')
 return `<g transform="translate(0 ${slots[0]?.stagger?20:27})">${pylons}
 <g stroke="#62d991" stroke-width="1.4" fill="#0a251b" stroke-linejoin="round">
 ${[1,-1].map(s=>`<g transform="scale(${s} 1)">
  <path transform="scale(${Math.sqrt(span)} 1)" d="M6 30L23 -14H28L20 30Z M12 24L45 18 42 23 17 30Z"/>
  <path d="M0 24L${16*body} ${35-7*body} ${79*span} 31 ${79*span} 34 ${21*body} 37 ${15*body} ${35+9*body} 0 ${35+11*body}Z"/>
  <path d="M${22*body} 30L${72*span} 33M${13*Math.sqrt(span)} 29L${24*Math.sqrt(span)} -5" stroke="#327452"/></g>`).join('')}
 <circle cy="35" r="${13*body}" fill="#03090b"/><circle cy="35" r="${9*body}" stroke="#397e5c"/>
 <circle cy="35" r="${5*body}" stroke="#397e5c" fill="#03090b"/>
 </g>
  ${gun?`<g transform="translate(0 ${6-13*(body-1)})">${badge(0,gun[3],selected)}</g>`:''}
 ${labels}</g>`
}
function topView(p,selected){
 const k=Math.min(1,150/(26*Math.max(1,p.stations.length-1)))
 return [1,-1].map(side=>`<path d="${p.half}" transform="scale(${side} 1)" fill="#0c2b21" stroke="#54c382" stroke-width="1.5"/>`).join('')+
 p.stations.map(([x,y,id,n])=>`<g transform="translate(${x} ${y}) scale(${id?k:1})">${badge(id,n,selected)}</g>`).join('')
}
function drawStores(svg,p,selected,aspect,rear=false,bottom=false){
 const [w,h]=[[285,148],[230,230],[288,162],[210,280]][aspect]
 const stack=h>=w,split=stack?66:109
 const total=p.stations.reduce((sum,[,,id,n])=>sum+(id===selected?n:0),0)
 const bar=h-(stack?54:40)
 const width=bottom||stack?w:w-split,height=bottom?bar:stack?h-split:h
 const cx=w-width/2,cy=height/2+(stack&&!bottom?split:0)
 const scale=Math.min(width/168,height/136)
 const span=bottom&&rear?Math.min(1.42,width/(168*scale)):1
 const icon=p.icons[selected]
 const row=bar+(h-bar)/2
 const summary=bottom?
  text(w*.19,row-5,'WPN',10,dim)+text(w*.19,row+11,p.names[selected],Math.min(14,w*.05))+
  text(w*.85,row+2,total,23)+text(w*.85,row+14,selected?'STORES':'ROUNDS',9,dim):
  stack?
  text(56,21,p.names[selected],14)+text(w-51,34,total,26)+text(w-51,52,selected?'STORES':'ROUNDS',10,dim):
  text(55,18,'WPN',10,dim)+text(55,36,p.names[selected],14)+text(55,110,total,32)+text(55,131,selected?'STORES':'ROUNDS',11,dim)
 const divider=bottom?`M2 ${bar}H${w-2} M${w*.38} ${bar+5}V${h-6} M${w*.7} ${bar+5}V${h-6}`:
  stack?`M2 66H${w-2}`:`M109 2V${h-2}`
 const iconTransform=bottom?`translate(${w*.54} ${row}) scale(${w*.29/96})`:`translate(55 ${stack?42:59})`
 svg.setAttribute('viewBox',`0 0 ${w} ${h}`)
 svg.innerHTML=`<g font-family="Consolas,monospace" font-weight="bold" text-anchor="middle">
 <path d="M2 2H${w-2}V${h-2}H2Z ${divider}" fill="none" stroke="#236a40" stroke-width="1.5"/>
 ${summary}
 ${icon?`<image href="${icon}" transform="${iconTransform} rotate(-90)" x="-16" y="-48" width="32" height="96"/>`:''}
 <g transform="translate(${cx} ${cy}) scale(${scale}) translate(0 -65)">
 ${rear?aftView(p,selected,span):topView(p,selected)}</g></g>`
}
