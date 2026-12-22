// Coordinates in the local airframe view. Stations and loads are illustrative.
const profile={
 names:['GUN 20MM ROT','AAM-29','IR-MSL','BOMB 250'],
 half:'M0 4 Q5 8 7 28 L10 40 17 45 20 57 71 86 71 96 24 88 16 96 30 116 30 123 9 116 7 124 0 124',
 rear:[[0,6],[-13,60],[13,60],[-66,51],[66,51],[-39,56],[39,56]],
 stations:[
  [0,33,0,750],[-13,69,1,2],[13,69,1,2],
  [-63,88,2,1],[63,88,2,1],[-38,81,3,1],[38,81,3,0]
 ]
}
// Side profiles, normalized to a 96 x 32 drawing area.
const silhouettes=[
 `<path d="M3 11H16V9H38L44 11H92V21H44L38 23H16V21H3Z M44 14H92M44 18H92M52 11V21M76 11V21M88 11V21M14 11V21M20 9V23M24 9V23M36 9V23M26 23V27H35V23"/>`,
 `<path d="M3 16Q11 12 23 12H91V20H23Q11 20 3 16Z M37 12L57 2H62L58 12M37 20L57 30H62L58 20M73 12L85 4H90L89 12M73 20L85 28H90L89 20M20 12V20M26 12V20M65 12V20M7 16H89"/>`,
 `<path d="M4 16Q7 13 13 13H91V19H13Q7 19 4 16Z M16 13L23 5H26L25 13M16 19L23 27H26L25 19M69 13L84 3H90L88 13M69 19L84 29H90L88 19M11 13V19M35 13V19M39 13V19M62 13V19M72 16H91"/>`,
 `<path d="M11 16Q15 7 32 7H56L78 13H85V19H78L56 25H32Q15 25 11 16Z M65 10L78 3H86V13M65 22L78 29H86V19M25 8V24M29 7V25M56 7V25M62 16H86M37 7V4H41V7M49 7V4H53V7"/>`
]
function aftView(p,id,total,w,h,stack,text,green,dim){
 const top=stack?66:0,left=stack?0:109
 const scale=Math.min((w-left)/168,(h-top)/126)
 const icon=stack?'translate(9 26) scale(.96)':'translate(7 42)'
 const summary=stack?
  text(56,21,p.names[id],14)+text(w-51,34,total,26)+text(w-51,52,id?'STORES':'ROUNDS',10,dim):
  text(55,18,'WPN',10,dim)+text(55,36,p.names[id],14)+text(55,110,total,32)+text(55,131,id?'STORES':'ROUNDS',10,dim)
 const stations=p.rear.map(([x,y],i)=>{
  const [,,type,n]=p.stations[i],active=type===id&&n>0
  const ink=active?green:n?'#58c885':'#34684e'
  return `<g transform="translate(${x} ${y})">
   ${i?`<path d="M0 ${Math.abs(x)<20?43-y:35-y}V-4" stroke="${ink}" stroke-width="2"/>
    ${n?`<path d="M-5 -3L5 3M5 -3L-5 3" stroke="${ink}" stroke-width="2"/><circle r="3.5" stroke="${ink}" fill="${active?green:'#03090b'}"/>`:''}`:''}
   <g transform="translate(0 ${i?21:0})">
    <rect x="-9" y="-10" width="18" height="20" rx="1" fill="${active?green:'#03090b'}" stroke="${ink}"/>
    ${active?`<path d="M-11 -7V-13H-5 M5 -13H11V-7 M-11 7V13H-5 M5 13H11V7" fill="none" stroke="${green}" stroke-width="1.5"/>`:''}
    ${text(0,5,i?n||'–':'G',15,active?'#03130b':n?green:dim)}
   </g></g>`
 }).join('')
 return `<g font-family="Consolas,monospace" font-weight="bold" text-anchor="middle">
 <path d="M2 2H${w-2}V${h-2}H2Z ${stack?`M2 66H${w-2}`:`M109 2V${h-2}`}" fill="none" stroke="#236a40" stroke-width="1.5"/>
 ${summary}<g transform="${icon}" stroke="${green}" fill="#0c3020" stroke-linejoin="round" stroke-width="1.4">${silhouettes[id]}</g>
 <g transform="translate(${(w+left)/2} ${(h+top)/2}) scale(${scale}) translate(0 -38)">
 <g stroke="#62d991" stroke-width="1.4" fill="#0a251b" stroke-linejoin="round">
 ${[1,-1].map(s=>`<g transform="scale(${s} 1)">
 <path d="M6 30L23 -14H28L20 30Z M12 24L45 18 42 23 17 30Z"/>
 <path d="M0 24L16 28 79 31 79 34 21 37 15 44 0 46Z"/>
 <path d="M22 30L72 33M13 29L24 -5" stroke="#327452"/></g>`).join('')}
 <circle cy="35" r="13" fill="#03090b"/><circle cy="35" r="9" stroke="#397e5c"/>
 <circle cy="35" r="5" stroke="#397e5c" fill="#03090b"/></g>
 ${stations}</g></g>`
}
function drawStores(svg,p,selected,aspect,rear=false){
 const [w,h]=[[285,148],[230,230],[288,162],[210,280]][aspect]
 const stack=h>=w,split=stack?66:109
 const green='#82fa9d',dim='#399564'
 const total=p.stations.reduce((sum,[,,id,n])=>sum+(id===selected?n:0),0)
 const text=(x,y,v,size,c=green)=>`<text x="${x}" y="${y}" fill="${c}" font-size="${size}">${v}</text>`
 const cx=stack?w/2:(w+split)/2,cy=stack?(h+split)/2:h/2
 const scale=Math.min((stack?w:w-split)/164,(stack?h-split:h)/136)
 svg.setAttribute('viewBox',`0 0 ${w} ${h}`)
 if(rear){
  svg.innerHTML=aftView(p,selected,total,w,h,stack,text,green,dim)
  return
 }
 const summary=stack?
  text(w*.32,26,'WPN',12,dim)+text(w*.32,49,p.names[selected],15)+text(w*.81,43,total,28):
  text(55,23,'WPN',12,dim)+text(55,51,p.names[selected],14)+text(55,91,total,34)+text(55,118,selected?'STORES':'ROUNDS',11,dim)
 const icons=p.stations.map(([x,y,id,n])=>{
  const active=selected===id&&n>0
  const label=id===0?'G':n||'–'
  return `<g transform="translate(${x} ${y})"><rect x="-8" y="-10" width="16" height="20" rx="1" fill="${active?green:'#03090b'}" stroke="${active?green:dim}"/>
   ${active?'<path d="M-11 -7V-13H-5 M5 -13H11V-7 M-11 7V13H-5 M5 13H11V7" fill="none" stroke="#92ffb2" stroke-width="1.5"/>':''}
   ${text(0,5,label,15,active?'#03130b':n?green:dim)}</g>`
 }).join('')
 svg.innerHTML=`<g font-family="Consolas,monospace" font-weight="bold" text-anchor="middle">
 <path d="M2 2H${w-2}V${h-2}H2Z ${stack?`M2 ${split}H${w-2}`:`M${split} 2V${h-2}`}" stroke="#236a40" fill="none" stroke-width="1.5"/>
 ${summary}
 <g transform="translate(${cx} ${cy}) scale(${scale}) translate(0 -65)">
 ${[1,-1].map(side=>`<path d="${p.half}" transform="scale(${side} 1)" fill="#0c2b21" stroke="#54c382" stroke-width="1.5" stroke-linejoin="round"/>`).join('')}
 <path d="M0 12V112 M-7 95L-6 114H6L7 95 M-20 58L-14 92 M20 58L14 92" fill="none" stroke="#34855a"/>
 ${icons}</g></g>`
}
