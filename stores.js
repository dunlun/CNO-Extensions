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
function badge(id,n,selected,circle=false){
 const active=selected===id&&n>0
 const shape=circle?'<circle r="12"':'<rect x="-9" y="-10" width="18" height="20" rx="1"'
 return `${shape} fill="${active?green:bg}" stroke="${active?green:dim}" stroke-width="1.3"/>
 ${text(0,5,id===0?'G':n||'–',id&&n>9?12:15,active?bg:n?green:dim)}`
}
function aftView(p,selected){
 const order=p.stations.filter(s=>s[2]!==0).sort((a,b)=>a[0]-b[0])
 const pitch=Math.min(34,156/Math.max(1,order.length))
 const k=Math.min(1,pitch/25)
 const gun=p.stations.find(s=>s[2]===0)
 const stations=order.map(([,,id,n],i)=>{
  const x=(i-(order.length-1)/2)*pitch
  const start=Math.abs(x)<15?64:59-Math.abs(x)*.04
  return `<path d="M${x} ${start}V${98-10*k}" stroke="${id===selected&&n?green:dim}" stroke-width="1.5"/>
  <g transform="translate(${x} 98) scale(${k})">${badge(id,n,selected)}</g>`
 }).join('')
 return `${stations}
 <g stroke="#62d991" stroke-width="1.7" fill="#0b291e" stroke-linejoin="round">
  <path d="M-4 44L-2 12H2L4 44Z"/>
  <path d="M-8 39L-32 31L-30 36L-10 46H10L30 36L32 31L8 39Z"/>
  <path d="M-79 51L-16 46Q-12 36 0 36Q12 36 16 46L79 51L77 56L17 59Q12 71 0 71Q-12 71 -17 59L-77 56Z"/>
 </g>
 <g stroke="#419968" stroke-width="1" fill="none" stroke-linejoin="round">
  ${[-1,1].map(side=>`<g transform="scale(${side} 1)">
   <path d="M21 58L22 54L70 53L71 56M49 53.5L50 57M73 51L74 56"/>
   <path d="M2.5 21L.5 22V35M15 41L26 35.5"/>
   <path d="M4 40Q12 42 14 49M5 68Q11 66 14 60"/>
  </g>`).join('')}
 </g>
 <g transform="translate(0 54)">${gun?badge(0,gun[3],selected,true):`<circle r="10" stroke="${green}" fill="${bg}"/>`}</g>`
}
function topView(p,selected){
 return [1,-1].map(side=>`<path d="${p.half}" transform="scale(${side} 1)" fill="#0c2b21" stroke="#54c382" stroke-width="1.5"/>`).join('')+
 p.stations.map(([x,y,id,n])=>`<g transform="translate(${x} ${y})">${badge(id,n,selected)}</g>`).join('')
}
function drawStores(svg,p,selected,aspect,rear=false){
 const [w,h]=[[285,148],[230,230],[288,162],[210,280]][aspect]
 const stack=h>=w,split=stack?66:109
 const total=p.stations.reduce((sum,[,,id,n])=>sum+(id===selected?n:0),0)
 const cx=stack?w/2:(w+split)/2,cy=stack?(h+split)/2:h/2
 const scale=Math.min((stack?w:w-split)/168,(stack?h-split:h)/136)
 const icon=p.icons[selected]
 const summary=stack?
  text(56,21,p.names[selected],14)+text(w-51,34,total,26)+text(w-51,52,selected?'STORES':'ROUNDS',10,dim):
  text(55,18,'WPN',10,dim)+text(55,36,p.names[selected],14)+text(55,110,total,32)+text(55,131,selected?'STORES':'ROUNDS',11,dim)
 svg.setAttribute('viewBox',`0 0 ${w} ${h}`)
 svg.innerHTML=`<g font-family="Consolas,monospace" font-weight="bold" text-anchor="middle">
 <path d="M2 2H${w-2}V${h-2}H2Z ${stack?`M2 66H${w-2}`:`M109 2V${h-2}`}" fill="none" stroke="#236a40" stroke-width="1.5"/>
 ${summary}
 ${icon?`<image href="${icon}" transform="translate(55 ${stack?42:59}) rotate(-90)" x="-16" y="-48" width="32" height="96"/>`:''}
 <g transform="translate(${cx} ${cy}) scale(${scale}) translate(0 -65)">
 ${rear?aftView(p,selected):topView(p,selected)}</g></g>`
}
