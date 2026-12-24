// Design study only. All readings here are illustrative.
const $=id=>document.getElementById(id)
const profiles={
 'UH-90':{height:490,cm:[64,66,20,'--'],glass:[[298,73,527,59,540,365,320,390],[529,59,739,46,745,342,542,365]]},
 'SAH-46':{height:340,cm:[72,33,22,'--'],glass:[[280,41,583,40,584,328,293,330],[585,40,886,39,877,326,587,328]]},
 'VL-49':{height:226,cm:[144,66,20,'--'],glass:[[69,207,540,146,578,426,134,533],[1028,82,1258,53,1267,260,1044,313]]}
}
const params=new URLSearchParams(location.search)
if(params.has('export'))document.body.className='export'
$('model').value=params.get('id')||'UH-90'
$('view').value=params.get('view')||'Displays'
face='Chakra'
const photos={}
function load(id){
 const img=photos[id]=new Image()
 img.src=`photos/${id}.jpg`
 return img.decode()
}
function panel(id,rwr,cruise,alert){
 const {height:h,cm}=profiles[id],tall=id==='UH-90',wide=id==='VL-49'
 const w=340,x=170,y=wide?111:149,r=wide?71:97,o=r+7
 const {canvas,g,line,arc,text,band,box,path}=pen(w,h)
 const red='#ff5246',cyan='#79efff'
 const speed=cruise?'092':'003',agl=cruise?'620':'042',vs=cruise?'+340':'−065'
 function tag(l,v,width,s,c=green){
  box(l,v-8,width,16,c,false);text(l+width/2,v,s,11,c)
 }
 tag(6,13,43,rwr?'RWR':'TSD')
 text(90,13,rwr?'TRK 1':'HDG 012°',11)
 text(249,13,rwr?'SRC 3':'GS '+speed,11)
 if(rwr)tag(285,13,49,alert?'GUIDE':'TRACK',alert?red:amber)
 else{tag(286,13,21,'−');tag(313,13,21,'+')}
 if(alert){box(123,4,94,18,red);text(x,13,'MISSILE',14,dark)}
 else text(x,13,cruise?'CRUISE':'HOVER',11,dim)
 band(4,336,27)
 if(rwr){
  arc(x,y,r,green,1.3);arc(x,y,r*.52,edge)
  for(let i=0;i<12;i++){
   g.save();g.translate(x,y);g.rotate(i*Math.PI/6)
   if(i%6===3)for(const j of [-7,7])line(j,-r,j*.86,12-r,green,1.6)
   else line(0,-r,0,(i%3?5:9)-r,dim)
   g.restore()
  }
  line(x-5,y,x+5,y,green);line(x,y-5,x,y+5,green)
  text(x-.57*r,y-.25*r,'A',15);text(x+.54*r,y+.48*r,'U',14,dim)
  const u=x+r*.32,v=y-r*.6,c=alert?red:amber
  line(u,v,u+.13*r,v-.25*r,c)
  path(`M${u} ${v-11}l10 11 -10 11 -10 -11Z`,c,dark)
  text(u,v,'S',13,c)
 }else{
  g.save();g.beginPath();g.arc(x,y,r,0,2*Math.PI);g.clip()
  g.drawImage(photos['UH-90'],321,128,201,194,x-r,y-r,2*r,2*r);g.restore()
  arc(x,y,r,edge)
 }
 function drift(u,v,size){
  arc(u,v,size,edge);arc(u,v,size*.5,edge)
  for(const s of [-1,1]){
   line(u+s*4,v,u+s*size,v,dim,.7);line(u,v+s*4,u,v+s*size,dim,.7)
  }
  const a=u+size*.4,b=v-size*.5
  line(u,v,a,b,cyan,2);arc(a,b,3,cyan,2)
 }
 const fields=rwr?[[['PRIMARY','SAM'],['STATE',alert?'GUIDE':'LOCK'],['SIGNAL','72%']],
  [['REL BRG','028°'],['MODE','MAN'],['CM SEL','FLARE']]]:
  [[tall?['IAS KT',cruise?'094':'006']:['AGL FT',agl],tall?['ROTOR','98%']:['VS FPM',vs],['COLL','62%']],
   [['RANGE','10 KM'],['FUEL',wide?'45%':'50%'],tall?['ALT FT',cruise?'724':'146']:cruise?['IAS KT','094']:['DRIFT','']]]
 for(const side of [-1,1]){
  const right=side>0,l=right?332:8,align=right?'right':'left'
  const edgeAt=(v,p=0)=>x+side*Math.sqrt((o+p)**2-(v-y)**2)
  const step=o*.54
  for(const i of [-1.5,-.5,.5,1.5]){
   const v=y+step*i
   band(right?336:4,edgeAt(v),v,-side)
  }
  arc(x,y,o,bright,1.1,right?-74:106,right?74:254)
  fields[+right].forEach(([title,value],i)=>{
   const v=y+(i-1)*step
   const ink=rwr&&!right?(alert?red:amber):green
   if(!value){drift(312,v,wide?16:21);return}
   text(l,v-10,title,10,dim,align)
   line(l,v-3,edgeAt(v-3,5),v-3)
   text(l,v+9,value,wide?15:17,ink,align)
  })
 }
 const bottom=wide?194:264
 band(4,336,bottom)
 function row(v,items,active=false){
  const width=328/items.length
  items.forEach((s,i)=>{
   if(active&&!i)box(6,v-9,width,18,green)
   text(6+width*(i+.5),v,s,12,active&&!i?dark:green,'center',width-5)
  })
 }
 const counters=cmNames.map((n,i)=>n+' '+cm[i]+(i===1?'%':''))
 if(wide){row(210,rwr?counters:['MASS 33.2 T','TILT 90°','CARGO --'],rwr);return canvas}
 row(283,rwr?['AIR 1','SAM 1','OTH 1','MSL '+Number(alert)]:tall?['MASS 9.2 T','FWD AGM-48','AFT EMPTY']:['GUN 30 MM','750 RD','BAY CLOSED'])
 line(6,299,334,299)
 row(317,rwr?(tall?['HDG 012°','AGL '+agl,'VS '+vs]:counters):['BASE 12 KM',cruise?'ETE 04:14':'ETE --:--','END 24:36'],rwr&&!tall)
 if(!rwr)for(let i=0;i<20;i++)box(6+i*16.5,331,14,4,i<10?green:edge)
 if(!tall)return canvas
 band(4,336,343)
 if(rwr){
  text(x,364,'COUNTERMEASURES',12,dim)
  cmNames.forEach((n,i)=>{
   const u=46+i*83
   if(!i)box(u-37,381,74,89,bright,false)
   text(u,399,n,12,i?dim:green);text(u,427,cm[i]+(i===1?'%':''),22)
   if(i===1)for(let j=0;j<8;j++)box(u-30+j*8,451,6,6,j<5?green:edge)
   else text(u,454,!i?'SELECTED':i===3?'N/A':'RDY',10,i?dim:green)
  })
 }else{
  text(x,359,cruise?'GROUND TRACK':'DRIFT  /  5 KT',11,dim)
  if(cruise){arc(x,418,45,edge);path('M170 378L180 432L170 425L160 432Z',green,green);text(x,447,'012°')}
  else drift(x,418,45)
  for(const [u,title,value] of [[55,'AGL FT',agl],[285,'VS FPM',vs]]){
   text(u,390,title,12,dim);line(u-42,402,u+42,402);text(u,425,value,25)
  }
  text(x,477,cruise?'GS 092 KT':'FWD 2.5 KT    /    R 2.0 KT',11,cyan)
 }
 return canvas
}
function render(){
 const id=$('model').value,view=$('view').value,img=photos[id],stage=$('stage')
 const panels=[false,true].map(r=>panel(id,r,$('cruise').ariaPressed==='true',$('alert').ariaPressed==='true'))
 stage.replaceChildren();stage.style.aspectRatio=''
 if(view==='Displays')stage.append(...panels)
 else{
  stage.style.aspectRatio=img.width+'/'+img.height
  const photo=document.createElement('div')
  photo.id='photo';photo.append(img);stage.append(photo)
  const scale=stage.clientWidth/img.width
  photo.dataset.scale=scale;photo.style.transform=`scale(${scale})`
  if(view==='Cockpit')profiles[id].glass.forEach((corners,i)=>place(panels[id==='VL-49'?0:i],corners))
 }
 $('note').textContent='Illustrative readings · '+(id==='VL-49'?'Optional study. Mirrored TSD, original center page. RWR shown as an alternate page in Displays.':'Cyan vector: ground drift relative to the nose. Each ring represents 2.5 kt.')
}
Promise.all([...Object.keys(profiles).map(load),document.fonts.load('14px Chakra')]).then(()=>{
 for(const b of document.querySelectorAll('button'))b.onclick=()=>{b.ariaPressed=String(b.ariaPressed!=='true');render()}
 $('model').onchange=$('view').onchange=window.onresize=render
 render()
})
