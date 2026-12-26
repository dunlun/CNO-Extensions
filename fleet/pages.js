const $=id=>document.getElementById(id)
const pages=['NAV','DAMAGE','FUEL','DEFENSE','FLIGHT']
const notes=[
 'Turn toward the cyan marker for the nearest friendly base. Travel time assumes a direct flight at the current ground speed.',
 'The diagram groups parts by location. Change the hit severity to compare an intact, damaged or detached left wing. Component mapping still needs in-game verification.',
 'Arrival fuel assumes a direct return at constant speed and burn. The amber mark reserves five minutes of fuel.',
 'Each green diamond is 90° from an incoming bearing. In a salvo, two missiles share one bearing. The diamonds are aiming references only.',
 'Adjust bank and pitch to move the horizon behind the fixed aircraft symbol. This instrument belongs to the cockpit page only.'
]
const controls={
 hdg:['Heading',0,359,'°'],hit:['Hit severity',0,100,'%'],fuel:['Fuel',0,100,'%'],
 range:['Distance to base',1,160,' km'],burn:['Consumption',10,130,' kg/min'],
 threat:['Threat bearing',0,359,'°'],bank:['Bank',-80,80,'°'],pitch:['Pitch',-30,30,'°']
}
const shown=[['hdg','range','fuel'],['hit','fuel','hdg'],['fuel','burn','range'],['threat','hdg'],['bank','pitch','hdg']]
let page=1,s
const green='#87ff9b',dim='#4cab71',amber='#ffca55',red='#ff6458',cyan='#79e5fa',gray='#84999d'
const rad=Math.PI/180
const bearing=x=>String((Math.round(x)%360+360)%360).padStart(3,'0')+'°'
const time=m=>`${Math.floor(m*60/60).toString().padStart(2,'0')}:${String(Math.floor(m*60)%60).padStart(2,'0')}`
const text=(x,y,v,size=21,c=green,anchor='middle')=>`<text x="${x}" y="${y}" fill="${c}" text-anchor="${anchor}" dominant-baseline="central" font-size="${size}">${v}</text>`
const path=(d,c=green,w=2,fill='none')=>`<path d="${d}" fill="${fill}" stroke="${c}" stroke-width="${w}" stroke-linejoin="round"/>`
const circle=(x,y,r,c=dim,w=1.6)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="none" stroke="${c}" stroke-width="${w}"/>`
const group=(transform,body)=>`<g transform="${transform}">${body}</g>`
const rotate=(angle,body)=>group(`rotate(${angle} 420 288)`,body)
const at=(a,r)=>[420+r*Math.sin(a*rad),288-r*Math.cos(a*rad)]
const stat=(x,y,name,value,color=green)=>text(x,y,name,17,dim)+text(x,y+31,value,25,color)
const ticks=(count,fn)=>Array.from({length:count},(_,i)=>fn(i)).join('')
const plane=path('M420 266V305M395 294L420 283L445 294M411 306L420 302L429 306',green,4)
function frame(title,state,ink,stats){
 let out=path('M0 56H840M252 0L289 56H551L588 0M243 9L268 47M597 9L572 47M0 514H840M0 487Q23 487 42 514M840 487Q817 487 798 514',green,2)
 out+=text(420,26,title,30)+text(119,28,'FS-12',22)+text(721,28,state,21,ink)
 stats.forEach(([label,value,c],i)=>{
  out+=stat(105+210*i,535,label,value,c)
  if(i)out+=path(`M${i*210+7} 526l-14 54`,dim,1.5)
 })
 return out
}
function damage(lost){
 const severe=s.hit>=75,failed=s.hit===100
 const zones=[
  ['RADAR',0,409,158],['L WING',s.hit,292,319],['L TAIL',severe?32:0,349,433],
  ['COCKPIT',0,433,208],['R WING',0,548,319],['ENGINE',s.hit>30?Math.round(s.hit*.45):0,439,388]
 ]
 const colors=zones.map(([,v])=>lost?gray:v>=75?red:v>0?amber:green)
 let out=frame('DAMAGE',lost?'NO DATA':severe?'CRITICAL':s.hit?'CAUTION':'NORMAL',lost?gray:colors[1],
  [['AFFECTED',lost?'--':zones.filter(z=>z[1]).length+' / 6',colors[1]],['DETACHED',lost?'--':failed?1:0,failed?red:green],['FUEL',fuelText(),fuelColor()],['HDG',bearing(s.hdg)]])
 out+=`<defs><pattern id="grid" width="32" height="32" patternUnits="userSpaceOnUse"><path d="M32 0H0V32" fill="none" stroke="#133127"/></pattern></defs><rect x="198" y="72" width="444" height="430" fill="url(#grid)"/>`
 out+=path('M198 100V74H224M616 74H642V100M198 470V496H224M616 496H642V470',dim)
 const part=(d,i)=>path(d,colors[i],2,colors[i]+'24')
 for(const sign of [1,-1]){
  let w=sign===1?1:4,t=sign===1?2:4
  let half=part('M383 231L226 344L224 372L367 354L391 315Z',w)
  half+=path('M227 346L366 329L359 354M282 340L279 365M231 330V375M238 339L236 370M367 256L375 312L351 332',colors[w],1.4)
  half+=part('M390 376L320 442L321 461L398 444L402 404Z',t)
  half+=path('M324 443L387 430M353 410L350 438',colors[t],1.4)
  half+=part('M403 183L374 245L386 248L380 325L394 402L403 405Z',3)
  half+=path('M397 222L389 269L392 319M381 260L396 247M386 338L399 372',colors[3],1.4)
  out+=group(`translate(${sign===1?0:840} 0) scale(${sign} 1)`,half)
 }
 out+=part('M402 171Q405 121 420 85Q435 121 438 171Z',0)
 out+=part('M402 171H438L447 265L439 318H401L393 265Z',3)
 out+=part('M401 318H439L443 404L438 450H402L397 404Z',5)
 out+=path('M420 77V89M406 151H434',colors[0],1.4)
 out+=path('M408 220Q420 148 432 220L435 252Q420 282 405 252Z M407 228Q420 221 433 228M420 270V311',colors[3])
 out+=path('M399 345H441M398 395H442M399 410H441M401 435H439M409 414L411 448M420 414V448M431 414L429 448',colors[5],1.5)
 zones.forEach(([label,v,x,y],i)=>{
  const left=i<3,cy=137+(i%3)*138,c=colors[i],a=left?98:742
  const state=lost?'--':v===100?'DETACHED':v>=75?'CRITICAL':v?'DAMAGED':'OK'
  out+=path(`M${left?176:664} ${cy}H${left?211:629}L${left?247:593} ${y}H${x}`,c,1.5)
  out+=`<circle cx="${x}" cy="${y}" r="4" fill="${c}"/>`
  out+=text(a,cy-16,label,20)+text(a,cy+13,state,22,c)
  out+=ticks(10,j=>path(`M${a-58+j*12} ${cy+37}h9`,lost||j>=Math.round((100-v)/10)?'#294138':c,5))
 })
 return out
}
const imperial=()=>$('units').selectedIndex===1
const dist=v=>(v/(imperial()?1.852:1)).toFixed(1)+(imperial()?' NM':' KM')
const mass=v=>Math.round(v*(imperial()?2.20462:1))+(imperial()?' LB':' KG')
const speed=()=>imperial()?'342 KT':'634 KM/H'
const fuelText=()=>s.scene===4?'--':s.fuel+'%'
const fuelColor=()=>s.scene===4?gray:s.fuel<=15?red:s.fuel<30?amber:green
function navigation(lost){
 const delta=(318-s.hdg+540)%360-180
 let out=frame('NAV',lost?'NO BASE':'DIRECT',lost?gray:cyan,
  [['GROUND SPD',speed()],['BASE BRG',lost?'--':'318°',cyan],['ETE',lost?'--':time(s.range/634*60)],['FUEL',fuelText(),fuelColor()]])
 out+=circle(420,288,191)+circle(420,288,122)+plane
 out+=ticks(72,i=>{
  const a=i*5-s.hdg
  return rotate(a,path(`M420 97v${i%6?8:16}`,green,2))+(i%6?'':text(...at(a,157),({0:'N',90:'E',180:'S',270:'W'})[5*i]||5*i))
 })
 out+=path('M411 76L420 93L429 76Z',green,2,green)+stat(100,112,'HEADING',bearing(s.hdg))+stat(741,112,'TURN',lost?'--':delta===0?'ON CRS':`${delta<0?'L':'R'} ${Math.abs(delta)}°`,cyan)
 if(!lost)out+=rotate(delta,path('M420 247V131M405 151L420 128L435 151M420 335V422',cyan,3))
 return out+stat(100,408,'BASE',lost?'--':dist(s.range))+stat(741,408,'ENDURANCE',lost?'--':time(s.fuel*40/s.burn))
}
function fuel(lost){
 const kg=s.fuel*40,trip=s.range/634*60*s.burn,margin=kg-trip-5*s.burn
 const color=fuelColor(),mark=(trip+5*s.burn)/4000
 let out=frame('FUEL',lost?'NO DATA':kg<trip?'SHORT':margin<0?'RESERVE':'NORMAL',lost?gray:kg<trip?red:margin<0?amber:green,
  [['BASE',lost?'--':dist(s.range)],['TRIP FUEL',lost?'--':mass(trip)],['5 MIN RES',lost?'--':mass(5*s.burn)],['MARGIN',lost?'--':mass(margin),margin<0?red:green]])
 out+=ticks(51,i=>rotate(-125+i*5,path('M420 97V119',!lost&&s.fuel>0&&i<=s.fuel/2?color:'#223b30',11)))
 if(!lost)out+=rotate(-125+250*mark,path('M410 88L420 103L430 88Z',amber,1,amber))
 out+=text(420,220,'REMAINING',20,dim)+text(420,286,fuelText(),70,color)+text(420,343,lost?'--':mass(kg),28)
 return out+stat(114,160,'BURN',lost?'--':mass(s.burn)+'/MIN')+stat(726,160,'ENDURANCE',lost?'--':time(kg/s.burn))+stat(420,429,'AT BASE',lost||kg<trip?'--':mass(kg-trip),margin<0?amber:green)
}
function defense(lost){
 const count=lost||s.scene===0?0:s.scene===2?3:1
 let out=frame('DEFENSE',lost?'RWR OFF':count?'MISSILE '+count:'CLEAR',lost?gray:count?red:green,
  [['FLARE',18,cyan],['ECM','72%'],['CHAFF',24],['DECOY',2]])
 out+=plane+circle(420,288,200)+circle(420,288,138)+circle(420,288,74)
 for(const x of [220,620])out+=path(`M${x} 270h${x===220?15:-15}v36H${x}`,green,3)
 const a=s.threat-s.hdg
 if(!lost)out+=rotate(a+146,path('M420 144V258',dim))+text(...at(a+146,130),'20')
 for(let i=0;i<count;i++){
  const angle=a+(i===2?117:0),r=i===1?85:148
  if(i!==1){
   out+=rotate(angle,path('M420 260V90M393 94Q420 90 447 94',red,2.5))
   for(const sign of [-90,90])out+=rotate(angle+sign,path('M420 98L429 108L420 118L411 108Z M420 123V140',green,3))
  }
  const [x,y]=at(angle,r)
  out+=circle(x,y,19,red,2.5)+text(x,y,'M',24,red)
 }
 return out+stat(102,115,'HEADING',bearing(s.hdg))+stat(738,115,'THREAT',count?bearing(s.threat):'--',red)+stat(102,414,'BEAM L',count?bearing(s.threat-90):'--')+stat(738,414,'BEAM R',count?bearing(s.threat+90):'--')
}
function flight(lost){
 let out=frame('FLIGHT',lost?'ATT OFF':'ATT',lost?gray:green,
  [['HEADING',bearing(s.hdg)],['BANK',lost?'--':s.bank+'°'],['PITCH',lost?'--':s.pitch+'°'],['FUEL',fuelText(),fuelColor()]])
 out+=circle(420,288,195,green,2)
 if(!lost){
  let ladder='<rect x="0" y="-180" width="840" height="468" fill="#133c50"/><rect x="0" y="288" width="840" height="468" fill="#49382a"/>'
  ladder+=path('M0 288H840','#e3ffff',3)+ticks(17,i=>{
   const v=(i-8)*5,y=288-v*6
   return v===0?'':path(`M${i%2?386:358} ${y}H${i%2?454:482}`,'#ecfff7',2)+(i%2?'':text(330,y,v,17,'white')+text(510,y,v,17,'white'))
  })
  out+=`<clipPath id="scope"><circle cx="420" cy="288" r="193"/></clipPath><g clip-path="url(#scope)">${rotate(-s.bank,group(`translate(0 ${s.pitch*6})`,ladder))}</g>`
  out+=path('M316 288H392L404 300M524 288H448L436 300M415 288H425',amber,5)
 }
 return out+stat(107,253,'GROUND SPD',speed())+stat(730,253,'ALTITUDE',imperial()?'4 068 FT':'1 240 M')
}
function draw(){
 const lost=s.scene===4
 $('screen').innerHTML=[navigation,damage,fuel,defense,flight][page](lost)
 $('screen').setAttribute('aria-label',pages[page]+' · '+$('scene').selectedOptions[0].text)
 for(const key of shown[page]){
  $('v'+key).textContent=key==='range'?dist(s.range):key==='burn'?mass(s.burn)+'/MIN':s[key]+controls[key][3]
 }
}
function select(i){
 page=i
 document.querySelectorAll('nav button').forEach((b,j)=>b.setAttribute('aria-pressed',j===i))
 $('title').textContent=pages[i]+' / '+String.fromCharCode(65+i)
 $('note').textContent=notes[i]
 $('sliders').innerHTML=shown[i].map(key=>{
  const [label,min,max]=controls[key]
  return `<label><span class="line">${label}<output id="v${key}"></output></span><input type="range" id="${key}" min="${min}" max="${max}" value="${s[key]}"></label>`
 }).join('')
 for(const key of shown[i])$(key).oninput=e=>{s[key]=+e.target.value;draw()}
 draw()
}
function reset(){
 const scene=$('scene').selectedIndex
 s={scene,hdg:287,hit:[0,82,43,0,0][scene],fuel:[87,58,39,9,0][scene],range:scene===3?112:64,burn:scene===3?68:47,threat:325,bank:22,pitch:6}
 select(page)
}
pages.forEach((name,i)=>{
 const b=document.createElement('button')
 b.innerHTML=`<span>${String.fromCharCode(65+i)}</span>${name}`
 b.onclick=()=>select(i)
 document.querySelector('nav').append(b)
})
document.onkeydown=e=>{
 if(!e.altKey&&!e.ctrlKey&&!e.metaKey&&e.target.tagName!=='SELECT'&&/^[a-e]$/i.test(e.key))select(e.key.toUpperCase().charCodeAt(0)-65)
}
$('reset').onclick=$('scene').onchange=reset
$('units').onchange=draw
reset()
