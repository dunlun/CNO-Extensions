// Coordinates in the local airframe view. Stations and loads are illustrative.
const profile={
 names:['GUN 20MM ROT','AAM-29','IR-MSL','BOMB 250'],
 half:'M0 4 Q5 8 7 28 L10 40 17 45 20 57 71 86 71 96 24 88 16 96 30 116 30 123 9 116 7 124 0 124',
 stations:[
  [0,33,0,750],[-13,69,1,2],[13,69,1,2],
  [-63,88,2,1],[63,88,2,1],[-38,81,3,1],[38,81,3,0]
 ]
}
function drawStores(svg,p,selected,aspect){
 const [w,h]=[[285,148],[230,230],[288,162],[210,280]][aspect]
 const stack=h>=w,split=stack?66:109
 const green='#82fa9d',dim='#399564'
 const total=p.stations.reduce((sum,[,,id,n])=>sum+(id===selected?n:0),0)
 const text=(x,y,v,size,c=green)=>`<text x="${x}" y="${y}" fill="${c}" font-size="${size}">${v}</text>`
 const cx=stack?w/2:(w+split)/2,cy=stack?(h+split)/2:h/2
 const scale=Math.min((stack?w:w-split)/164,(stack?h-split:h)/136)
 svg.setAttribute('viewBox',`0 0 ${w} ${h}`)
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
