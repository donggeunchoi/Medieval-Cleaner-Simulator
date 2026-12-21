const geography={"HM":[8,7,3,1,[[1,5,2,0],[6.5,3,2,1]],[6,1.3],[[5.5,4,1.5,0.8],[2.15,3,0.5,2],[3.85,3,0.5,2]]],"ST":[8,8,2,1,[[4,5,1,0]],[6.5,2],[[1.5,6.5,2,1],[7,6,0.2,3]]],"WS":[10,8,5,1,[[2,4,1,0],[8,4,1,1]],[7,1.5],[[2,5.5,2,1],[8,5.5,2,1]]],"HR":[12,12,6,1,[],[],[[6,6,2,4]]],"YD":[12,12,6,1,[[3,7,0,0],[6,7,0,1],[9,7,0,2],[3,9,1,0],[5,9,1,1],[7,9,1,2],[9,9,1,3]],[10,3],[]],"GD":[12,12,6,1,[[4,7,1,0],[5,7,1,1],[6,7,1,2]],[],[[4,4,1,1],[8,4,1,1]]],"PB":[12,12,6,1,[[2,8,1,0],[4,8,1,1],[6,8,1,2],[8,8,1,3],[10,8,1,4]],[10,3],[[2,10,1,1],[5,10,1,1],[8,10,1,1]]],"LS":[16,14,8,1,[],[],[[2,6,2,7],[5,10,2,3],[12.75,7.5,5.5,5]]]}
const basicIds=['HM','ST','WS'],extraIds=['HR','YD','GD','PB','LS','Free']
const partsPath=()=> 'Unity/Assets/MedievalUI/'+select.value+'/Parts/'
function picture(url,a,b,w,h,css=''){
 img(url);const el=main.lastChild;pos(el,a,b,w,h);el.className=css;return el
}
function missionHUD(code,rows,done,focus,carrying,atCart){
 const path=partsPath(),geo=geography[code]||geography.LS
 const [w,h,sx,sy,marks,cart]=geo,scale=Math.min(290/w,202/h)
 const pin=(type,a,b,key)=>{
  const el=picture(path+'Pin-'+type+'.svg',36+196+(a-w/2)*scale-18,32+142+(h/2-b)*scale-18,36,36,'pin'+type)
  el.alt=type==='Waste'?key:type==='Player'?'현재 위치':'수거 지점'
  return el
 }
 let player=[sx,sy],sum=0,count=0
 for(const [a,b,i,num] of marks){
  if(num<done[i])continue
  const marker=pin('Waste',a,b,rows[i][0]+' '+(num+1))
  if(focus===i&&num===done[i]){
   marker.classList.add('tracked')
   player=carrying&&atCart&&cart.length?[cart[0]-1.1,cart[1]]:[a,Math.max(.5,b-1.25)]
  }
 }
 pin('Player',...player)
 if(marks.length){
  const left=marks.filter(([, ,i,num])=>num>=done[i]).length
  const legend=label(61,78,79,'!  '+left,24,'#fff3d4','center')
  pos(legend,60,56,76,38);legend.style.background=left?'#872c19':'#255444';legend.style.borderRadius='.4cqw';legend.title='미처리 수거·제거 대상'
 }
 label(180,362,207,gold+' 금화',28,'#fff3d4','end')
 rows.forEach(([name,max],i)=>{
  const optional=code==='HM'&&i>=3
  const progress=done[i]/max
  if(!optional){sum+=progress;count++}
  const y=519+i*53,col=progress>=1?'#ace3bd':focus===i?'#f5c66d':'#fff3d4'
  const task=({흙:'바닥 쓸기',잡초:'잡초 뽑기',가구:'가구 닦기',쓰레기:'쓰레기 수거',짚:'짚 수거',톱밥:'톱밥 쓸기',낙엽:'낙엽 수거',앞다리:'앞다리 빗질',몸통:'몸통 빗질',갈기:'갈기 빗질'})[name]||name
  label(57,y,27,progress===1?'✓':focus===i?'◆':'',22,col)
  label(87,y,220,task,26,col)
  label(299,y,95,Math.floor(progress*1000)/10+'%',26,col,'end').classList.add('taskPercent')
 })
 const ratio=count&&sum===count?1:sum/count
 if(ratio>0)picture(path+'ProgressFill.svg',681,66,519*ratio,14,'fill')
 label(1206,73,120,Math.floor(ratio*1000)/10+'%',28,'#fff3d4','end').id='overall'
}
let hoverIndex=1, pendingSite='', lower=false
const rowsOfLetters=[['HM','ST','WS','HR','YD','GD','PB','LS'],['HR','YD','GD','PB','LS','Free','BF','PL']]
function boardPage(down){lower=down;hoverIndex=down?0:1;backToNotes()}
function backToNotes(){modal='';job=-1;if(lower)openX('list','list');else screen='board';draw()}
function onBoard(){return screen==='board'||(screen==='extra'&&['list','detail'].includes(x.mode))}
function boardList(){return screen==='board'?job<0:x.mode==='list'}
function noticeKey(code){return code==='Free'||code==='Square'?'LS-02':code+'-01'}
function showNotice(i){
 if(modal||isFlow||!onBoard()||!boardList()||reader.open)return
 hoverIndex=i
 lower=screen==='extra'
 const id=rowsOfLetters[Number(lower)][i]
 if(['PL','BF'].includes(id))return openLetter(noticeKey(id))
 if(basicIds.includes(id)){screen='board';job=basicIds.indexOf(id)}
 else openX(id,'detail')
 draw()
}
function boardKey(e){
 const k=e.key.toLowerCase(),special=screen==='extra'
 if(modal){
  if(k==='escape'&&modal==='loadError'){modal='';draw()}
  return
 }
 if(k==='escape'){
  if(boardList())return special?boardPage(false):act('hub')
  return backToNotes()
 }
 if(!boardList())return
 const total=8
 if(['a','d','arrowleft','arrowright','arrowup','arrowdown','w','s'].includes(k)){
  e.preventDefault()
  const delta=['a','arrowleft'].includes(k)?-1:['d','arrowright'].includes(k)?1:['s','arrowdown'].includes(k)?4:-4
  if(delta===4&&hoverIndex>=4&&!special)return boardPage(true)
  if(delta===-4&&hoverIndex<4&&special)return boardPage(false)
  main.focusNote((hoverIndex+total+delta)%total)
 }
 if(k==='e'){e.preventDefault();showNotice(hoverIndex)}
}
function drawBoard(path,level){
 const special=screen==='extra',list=boardList(),part=partsPath()
 const ids=rowsOfLetters[Number(special)]
 const code=special?x.code:basicIds[job]
 const key=list?(special?'expertBase':'noticeBase'):(special?'xDetail'+code:'job'+job+'-'+level)
 $('#file').href=path+(modal||(list?(special?'special':'board'+level):key))+'.svg'
 $('#note').textContent=list?'마우스 또는 방향키로 조준 · E / 클릭 의뢰서 읽기 · Esc 뒤로':'의뢰서와 조건 확인 · 승인 후 현장 이동 · Esc 게시판'
 const room=document.createElement('div')
 room.className='board-room'
 main.append(room)
 const slab=document.createElement('div')
 slab.className='board-slab'
 img(ref('hub'));room.append(main.lastChild,slab)
 img(ref('noticeboard'));slab.append(main.lastChild)
 const light=document.createElement('div')
 light.className='board-light'
 slab.append(light)
 for(const left of ['11%','82%']){
  const post=document.createElement('div')
  post.className='board-post';post.style.left=left;slab.append(post)
 }
 const spots=ids.map((id,i)=>{
  const cx=417+362*(i%4),cy=336+390*Math.floor(i/4)
  const button=document.createElement(list?'button':'div')
  button.className='paper';if(list)button.dataset.action=basicIds.includes(id)?'job'+basicIds.indexOf(id):'go'+id
  const [letterId,name]=scrolls.find(([key])=>key===noticeKey(id))
  button.setAttribute('aria-label',name)
  pos(button,cx-155.1,cy-186.12,310.2,372.24)
  button.style.setProperty('--tilt',[-3,1,-2,3,2,-2,2,-2][i]+'deg')
  button.style.backgroundImage='url("'+scrollPath+letterId+'.svg")'
  if(list){button.onclick=()=>showNotice(i);button.onfocus=()=>main.focusNote(i)}
  else button.setAttribute('aria-hidden','true')
  if(list||code!==id)slab.append(button)
  return {button,name,id}
 })
 if(list){
  img(path+key+'.svg')
  label(265,74,140,gold+' 금화',26);label(443,74,154,'평판 '+rep,26)
  const hint=label(585,1004,750,'',30,'#fff3d4','center')
  hint.classList.add('boardHint')
  const dot=picture(part+'Reticle.svg',0,0,30,30,'boardReticle')
  function center({button},bounds){
   const r=button.getBoundingClientRect()
   return [(r.x+r.width/2-bounds.x)*1920/bounds.width,(r.y+r.height/2-bounds.y)*1080/bounds.height]
  }
  main.focusNote=(i,px,py)=>{
   if(px===undefined)[px,py]=center(spots[i],main.getBoundingClientRect())
   hoverIndex=i
   spots.forEach(({button},j)=>button.classList.toggle('aimed',i===j))
   const {name,id}=spots[i]
   const state=id==='WS'&&rep<5?'잠김 · 평판 5 필요':id==='BF'||id==='PL'?'열람 전용':'의뢰서 읽기'
   hint.textContent='E     '+name+'    /    '+state
   pos(dot,px-15,py-15,30,30)
  }
  hint.style.pointerEvents='auto';hint.style.cursor='pointer'
  hint.onclick=()=>showNotice(hoverIndex)
  main.onwheel=e=>{
   if(!onBoard()||!boardList()||reader.open||isFlow||!e.deltaY)return
   e.preventDefault()
   if((e.deltaY>0)!==special)boardPage(!special)
  }
  main.focusNote(Math.min(hoverIndex,ids.length-1))
  main.onmousemove=e=>{
   if(e.target===hint||reader.open||!onBoard()||!boardList())return
   const b=main.getBoundingClientRect(),px=(e.clientX-b.x)/b.width*1920,py=(e.clientY-b.y)/b.height*1080
   const hit=spots.findIndex(p=>p.button===e.target)
   if(hit>=0)return main.focusNote(hit,px,py)
   if(py>938||py<135)return
   const dist=spots.map(p=>{const [x,y]=center(p,b);return (px-x)**2+(py-y)**2})
   main.focusNote(dist.indexOf(Math.min(...dist)),px,py)
  }
 }else{
  const shade=document.createElement('div');shade.className='shade';main.append(shade)
  const letter=picture(scrollPath+noticeKey(code)+'.svg',146,70,783,940,'unroll')
  letter.alt='의뢰서 '+noticeKey(code)
  img(path+key+'.svg');main.lastChild.className='terms'
  const read=document.createElement('button');pos(read,146,70,783,940);read.setAttribute('aria-label','의뢰서 확대');read.dataset.action='letter';read.onclick=()=>openLetter(noticeKey(code));main.append(read)
 }
 if(modal){
  const shade=document.createElement('div');shade.className='shade';main.append(shade)
  main.querySelectorAll('button').forEach(b=>b.disabled=true)
  img(path+modal+'.svg')
 }
 for(const [a,b,w,h,k,s] of pages[modal||key]){
  const button=document.createElement('button');button.dataset.action=k;button.setAttribute('aria-label',s);pos(button,a,b,w,h)
  button.onclick=()=>{
   if(k==='cancelTerms'||k==='selected')return backToNotes()
   if(k==='homeboard'||k==='special')return boardPage(k==='special')
   if(k==='hub')return act('hub')
   if(k==='goCART')return xaction(k)
   if(k.startsWith('start')||k==='accept'){
    if(k.startsWith('start'))pendingSite=k.slice(5)
    modal='';return wait('loading')
   }
   return special?xaction(k):act(k)
  }
  main.append(button)
 }
}
