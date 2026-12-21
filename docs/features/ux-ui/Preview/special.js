const contracts={"HR":["말 청결 관리",120,6,5,["말 전용 솔","기본 빗자루"],[["몸통",10,"brush",1],["앞다리",5,"brush",1],["갈기",5,"brush",1]],"갈기까지 말끔하군요."],"YD":["마당 청소",130,6,5,["갈퀴","기본 빗자루"],[["낙엽",3,"carry",1],["잡초",4,"pick"],["흙",10,"sweep",2]],"마당에 짐을 내려도 되겠군요."],"GD":["화분 관리",140,7,10,["작은 솔"],[["화분 외벽",6,"wash",1],["마른 잎",3,"pick"],["화분 정렬",2,"place"]],"화분 줄이 가지런하네요."],"PB":["광장 환경 미화",190,9,15,["작은 솔"],[["석재 얼룩",20,"stone",1],["쓰레기",5,"carry"],["화분 정렬",3,"place"]],"광장을 다시 열겠습니다."],"LS":["정형 정원",300,12,25,["잔디 도구","전정가위"],[["잔디",10,"grass",1],["가장자리",4,"grass",1],["울타리",8,"cut",2],["구형 관목",6,"cut",2],["나무 외곽",4,"cut",2],["꽃",4,"place"],["경계석",6,"place"]],"도안대로 정원이 정돈됐군요."],"Free":["자유 조경",240,10,30,["전정가위"],[["구형 관목",6,"cut",1],["꽃",4,"place"],["경계석",6,"place"]],"통로를 살려 두셨군요."],"Square":["자유 조경",240,10,30,["전정가위"],[["사각 울타리",8,"cut",1],["꽃",4,"place"],["경계석",6,"place"]],"통로를 살려 두셨군요."]}
const tipUnits={brush:'단위',sweep:'단위',stone:'단위',wash:'단위',grass:'구획',cut:'구간',place:'개',pick:'개',carry:'개'}
const icons={'말 전용 솔':'HorseBrush','기본 빗자루':'basic','갈퀴':'Rake','작은 솔':'Brush','잔디 도구':'Sickle','전정가위':'Shears','천':'cloth'}
let x
function openX(code,mode='play'){
 screen='extra';modal='';drag=null
 const rows=contracts[code]?.[5]||[]
 x={code,mode,rows,items:contracts[code]?.[4]||[],focus:0,selected:1,progress:rows.map(()=>0),partial:rows.map(()=>false),hold:false,valid:false,angle:0,guide:false,grab:-1,cargo:['기본 빗자루','천',null,'전정가위','말 전용 솔','작은 솔']}
}
function xleft(){return x.rows.filter((r,i)=>x.progress[i]<r[1]).length}
function xaction(k){
 if(k==='openCart'){x.mode='exchange';x.grab=-1}
 else if(k==='homeboard'){screen='board';job=-1}
 else if(k==='goList')openX('list','list')
 else if(k==='goWindow'){job=0;enterField();aim=4}
 else if(k==='goCART')openX('CART','wagon')
 else if(k.startsWith('go'))openX(k.slice(2),'detail')
 else if(k.startsWith('start'))openX(k.slice(5))
 else if(k==='closeCart')x.mode='wagon'
 else if(k==='hide')x.mode='play'
 else if(k.startsWith('slot')){
  const slot=Number(k.slice(4))
  if(x.items[slot]){x.selected=slot+1;x.mode='play'}
 }else if(k.startsWith('cell')){
  const j=Number(k.slice(4)),a=x.grab
  if(a<0||Math.floor(j/3)===Math.floor(a/3))x.grab=j===a||!x.cargo[j]?-1:j
  else{[x.cargo[a],x.cargo[j]]=[x.cargo[j],x.cargo[a]];x.grab=-1}
 }
 draw()
}
function xkey(k){
 drag=null
 if(k==='escape'){
  if(x.mode==='list')return xaction('homeboard')
  if(x.mode==='exchange')return xaction('closeCart')
  if(x.hold){x.hold=false;x.valid=false;draw();return}
  return xaction('goList')
 }
 if(x.mode==='wagon'&&k==='e'){x.mode='exchange';x.grab=-1;draw();return}
 if(x.mode!=='play')return
 if(/^[123]$/.test(k)&&!x.hold)return xaction('slot'+(Number(k)-1))
 const j=x.focus,[name,count,type,need]=x.rows[j]
 if(k==='enter'&&!xleft()&&!x.hold)x.mode='result'
 if(k==='g'&&['place','grass','cut'].includes(type))x.guide=!x.guide
 if(x.hold){
  if(k==='r'&&type==='place')x.angle=(x.angle+15)%360
  if(k==='w'||k==='s')x.valid=k==='w'
  if(k==='e'){
   const free=['Square','Free'].includes(x.code)
   if(x.valid&&(type==='carry'||free||Math.min(x.angle,360-x.angle)<=15)){x.progress[j]++;x.hold=false}
   else if(type==='carry')x.hold=false
  }
 }else if(k==='a'||k==='d'){
  x.focus=(j+(k==='a'?-1:1)+x.rows.length)%x.rows.length
 }else if(k==='e'&&x.progress[j]<count&&(!need||need===x.selected)){
  if(type==='pick')x.progress[j]++
  if(type==='carry'||type==='place'){x.hold=true;x.valid=false;x.angle=0}
 }
 draw()
}
function xpointer(e,down){
 if(x.mode!=='play'||x.hold||e.target.closest('button'))return
 const j=x.focus,[,count,type,need]=x.rows[j]
 if(x.selected!==need||x.progress[j]>=count)return
 if(down){
  if(e.button!==0)return
  if(type==='cut'){x.progress[j]++;draw();return}
  main.setPointerCapture(e.pointerId);drag=[e.clientX,e.clientY];return
 }
 if(!drag||!(e.buttons&1)||Math.hypot(e.clientX-drag[0],e.clientY-drag[1])<main.clientWidth*.024)return
 drag=[e.clientX,e.clientY]
 if(type==='grass'||type==='stone'){
  if(x.partial[j])x.progress[j]++
  x.partial[j]=!x.partial[j]
  if(type==='grass')drag=null
 }else if(['brush','wash','sweep'].includes(type))x.progress[j]++
 draw()
}
function xprompt(){
 const j=x.focus,[name,count,type,need]=x.rows[j]
 if(x.progress[j]===count)return name+' 완료'
 if(need&&need!==x.selected)return need+'    '+x.items[need-1]+' 필요'
 if(x.hold){
  if(type==='carry')return x.valid?'E    수레에 처리하기':'E    수레 밖 · 내려놓기'
  if(!x.valid)return ['Free','Square'].includes(x.code)?'배치 불가 · 통로와 간격 확인':'지정 위치로 이동'
  if(!['Free','Square'].includes(x.code)&&Math.min(x.angle,360-x.angle)>15)return '방향 조정 필요  ·  '+x.angle+'°'
  return 'E    배치하기    /    '+x.angle+'°'
 }
 return {carry:'E    '+name+' 집기',pick:'E    '+name+' 제거',brush:'좌클릭 유지    '+name+' 빗질',wash:'좌클릭 유지    외벽 닦기',sweep:'좌클릭 유지    흙 쓸기',stone:'석재 닦기    '+(x.partial[j]?'두 번째':'첫 번째')+' 통과',grass:name+'    '+(x.partial[j]?'8 → 4':'12 → 8')+' cm    드래그',cut:'좌클릭    '+name+' 다듬기',place:'E    '+name+' 집기'}[type]
}
function drawX(path){
 const part=path.replace('Screens/','Parts/'),m=x.mode,k=x.code,j=x.focus,type=x.rows[j]?.[2]
 const file={list:'special',detail:'xDetail'+k,exchange:'xCart',result:'xResult'+k,play:'xHud'+k,wagon:'xCart'}[m]
 const imagePart=(name,a,b,w,h)=>{img(part+name+'.svg');pos(main.lastChild,a,b,w,h)}
 const zone=(a,b,w,h,key,s)=>{const button=document.createElement('button');button.dataset.action=key;button.setAttribute('aria-label',s);pos(button,a,b,w,h);button.onclick=()=>xaction(key);main.append(button)}
 const center=(a,b,w,s,z=28,c='#fff3d4')=>label(a,b,w,s,z,c,'center')
 const plate=k==='CART'?'wagon':type==='cut'?'prune':type==='place'&&['Free','Square','LS'].includes(k)?'plant':k
 $('#file').href=path+(m==='play'?'xField'+k:file)+'.svg'
 $('#note').textContent='전문 의뢰 시안 · Esc 돌아가기'
 if(m!=='list')img(ref(plate))
 if(['exchange','detail','result'].includes(m)){const shade=document.createElement('div');shade.className='shade';main.append(shade)}
 if(m!=='wagon')img(path+file+'.svg')
 if(m==='play'){
  missionHUD(k,x.rows,x.progress,j,x.hold,x.valid)
  label(84,986,272,x.hold?x.rows[j][0]+' 운반 중':x.selected?x.selected+'    '+x.items[x.selected-1]:'맨손',28)
  if(!x.hold)label(300,986,96,'우클릭',24,'#f5c66d','end')
  center(1460,986,412,xleft()?'필수 작업 '+xleft()+'건 남음':'Enter    정산하기')
  imagePart('SpecialPrompt',680,915,560,72);center(680,951,560,xprompt())
  if(x.guide&&['grass','place','cut'].includes(type)){
   const el=document.createElement('div');pos(el,706,300,508,462)
   el.style.cssText+=';position:absolute;pointer-events:none;border:3px dashed '+(x.hold&&!x.valid?'#ffb5a2':'#fff3d4')+';border-radius:'+(x.rows[j][0].includes('구형')?'50%':'5%')
   main.append(el)
  }
  $('#note').textContent=x.hold?'W 유효 위치 · S 구역 밖 · R 회전 · E 놓기 · Esc 취소':'A / D 대상 전환 · 우클릭 유지 도구 휠 · '+(['place','cut','grass'].includes(type)?'G 도안 · ':'')+'Enter 정산 · Esc 목록'
 }
 if(m==='wagon'){
  imagePart('SpecialPrompt',680,915,560,72);center(680,951,560,'E    마차 장비 교환')
  zone(680,915,560,72,'openCart','마차 장비 교환')
 }
 if(m==='exchange')x.cargo.forEach((name,i)=>center(560+i%3*324,442+Math.floor(i/3)*152,298,(x.grab===i?'◆  ':'')+(name||'빈 칸'),28,x.grab===i?'#f5c66d':'#fff3d4'))
 if(m!=='wagon')for(const args of pages[file])zone(...args)
}
