// Separate glass areas so the existing bezels, knobs and status lights stay uncovered.
// Each engine entry: face type, label, thrust (kN), RPM (%), projected corners.
const instruments={
 'CI-22':[
  ['prop',99.2,0,56.2,[837,686,931,686,931,824,837,824]]],
 'KR-67':[
  ['pair','L',0,2,[1151,737,1267,737,1266,852,1150,852]],
  ['pair','R',0,2,[1270,737,1386,736,1385,851,1269,852]]],
 'EW-25':[
  ['wide','L',3.8,32,[970,481,1121,465,1134,573,987,593]],
  ['wide','R',3.8,32,[1291,446,1420,432,1431,534,1300,553]],
  ['nozzle',35,45,0,[1135,199,1236,193,1242,266,1143,272]]],
 'SFB-81':[
  ['triple','L',0,0,[1306,422,1346,421,1349,578,1309,582]],
  ['triple','R',0,0,[1346,421,1384,420,1386,575,1349,578]],
  ['power',74.7,.49,1,[432,625,546,618,563,802,450,814]]],
 'C-75':[
  ['power',226.6,.42,1.2,[1027,535,1092,532,1099,672,1034,679]],
  ['land','1',15.6,33,[1100,532,1209,527,1213,589,1104,596]],
  ['land','2',15.6,33,[1104,603,1214,596,1218,660,1108,668]],
  ['land','3',15.6,33,[1217,527,1321,521,1325,583,1221,589]],
  ['land','4',15.6,33,[1222,595,1326,589,1330,652,1225,660]],
  ['power',226.6,.42,1.2,[1332,520,1389,517,1398,651,1339,655]]],
 'AB-4':[
  ['stack','1',3.4,33,[1095,451,1160,447,1160,615,1097,620]],
  ['stack','2',3.4,33,[1167,447,1231,443,1229,608,1167,614]],
  ['stack','3',3.4,33,[1237,443,1300,440,1296,602,1235,608]],
  ['stack','4',3.4,33,[1306,440,1364,437,1359,596,1302,602]],
  ['power',54,.57,1.2,[1099,639,1181,631,1186,778,1101,786]]]
}
function dial(p,x,y,r,label,reading,level){
 const {arc,line,text,path}=p
 const start=137,sweep=266,end=start+sweep*Math.min(1,level)
 const angle=d=>d*Math.PI/180
 function tick(d,a,b,c,width){
  const u=Math.cos(angle(d)),v=Math.sin(angle(d))
  line(x+u*a*r,y+v*a*r,x+u*b*r,y+v*b*r,c,r*width)
 }
 arc(x,y,r,edge,r*.045,start,start+sweep)
 arc(x,y,r*.79,'#123d2e',r*.11,start,start+sweep)
 if(level>0)arc(x,y,r*.79,green,r*.11,start,end)
 for(let i=0;i<=20;i++)tick(start+sweep*i/20,i%5?.91:.86,1,i%5?dim:green,i%5?.023:.044)
 tick(end,.69,1.04,'#dcffe5',.065)
 text(x,y-r*.04,reading,r*.49,green,'center',r*1.38)
 text(x,y+r*.48,label,r*.263,dim,'center',r*1.32)
 path(`M${x-r*.21} ${y+r*.83}h${r*.42}`,edge,null,r*.034)
}
function propeller(rpm,aoa,kw){
 const p=pen(150,220),{canvas,text,line,band}=p
 text(75,14,'PROP',17);band(5,145,28)
 dial(p,75,92,55,'RPM',rpm.toFixed(1)+'%',rpm/100)
 band(5,145,149)
 text(10,167,'AOA',15,dim,'left');text(140,167,aoa.toFixed(1)+'°',19,green,'right')
 line(10,183,140,183)
 text(10,200,'PWR',15,dim,'left');text(140,200,kw.toFixed(1)+' kW',17,green,'right')
 return canvas
}
function nozzle(actual,command){
 const {canvas,g,line,arc,path,text,band}=pen(210,150)
 text(12,16,'NOZZLE',17,green,'left');text(198,16,actual+'°',22,green,'right')
 band(6,204,31)
 const rad=d=>d*Math.PI/180
 arc(98,56,77,edge,2,0,120)
 if(actual)arc(98,56,68,bright,5,0,actual)
 g.save();g.translate(98,56)
 for(let d=0;d<=120;d+=5){
  g.save();g.rotate(rad(d));line(d%15?72:68,0,77,0,d%15?dim:green,d%15?1:2);g.restore()
 }
 g.save();g.rotate(rad(command));path('M79 0L91 -6V6Z',amber,amber);g.restore()
 g.rotate(rad(actual))
 path('M-16 -12H24L39 -8V8L24 12H-16Q-29 0 -16 -12Z',green,'#0b281d',2)
 path('M21 -11V11M26 -6L38 -5M26 0H38M26 6L38 5',bright)
 arc(-8,0,5,green,2)
 line(40,0,72,0,green,2);path('M63 -4L74 0L63 4Z',green,green)
 g.restore()
 text(12,53,'CMD',14,dim,'left');text(12,72,command+'°',18,amber,'left')
 return canvas
}
function engine(a,[kind,id,thrust,rpm]){
 if(kind==='prop')return propeller(id,thrust,rpm)
 if(kind==='nozzle')return nozzle(id,thrust)
 const tall=kind==='stack'||kind==='triple'
 const [w,h]={wide:[256,194],pair:[220,220],stack:[100,262],triple:[100,396],land:[266,154],power:[144,288]}[kind]
 const p=pen(w,h),{canvas,box,line,text,band}=p
 if(kind==='power'){
  const fuel=a.fuel,heat=rpm
  for(const [x,name,v] of [[37,'FUEL',fuel],[107,'THR',0]]){
   text(x,15,name,14,dim)
   for(let j=0;j<20;j++)box(x-13,108-j*4.3,26,3.2,j<v/5?(fuel<=20?amber:green):'#15382b')
   text(x,126,v+'%',16)
  }
  band(5,w-5,142)
  dial(p,72,187,39,'HEAT',heat.toFixed(1),heat/2)
  line(8,229,w-8,229)
  text(10,245,'MASS',13,dim,'left');text(w-10,245,id.toFixed(1)+' t',15,green,'right')
  text(10,269,'TWR',13,dim,'left');text(w-10,269,thrust.toFixed(2),15,green,'right')
  return canvas
 }
 const label='ENG '+id
 const name=id==='L'?'LEFT':id==='R'?'RIGHT':id
 if(tall){
  text(w/2,15,label,17)
  box(11,28,78,17,'#103824');text(w/2,36,'NOMINAL',13,green)
  band(5,w-5,53)
  const step=(h-53)/(kind==='triple'?3:2)
  dial(p,50,53+step*.5,43,'KN',thrust.toFixed(1),thrust/100)
  line(9,53+step,91,53+step)
  dial(p,50,53+step*1.5,43,'RPM',rpm+'%',rpm/100)
  if(kind==='triple'){
   line(9,53+step*2,91,53+step*2)
   dial(p,50,53+step*2.5,43,'THR','0%',0)
  }
 }else{
  const top=kind==='land'?34:kind==='wide'?46:65
  if(kind==='pair'){
   text(w/2,17,'ENGINE '+name,18)
   box(65,32,90,20,'#103824');text(w/2,42,'NOMINAL',15)
  }else{
   text(12,top/2,'ENGINE '+name,17,green,'left')
   box(w-99,top/2-10,86,20,'#103824');text(w-56,top/2,'NOMINAL',15)
  }
  band(5,w-5,top)
  const r=Math.min(w*.215,(h-top)*.422),y=(top+h)/2
  line(w/2,top+12,w/2,h-12)
  const left=kind==='land'?.75:.25
  dial(p,w*left,y,r,'KN',thrust.toFixed(1),thrust/100)
  dial(p,w*(1-left),y,r,'RPM',rpm+'%',rpm/100)
 }
 return canvas
}
function engineDetail(a,faces){
 if(a.id==='CI-22')return faces[0]
 const [w,h]=a.id==='EW-25'?[734,194]:a.id==='C-75'?[814,314]:a.id==='SFB-81'?[420,396]:a.id==='AB-4'?[560,288]:
  [faces[0].width*2/3+6,faces[0].height/3]
 const {canvas,g}=pen(w,h)
 g.clearRect(0,0,w,h)
 const positions={
  'EW-25':[[0,0],[478,0],[262,22]],
  'C-75':[[0,0,135,314],[141,0],[141,160],[413,0],[413,160],[685,0,129,314]],
  'SFB-81':[[0,0],[106,0],[216,0,204,396]],
  'AB-4':[[0,13],[104,13],[208,13],[312,13],[416,0]]
 }
 faces.forEach((c,i)=>{
  const [x,y,b=c.width/3,d=c.height/3]=positions[a.id]?.[i]||[i*(c.width/3+6),0]
  g.drawImage(c,x,y,b,d)
 })
 return canvas
}
