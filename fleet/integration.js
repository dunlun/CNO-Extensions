face='Chakra'
const $=id=>document.getElementById(id)
const jet=fleet.find(a=>a.id==='KR-67')
const gauges=instruments[jet.id],red='#ff6359'
const sliders=['damage','fuel','burn','range']
let integrated=true,cockpit=false
for(const name of new Set([...jet.racks.map(r=>r.split(':')[0]),jet.gun[0]]))
 $('weapon').add(new Option(name,name))

function damageLayer(p,hit,engineHit,lost){
 if(!hit&&!lost)return
 const {g,text,path,line}=p
 const ink=lost?dim:hit>=75?red:amber
 const label=lost?'DMG --':(engineHit?'R ENG':'L WING')+(hit>=75?' CRIT':' DMG')
 const x=engineHit?42:-105
 text(x,engineHit?-45:-29,label,11,ink,'center',62)
 if(lost)return
 // Repaint only the affected silhouette before the connectors and badges.
 g.save()
 const region=new Path2D(engineHit?'M8 -9H34V8H8Z':'M-100 -4H-35V22H-100Z')
 g.clip(region)
 const tinted={...p,path:(d,c,fill,w)=>path(d,ink,fill?ink+'44':null,w)}
 rearModel(jet.id,tinted)
 g.restore()
 if(engineHit)path('M42 -39V-29L21 -17V-9',ink)
 else path('M-105 -21V-14L-84 -4',ink)
 if(hit>=75){
  const cx=engineHit?21:-51,cy=engineHit?0:8
  for(const sign of [-1,1])line(cx-4,cy+4*sign,cx+4,cy-4*sign,ink,2)
 }
}
function engineGlass(right,hit,imperial,rows){
 const p=pen(220,220),{canvas,text,line,box,band}=p
 const damage=right?hit:0
 const status=damage>=75?'CRITICAL':damage?'DAMAGED':'NOMINAL'
 const ink=damage>=75?red:damage?amber:green
 const thrust=58*(1-damage/100),rpm=84*(1-damage/100)
 text(110,14,right?'ENGINE RIGHT':'ENGINE LEFT',17)
 box(62,27,96,19,damage?'#3a2117':'#103824')
 text(110,36,status,14,ink)
 const top=integrated?52:65,y=integrated?103:142
 band(5,215,top)
 line(110,top+9,110,integrated?149:208)
 dial(p,55,y,integrated?42:47,imperial?'LBF':'KN',imperial?String(Math.round(thrust*224.809)):thrust.toFixed(1),thrust/100)
 dial(p,165,y,integrated?42:47,'RPM',Math.round(rpm)+'%',rpm/100)
 if(integrated){
  band(5,215,154)
  rows.forEach(([key,value,color],i)=>{
   text(11,172+i*29,key,14,dim,'left')
   text(209,172+i*29,value,17,color,'right',125)
  })
 }
 return canvas
}
function render(){
 const [hit,fuel,burn,range]=sliders.map(id=>+$(id).value)
 const scenario=$('scene').selectedIndex,imperial=$('units').selectedIndex===1
 const lost=scenario===5,engineHit=scenario===2,noBase=lost||scenario===4
 const mass=v=>Math.round(v*(imperial?2.20462:1))+(imperial?' LB':' KG')
 const distance=(range/(imperial?1.852:1)).toFixed(1)+(imperial?' NM':' KM')
 const kg=fuel*60,minutes=burn?kg/burn:null,ete=range/720*60
 const margin=minutes===null||noBase?null:minutes-ete-5
 const duration=m=>Math.floor(m/60)+':'+String(Math.floor(m%60)).padStart(2,'0')
 const warn=margin===null?dim:margin<0?red:margin<5?amber:green
 const value=margin===null?'--':(margin<0?'−':'+')+Math.abs(margin).toFixed(1)+' MIN'
 $('damageValue').value=lost?'--':hit+'%'
 $('fuelValue').value=lost?'--':fuel+'%'
 $('burnValue').value=lost?'--':mass(burn)+'/MIN'
 $('rangeValue').value=noBase?'--':distance
 $('speed').textContent=imperial?'389 kt':'720 km/h'
 $('summary').textContent=!integrated?'Thrust and RPM only':margin===null?'RTB estimate unavailable':`Base ${distance} · ${ete.toFixed(1)} min away · ${margin < -5?'Insufficient fuel to reach base':margin<0?'Below reserve':'Reserve covered'}`
 const left=[['FUEL',lost?'--':fuel+'%',lost?dim:fuel<=15?amber:green],['BURN',lost?'--':mass(burn)+'/MIN',green]]
 const right=[['END H:M',lost||minutes===null?'--':duration(minutes),green],['RTB Δ',value,warn]]
 const screens=[stores(jet,null,129/75,$('weapon').value,integrated?p=>damageLayer(p,hit,engineHit,lost):null),
  engineGlass(false,0,imperial,left),engineGlass(true,engineHit?hit:0,imperial,right)]
 if(cockpit){
  const photo=$('photo'),scale=$('view').clientWidth/620
  photo.replaceChildren($('image'))
  photo.dataset.scale=scale
  photo.style.transform=`scale(${scale}) translate(-935px,-490px)`
  screens.forEach((canvas,i)=>place(canvas,i?gauges[i-1][4]:jet.stores[0]))
 }else{
  $('stores').replaceChildren(screens[0])
  $('pair').replaceChildren(...screens.slice(1))
 }
}
function reset(){
 const i=$('scene').selectedIndex
 const defaults=[[0,74,68,82],[82,46,74,95],[52,42,81,92],[0,12,100,124],[0,51,70,94],[0,0,0,1]][i]
 sliders.forEach((key,j)=>{
  $(key).value=defaults[j]
  $(key).disabled=i===5||(i===4&&key==='range')
 })
 render()
}
function mode(inCockpit,added){
 cockpit=inCockpit;integrated=added
 $('view').hidden=!cockpit;$('instruments').hidden=cockpit
 for(const [id,on] of [['cockpit',cockpit],['detail',!cockpit],['compare',integrated],['original',!integrated]])
  $(id).setAttribute('aria-pressed',on)
 render()
}
$('detail').onclick=()=>mode(false,integrated)
$('cockpit').onclick=()=>mode(true,integrated)
$('compare').onclick=()=>mode(cockpit,true)
$('original').onclick=()=>mode(cockpit,false)
$('scene').onchange=$('reset').onclick=reset
for(const id of [...sliders,'weapon','units'])$(id).oninput=render
window.onresize=()=>{if(cockpit)render()}
reset()
document.fonts.ready.then(render)
