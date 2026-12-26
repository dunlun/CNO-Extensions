face='Chakra'
const $=id=>document.getElementById(id)
const rad=Math.PI/180,red='#ff6359',lime='#97ffaf',gold='#ffca60'
const bearing=n=>((Math.round(n)%360+360)%360).toString().padStart(3,'0')+'°'
const point=(a,r)=>[Math.sin(a*rad)*r,-Math.cos(a*rad)*r]
const modes=[
 [
  ['A · Priority','Corner brackets isolate the primary emitter. A short signal history sits below its strength. After signal loss, a dashed bearing fades over three seconds.'],
  ['B · Sectors','Colored arcs mark threat sectors. Inward missile chevrons mean closing; outward means opening. Two missiles can share one bearing.'],
  ['C · Beam','Steer a green diamond to 12 o’clock for a perpendicular heading. Each missile bearing gets a pair; a primary radar lock supplies the pair before launch. The red arc marks the missile bearing.']
 ],[
  ['A · Slim pair','Narrow open chevrons with fine strokes and sharp tips.'],
  ['B · Tapered','Solid tapered wings converge on two sharp inward points.'],
  ['C · Spearhead','A filled tip leads a single open chevron.'],
  ['Original −15%','Original double chevron reduced by 15%. All options retain the upright M.']
 ]
]
const views=[$('receiver'),$('helmet')],selected=[2,2]
const glyphs=[
 ['M-6 -12L0 -2L6 -12M-6 -2L0 8L6 -2',1.8],
 ['M-7.5 -12L0 -5L7.5 -12L0 0Z M-7.5 -3L0 4L7.5 -3L0 9Z',0],
 ['M-7 -12L0 -4L7 -12',2,'M-6.5 -4L0 9L6.5 -4L0 0Z'],
 ['M-7.5 -12L0 0L7.5 -12M-7.5 -3L0 9L7.5 -3',2.8]
].map(([d,width,tip])=>[new Path2D(d),width,tip&&new Path2D(tip)])
function missileGlyph(g,mode){
 const [shape,width,tip]=glyphs[mode]
 g.save();g.scale(.85,.85)
 g.lineJoin='miter';g.lineCap=mode===3?'round':'butt'
 g.fillStyle=g.strokeStyle=red
 if(width){g.lineWidth=width;g.stroke(shape)}else g.fill(shape)
 if(tip)g.fill(tip)
 g.restore()
}
const scope=pen(420,296),hud=pen(1280,720)
const sky=new Image()
let playing=false,elapsed=0,last=0,frame=0,expanded=-1
function focusView(index){
 expanded=index
 $('views').classList.toggle('focus',index>=0)
 views.forEach((v,i)=>{
  v.hidden=index>=0&&index!==i
  v.querySelector('button').textContent=index===i?'← Both displays':'Enlarge ↗'
 })
 render()
}
function choose(i,k){
 selected[i]=k
 const v=views[i]
 Array.from(v.querySelector('.modes').children).forEach((btn,j)=>btn.setAttribute('aria-pressed',String(j===k)))
 v.querySelector('.description').textContent=modes[i][k][1]
}
views.forEach((v,i)=>{
 const screen=v.querySelector('.screen')
 screen.append(i?hud.canvas:scope.canvas)
 screen.onclick=v.querySelector('button').onclick=()=>focusView(expanded===i?-1:i)
 modes[i].forEach(([title],k)=>{
  const btn=document.createElement('button')
  btn.textContent=title;btn.onclick=()=>{choose(i,k);render()}
  if(i===1){
   const icon=document.createElement('canvas'),ctx=icon.getContext('2d')
   icon.width=96;icon.height=84
   icon.style.cssText='width:48px;height:42px;margin:0 auto 5px;background:#102941;border-radius:4px'
   ctx.translate(48,42);ctx.rotate(Math.PI/3);ctx.scale(3.2,3.2)
   missileGlyph(ctx,k);btn.prepend(icon)
  }
  v.querySelector('.modes').append(btn)
 })
 choose(i,selected[i])
})
function sample(){
 const scene=$('scene').selectedIndex,metric=$('units').selectedIndex===0,limited=$('limited').checked
 const off=scene===5,lost=scene===4,alert=scene===2||scene===3,live=!off&&!lost
 const heading=+$('heading').value
 const t=elapsed,a=+$('bearing').value-heading+(live?18*Math.sin(t*.43):0)
 const busy=$('busy').checked,cm=+$('cm').value
 const height=v=>metric?Math.round(v)+' M':Math.round(v*3.28084)+' FT'
 const id=limited?'U':'20',contacts=[]
 if(live){
  contacts.push({a,id,state:Math.min(scene,2),r:78,primary:true})
  if(busy)for(const [offset,label,r,state] of [[-98,'12',95,0],[110,'SAM',80,scene?1:0],[180,'NAV',103,0],[-153,'U',69,0]])
   contacts.push({a:a+offset,id:limited?'U':label,r,state})
 }
 const missiles=[]
 if(alert){
  const dir=a+24+5*Math.sin(t*.7),closing=Math.cos(t*.75)>=0
  missiles.push({a:dir,r:65-16*Math.sin(t*.75),closing})
  if(scene===3)missiles.push({a:dir,r:102,closing:true},{a:a-135,r:56,closing:false})
 }
 const strength=x=>Math.round(71+13*Math.sin(x*1.5)+5*Math.cos(x*3.1))
 return {scene,metric,limited,off,lost,alert,live,t,a,heading,cm,height,id,contacts,missiles,strength,
  blink:Math.floor(t*6)%2===0,flash:Math.floor(t*4)%2===0,trail:lost?Math.max(0,1-t/3):0}
}
function rotate(g,a,fn){g.save();g.rotate(a*rad);fn();g.restore()}
function beamPairs(s){
 if(!s.live)return []
 const sources=s.missiles.length?s.missiles:s.contacts.filter(q=>q.primary&&q.state===1)
 const pairs=[]
 for(const q of sources){
  if(!Number.isFinite(q.a))continue
  const axis=((q.a+90)%180+180)%180
  // Opposite bearings have the same two perpendicular directions.
  if(pairs.some(pair=>Math.abs(pair[0]-axis)<1e-6))continue
  pairs.push([axis,axis+180])
 }
 return pairs
}
function rwr(s,mode,panel=scope,study=null){
 const {g,line,arc,box,text,path,band,caution}=panel
 const cx=210,cy=158,r=125.5,outer=134
 const ink=[green,amber,red],color=s.alert?red:s.scene===1?amber:green
 const count=n=>s.off?'--':s.contacts.filter(q=>q.state===n).length
 box(0,0,420,296,dark);box(1,1,418,294,edge,false)
 box(5,4,46,15,green,false);text(28,12,'RWR',10)
 text(71,12,'SRCH '+count(0),8.5);text(110,12,'LOCK '+count(1),8.5,count(1)>0?amber:green)
 text(326,12,'GUIDE '+count(2),8.5,s.alert?red:green)
 box(361,5,54,14,s.off?edge:color,false)
 text(388,12,s.off?'OFF':s.lost?'CLEAR':s.alert?'LAUNCH':s.scene?'TRACK':'SEARCH',9,s.off?dim:color)
 caution(cx,80,2,22,s.alert,s.flash,true)
 const reach=y=>Math.sqrt(outer**2-(y-cy)**2)
 for(const side of [-1,1]){
  for(const y of [86,147,208])band(cx+side*206,cx+side*reach(y),y,-side)
  const a=side<0?180:0
  arc(cx,cy,outer,bright,1,a-76,a+76)
 }
 function field(side,y,key,value,col=green){
  const x=cx+side*201,align=side<0?'left':'right'
  text(x,y,key,9.5,dim,align);line(x,y+6,cx+side*(reach(y+6)+5),y+6,edge)
  text(x,y+17,value,13,col,align,60)
 }
 field(-1,43,'PRIMARY',s.live?s.id:'--',color)
 field(-1,99,'SIGNAL',s.live&&!s.limited?s.strength(s.t)+'%':'--')
 if(study?.turns.length)drawTurns(panel,s,study.turns)
 else field(-1,165,'REL BRG',s.live?bearing(s.a):'--')
 field(1,43,'DECOY','RDY');field(1,103,'MODE','MAN');field(1,165,'CM SEL','FLARE')
 if(s.live&&!s.limited){
  if(mode===0||study?.priority)for(let i=0;i<29;i++){
   const y=j=>139-(s.strength(s.t+(j-29)*.14)-45)*.34
   line(9+2*i,y(i),11+2*i,y(i+1),color,1.15)
  }
  else for(let j=0;j<10;j++)box(9+j*6,130,4,4,j*10<s.strength(s.t)?color:edge)
 }
 text(9,220,'CONTACTS',9.5,dim,'left');line(9,226,86,226,edge)
 selectedSide(g,cx,cy,outer,213,230,413)
 for(let i=0;i<4;i++){
  const y=236+14.8*i
  text(9,y,['AIR','SAM','OTH','MSL'][i],11,green,'left')
  const totals=study?study.totals:s.live?[s.contacts.length>1?2:1,+(s.contacts.length>1),s.contacts.length>1?2:0,s.missiles.length]:[0,0,0,0]
  text(51,y,s.off?'--':s.limited&&i<3?(i===2?s.contacts.length:0):totals[i],11,i===3&&s.alert?red:dim)
  text(346,222+i*18,cmNames[i],10.5,i?dim:dark,'left')
  text(411,222+i*18,[s.cm,'82%','24','2'][i],10.5,i?dim:dark,'right')
 }
 g.save();g.translate(cx,cy)
 arc(0,0,r,green,1.4);arc(0,0,r/2,edge)
 for(let i=0;i<12;i++)rotate(g,i*30,()=>{
  if(i===3||i===9){for(const sign of [-1,1])line(7*sign,-r,6*sign,12-r,green,1.4)}
  else line(0,-r,0,-r+(i%3?5:10),dim)
 })
 line(-6,0,6,0,green);line(0,-6,0,6,green)
 if(s.off)text(0,-34,'RWR OFF',15,amber)
 if(s.trail){
  g.save();g.globalAlpha=s.trail*.72;g.setLineDash([3,4])
  line(...point(s.a,56),...point(s.a,122),dim,1.5);g.restore()
  const [x,y]=point(s.a,78);g.save();g.globalAlpha=s.trail;text(x,y,'LAST',10,dim);g.restore()
 }
 if(study){
  if(s.live)text(-201,-82,['SEARCH','LOCK','GUIDE'][s.contacts[0].state],10,color,'left')
  for(const q of study.marks){
   if(q.state||q.leader)line(...point(q.a,q.r),...point(q.a,r-1),ink[q.state],1.25)
   if(q.leader){
    const [u,v]=point(q.a,q.r),dx=u-q.x,dy=v-q.y
    const stop=(q.state?14:10)/Math.hypot(dx,dy)
    line(u,v,q.x+dx*stop,q.y+dy*stop,ink[q.state],1)
   }
  }
  for(const q of s.missiles)line(...point(q.a,q.r+11),...point(q.a,r-1),red,1.6)
 }
 for(const q of study?study.marks:s.contacts){
  const col=ink[q.state]
  if(mode===1&&q.state)arc(0,0,r-4,col,4,q.a-101,q.a-79)
  if(q.state&&!study)line(...point(q.a,q.r+15),...point(q.a,r-1),col,1.6)
  const [x,y]=study?[q.x,q.y]:point(q.a,q.r)
  g.save();g.translate(x,y)
  if(q.primary&&(mode===0||study?.priority))path('M-20 -9V-19H-10M10 -19H20V-9M20 9V19H10M-10 19H-20V9',col,null,1.6)
  if(q.state===2&&!s.blink)g.globalAlpha=.42
  if(q.state)path('M0 -15L18 0L0 15L-18 0Z',col,null,1.6)
  text(0,0,q.id,q.id.length>2?11:14,col);g.restore()
 }
 for(const q of s.missiles){
  rotate(g,q.a,()=>{
   if(mode!==0)arc(0,0,r-4,red,4,-98,-82)
   if(!study)line(0,-q.r-11,0,-r+1,red,1.8)
   if(!s.limited){
    g.translate(0,-q.r+(q.closing?16:-16));if(!q.closing)g.rotate(Math.PI)
    path('M-5 -3L0 2L5 -3',red,null,1.8)
   }
  })
  const [x,y]=point(q.a,q.r);arc(x,y,10.5,red,1.8);text(x,y,'M',13,red)
 }
 // Keep beam cues steady and above all flashing symbols and sector arcs.
 if(mode===2)for(const pair of s.beams)for(const angle of pair)rotate(g,angle,()=>{
  path('M0 -124L5 -117L0 -110L-5 -117Z',green,null,1.8)
  line(0,-107,0,-98,green,1.4)
 })
 if(study?.turns.length>1)study.turns.forEach((angle,i)=>{
  for(const a of [angle,angle+180])text(...point(a,91),String(i+1),10,green)
 })
 g.restore()
}
// Illustrative line silhouettes for the simulated FS-12 loadout.
const weapons=[
 {name:'AAM-29 SCYTHE',qty:2,sprite:'weaponIcon_AAM2',
  icon:'M-43 0L-30 -3.5H-3L11 -11H16L12 -3.5H31L39 -10H42L40 -3.5V3.5L42 10H39L31 3.5H12L16 11H11L-3 3.5H-30Z M-24 -3.5V3.5M-17 -3.5V3.5M-3 0H14M31 0H40'},
 {name:'IRM-S2',qty:4,sprite:'weaponIcon_AAM3',
  icon:'M-36 0L-30 -3H-18L-12 -9H-9L-11 -3H25L32 -10H35V10H32L25 3H-11L-9 9H-12L-18 3H-30Z M-27 -3V3M-18 0H-10M25 0H35'},
 {name:'20 MM ROTARY CANNON',qty:750,sprite:'weaponIcon_gatlingGun',
  icon:'M-39 -5H8V5H-39Z M-39 0H8M-34 -6V6M-25 -6V6M0 -6V6M8 -8H28V8H8Z M28 -5H37V5H28M13 -5V5M18 -5V5M23 -5V5'},
 {name:'MRM-S4 BROADSWORD',qty:2,sprite:'Aryx_LRIRM1_Icon',
  icon:'M-44 0L-32 -4H-9L14 -10H18L13 -4H31L41 -11V11L31 4H13L18 10H14L-9 4H-32Z M-26 -4V4M-7 0H13M32 0H41'},
 {name:'IRM-S5 GLADIUS',qty:4,sprite:'Aryx_SRIRM1_Icon',
  icon:'M-35 0L-29 -3H-14L-9 -8H-6L-7 -3H21L30 -10H34L32 -3V3L34 10H30L21 3H-7L-6 8H-9L-14 3H-29Z M-25 -3V3M21 0H32'}
]
// Optional local artwork stays in this tab. The game already resolves the
// station's WeaponInfo.weaponIcon, including content registered by mods.
function iconStatus(){
 const w=weapons[$('weapon').selectedIndex]
 $('iconSource').textContent=(w.image?'Loaded: ':'Expected: ')+w.sprite+'.png'
}
$('icons').onchange=async e=>{
 for(const file of e.target.files){
  const key=file.name.replace(/\.(png|webp)$/i,'').toLowerCase()
  const weapon=weapons.find(w=>w.sprite.toLowerCase()===key)
  if(!weapon)continue
  const img=await createImageBitmap(file).catch(()=>null)
  if(!img)continue
  const tile=document.createElement('canvas'),ctx=tile.getContext('2d')
  const k=Math.min(344/img.width,100/img.height)
  tile.width=Math.max(1,Math.round(img.width*k));tile.height=Math.max(1,Math.round(img.height*k))
  ctx.drawImage(img,0,0,tile.width,tile.height);img.close()
  ctx.globalCompositeOperation='source-in';ctx.fillStyle=lime;ctx.fillRect(0,0,tile.width,tile.height)
  weapon.image=tile
 }
 iconStatus();render()
}
function helmet(s,mode){
 const {g,line,arc,box,text,path}=hud
 const bg=g.createLinearGradient(0,0,0,720)
 bg.addColorStop(0,'#102941');bg.addColorStop(1,'#335777')
 g.fillStyle=bg;g.fillRect(0,0,1280,720)
 if(sky.naturalWidth){
  g.save();g.globalAlpha=.72;g.drawImage(sky,25,90,992,558,0,0,1280,720);g.restore()
 }
 g.save();g.translate(640,360)
 const write=(x,y,v,size=16,col=lime,align='center')=>text(x,y,v,size,col,align)
 const stroke=(x,y,u,v,col=lime,t=1.6)=>line(x,y,u,v,col,t)
 path('M-24 0H-10L0 6L10 0H24',lime,null,1.7);arc(0,0,3,lime,1.5)
 write(0,-301,bearing(s.heading),19)
 for(let i=-6;i<=6;i++)stroke(i*18,-285,i*18,-285+(i%3?5:10))
 path('M-5 -268L0 -275L5 -268',lime,lime)
 const side=295
 write(-side,-42,s.metric?'634 KM/H':'342 KT',18,lime,'right')
 write(side,-42,s.metric?'+19 M/S':'+3740 FPM',18,lime,'left')
 write(side,-16,s.height(812),18,lime,'left')
 write(-side,-16,'α   1.4°',16,lime,'right');write(-side,8,'M   0.52',16,lime,'right')
 write(-side,32,'G   1.1',16,lime,'right')
 // Native flight block, independent of receiver identification and selection.
 write(side,8,'ID   HIGH',16,lime,'left')
 write(side,32,'RCS   0.13',16,lime,'left')
 for(const sign of [-1,1])stroke(sign*290,59,sign*393,59,lime,1.2)
 const low=s.cm<=8,cmInk=s.cm<=3?red:low?gold:lime
 g.save();g.translate(-342,98)
 path('M0 -16L-6 2L-17 10M0 -16L6 2L17 10M0 -9V13M-10 13L-7 17M10 13L7 17',cmInk,null,1.8)
 write(0,35,'FLARE  '+s.cm,17,cmInk)
 if(low)write(0,57,s.cm?'LOW':'EMPTY',15,cmInk)
 g.restore()
 const weapon=weapons[$('weapon').selectedIndex]
 g.save();g.translate(342,98);g.lineJoin='round'
 if(weapon.image){
  const img=weapon.image
  g.drawImage(img,-img.width/8,-img.height/8,img.width/4,img.height/4)
 }else path(weapon.icon,lime,null,1.65)
 write(0,35,weapon.name,16)
 write(0,57,'× '+weapon.qty,17)
 g.restore()
 for(const q of s.contacts){
  const col=[lime,gold,red][q.state],r=192.5
  rotate(g,q.a,()=>{
   if(!q.primary&&q.state===1)g.setLineDash([6,4])
   stroke(0,-171,0,-171+[20,43,60][q.state],col,1.7);g.setLineDash([])
   if(q.state===2&&!s.blink)g.globalAlpha=.38
   const y=-r-(q.id.length>2?17:13)
   for(const sign of [-1,1]){
    stroke(sign*9,y,0,y-5,col,1.4);stroke(sign*9,y,sign*9,y-4,col,1.4)
    if(q.state)stroke(sign*9,y-4,0,y-9,col,1.4)
   }
   g.translate(0,-r);g.rotate(-q.a*rad);write(0,0,q.id,16,col)
  })
 }
 s.missiles.forEach((q,i)=>rotate(g,q.a,()=>{
  // Leave room for the second cue's upright M on a shared bearing.
  const r=i===1?99:146
  g.translate(0,-r)
  missileGlyph(g,mode)
  g.translate(0,-22);g.rotate(-q.a*rad)
  write(0,0,'M',18,red)
 }))
 if(s.off)write(0,80,'RWR OFF',17,gold)
 if(s.alert)write(0,68,'MISSILE  × '+s.missiles.length,19*.8,red)
 g.restore()
}
function render(){
 const s=sample()
 s.beams=beamPairs(s)
 $('hdg').value=bearing(s.heading)
 if(analysisView)return drawAnalysis(s)
 $('beam').hidden=selected[0]!==2
 $('beam').textContent=s.beams.length?
  s.beams.map((pair,i)=>(s.alert?'MSL AXIS '+(i+1):'LOCK')+'  ·  '+pair.map(a=>bearing(s.heading+a)).sort().join(' / ')).join('     |     '):
  'No live bearing for a beam cue'
 $('brg').value=s.live?bearing(s.heading+s.a):'--';$('qty').value=s.cm
 if(expanded!==1)rwr(s,selected[0])
 if(expanded!==0)helmet(s,selected[1])
 $('status').textContent=s.off?'Receiver unavailable · no threat cues':s.lost?(s.trail?'Last bearing only · '+(3*s.trail).toFixed(1)+' s':'History cleared'):s.alert?
  `${s.missiles.length} incoming · ${s.limited?'motion unknown':s.missiles[0].closing?'first missile closing':'first missile opening'}`:
  s.scene===1?'Radar lock · no launch detected':'Search only · no lock'
}
function tick(now){
 if(!playing)return
 if(now-last>=50){elapsed+=Math.min(.2,(now-last)/1000);last=now;render()}
 frame=requestAnimationFrame(tick)
}
function play(on){
 playing=on;cancelAnimationFrame(frame)
 $('run').setAttribute('aria-pressed',String(on));$('run').textContent=on?'Ⅱ Pause':'▶ Play'
 if(on){last=performance.now();frame=requestAnimationFrame(tick)}
}
function scenario(){elapsed=0;render()}
$('scene').oninput=scenario
$('cycle').onclick=()=>{$('scene').selectedIndex=($('scene').selectedIndex+1)%6;scenario()}
$('run').onclick=()=>play(!playing)
for(const id of ['units','weapon','bearing','heading','cm','busy','limited'])$(id).oninput=render
$('reset').onclick=()=>{
 play(false);elapsed=0
 for(const el of document.querySelectorAll('input')){if(el.type==='checkbox')el.checked=el.defaultChecked;else el.value=el.defaultValue}
 $('scene').selectedIndex=2;$('units').selectedIndex=$('weapon').selectedIndex=0;iconStatus();choose(0,2);choose(1,2);focusView(-1)
}
document.onkeydown=e=>{if(e.key==='Escape')focusView(-1)}
$('weapon').oninput=()=>{iconStatus();render()}
iconStatus()
if(analysisView)setupAnalysis()
sky.onload=render;sky.src='photos/HMD-warning.jpg'
document.fonts.load('14px Chakra').then(render)
render()
