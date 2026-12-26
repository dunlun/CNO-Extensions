// Simulated receiver data only. Keep the 0.7/0.8 comparison independent.
const analysisView=location.hash==='#analysis'
const concepts=[
 ['Primary threat','Brackets identify the highest-priority emitter. The graph shows four seconds of received signal strength.'],
 ['Close emitters','Keep the actual bearing. Separate overlapping symbols along the same ray first, then use a thin leader.'],
 ['Beam turns','Show the shortest turn to a perpendicular heading for each distinct missile axis, or the primary lock before launch.'],
 ['Combined','Primary brackets, signal history, separated emitters and beam turns together.']
]
const studies=[]
let enlarged=-1
function enlarge(i){
 enlarged=i
 $('views').classList.toggle('focus',i>=0)
 studies.forEach(({card},j)=>card.hidden=i>=0&&i!==j)
 $('compare').hidden=i<0
 render()
}
function setupAnalysis(){
 document.title='CNO Extensions · 0.11.0 Advanced RWR'
 document.querySelector('h1').textContent='0.11.0 · Advanced RWR'
 document.querySelector('main').style.maxWidth='1420px'
 for(const id of ['units','weapon','icons'])$(id).parentElement.hidden=true
 document.querySelector('main > p').hidden=true
 $('views').hidden=false
 views.forEach(v=>v.hidden=true)
 const style=document.createElement('style')
 style.textContent=`#views:not(.focus){grid-template-columns:repeat(2,minmax(0,1fr));gap:12px}
 #views .row{padding:7px 12px}#views h2{font-size:16px}
 #views .row span{color:#a7c7bb;font:14px Chakra,sans-serif}
 #views p{margin:7px 12px 10px}#views article{cursor:zoom-in}
 #views.focus article{cursor:zoom-out}#views canvas{cursor:inherit}
 #guide{margin:10px 0;color:#9eb8c3}#guide strong{color:#83ebc7}
 @media(max-width:820px){#views:not(.focus){grid-template-columns:1fr}}`
 document.head.append(style)
 $('run').insertAdjacentHTML('beforebegin','<button id="compare" hidden>← Compare</button>')
 $('compare').onclick=()=>enlarge(-1)
 $('scene').add(new Option('Launch without bearing'))
 $('scene').selectedIndex=3
 $('cycle').onclick=()=>{$('scene').selectedIndex=($('scene').selectedIndex+1)%$('scene').length;scenario()}
 $('busy').parentElement.insertAdjacentHTML('beforebegin',`<label>Emitter spacing <input id="spread" type="range" min="0" max="55" value="6"><output id="gap"></output></label>`)
 $('spread').oninput=render
 $('views').insertAdjacentHTML('beforebegin','<p id="guide"></p>')
 document.querySelector('footer span:last-child').textContent='Simulated readings · Click a scope to enlarge · A–D / Esc'
 concepts.forEach(([title,note],i)=>{
  const card=document.createElement('article'),panel=pen(420,296)
  card.innerHTML=`<div class="row"><h2><b>${'ABCD'[i]}</b>${title}</h2><span></span></div><p>${note}</p>`
  card.querySelector('p').before(panel.canvas)
  card.onclick=()=>enlarge(enlarged===i?-1:i)
  $('views').append(card)
  studies.push({card,panel})
 })
 $('reset').onclick=()=>{
  play(false);elapsed=0
  for(const id of ['spread','heading','bearing','cm'])$(id).value=$(id).defaultValue
  $('busy').checked=true;$('limited').checked=false;$('scene').selectedIndex=3
  enlarge(-1)
 }
 document.onkeydown=e=>{
  if(e.key==='Escape')enlarge(-1)
  if(!e.altKey&&!e.ctrlKey&&!e.metaKey&&e.target.tagName!=='SELECT'&&/^[a-d]$/i.test(e.key))enlarge(e.key.toUpperCase().charCodeAt(0)-65)
 }
}
function turnFor(pair){
 const angles=pair.map(a=>((a+540)%360)-180)
 return Math.abs(angles[0])<=Math.abs(angles[1])?angles[0]:angles[1]
}
function drawTurns(p,s,turns){
 p.text(9,156,'REL '+bearing(s.a),10,dim,'left')
 p.line(9,163,69,163,edge)
 p.text(9,171,'BEAM TURN',9.5,dim,'left')
 turns.forEach((angle,i)=>{
  const d=Math.round(Math.abs(angle))
  const value=d===0?'ON AXIS':(angle<0?'L ':'R ')+d+'°'
  p.text(9,184+14*i,(turns.length>1?`${i+1}  `:'')+value,12,green,'left')
 })
}
function arrangeEmitters(s,separate,priority=false){
 const used=s.missiles.map(q=>point(q.a,q.r)),marks=[]
 for(const pair of s.beams)for(const a of pair)used.push(point(a,105))
 // Priority order is independent of the order in which the symbols fit.
 for(const q of [...s.contacts].sort((a,b)=>b.state-a.state||Number(b.primary)-Number(a.primary))){
  function place(radius,offset){
   const [x,y]=point(q.a+offset,radius)
   if(used.some(([u,v])=>(x-u)**2+(y-v)**2<(q.primary&&priority?42:35)**2))return false
   used.push([x,y]);marks.push({...q,x,y,r:radius,leader:offset!==0})
   return true
  }
  if(place(q.r,0)||!(separate||q.primary&&priority))continue
  let placed=false
  for(const radius of [46,99,36,86])if(place(radius,0)){placed=true;break}
  if(placed)continue
  search:for(const angle of [-25,25,-40,40,-55,55])
   for(const radius of [77,96,55])if(place(radius,angle))break search
 }
 return marks
}
function drawAnalysis(s){
 const gap=+$('spread').value
 $('gap').value=gap+'°';$('qty').value=s.cm
 $('spread').disabled=!$('busy').checked||!s.live
 $('brg').value=s.live?bearing(s.heading+s.a):'--'
 s.trail=0
 if(s.scene===6){
  s.alert=true;s.beams=[];s.missiles=[]
  s.contacts[0].state=2
 }
 if(s.live&&$('busy').checked){
  for(const [id,delta] of [['SAM',-gap],['12',gap]])
   s.contacts.push({id:s.limited?'U':id,a:s.a+delta,state:s.scene?1:0,r:76})
 }
 const totals=s.live?$('busy').checked?[3,2,2]:[1,0,0]:[0,0,0]
 totals.push(s.scene===6?1:s.missiles.length)
 const turns=s.beams.map(turnFor)
 $('guide').innerHTML=turns.length?s.beams.map((pair,i)=>`<strong>${s.alert?'MSL':'LOCK'} ${i+1}</strong> · ${pair.map(a=>bearing(a+s.heading)).join(' / ')} · nearest ${bearing(s.heading+turns[i])}`).join(' &nbsp; | &nbsp; ')+' &nbsp; · &nbsp; Perpendicular headings only. A successful notch is not guaranteed.':
  s.scene===6?'Launch confirmed · No missile bearing available.':'No live beam reference.'
 $('status').textContent=s.off?'Receiver unavailable':s.lost?'Signal lost · Cues cleared':
  `${s.contacts.length} emitters · ${totals[3]} incoming · Signal strength does not indicate range.`
 studies.forEach(({panel,card},i)=>{
  if(card.hidden)return
  const marks=arrangeEmitters(s,i===1||i===3,i===0||i===3)
  rwr(s,2,panel,{priority:i===0||i===3,marks,totals,turns:i>=2?turns:[]})
  card.querySelector('span').textContent=s.off?'RWR OFF':`${marks.length} / ${s.contacts.length} emitters shown`
 })
}
