import * as T from './assets/three.module.min.js';
import {makeCampus,trees} from './scenery.js';

import {floorRooms,floors,floorTitle,restore,faculty,teacherAt,role,canVisit,seats,offer,perform,startId,secondWingAt,groupSize} from './management.js';
import {floorModel,disposeFloor} from './interiors.js';

import {floorCount,localPoint,contains} from './plans.js';

const $=id=>document.getElementById(id);
const scene=new T.Scene();scene.background=new T.Color('#b9cbb4');scene.fog=new T.Fog(0xc5d0b9,125,179);
const renderer=new T.WebGLRenderer({antialias:false,powerPreference:'low-power'});
renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFShadowMap;renderer.shadowMap.autoUpdate=false;renderer.shadowMap.needsUpdate=true;
renderer.outputColorSpace=T.SRGBColorSpace;$('world').append(renderer.domElement);
const canvas=renderer.domElement,cam=new T.OrthographicCamera(-12,12,12,-12,.1,220);
const focus=new T.Vector3(),home=new T.Vector3(.5,1.0,-.5);
let yaw=-.48,span=innerWidth<620?43:53,aspect=1,tween=null,needsFrame=true;
let slope=1.00;const clamp=T.MathUtils.clamp;
const ray=new T.Raycaster(),ground=new T.Plane(new T.Vector3(0,1,0),0);
scene.add(new T.HemisphereLight(0xfff5e1,0x849892,1.56));
const sun=new T.DirectionalLight(0xffe6c1,2.05);sun.position.set(-17,32,14);sun.castShadow=true;
Object.assign(sun.shadow.camera,{left:-34,right:34,top:32,bottom:-32,near:1,far:100});sun.shadow.camera.updateProjectionMatrix();sun.shadow.mapSize.set(2048,2048);sun.shadow.bias=-.00046;sun.shadow.normalBias=.018;scene.add(sun);
const exterior=new T.Group();scene.add(exterior);makeCampus(exterior);
const buildingSurfaces=exterior.children.filter(o=>o.userData.campus);
const interior=new T.Group();scene.add(interior);interior.visible=false;
const grid=new T.GridHelper(120,120,0xcac1aa,0xd1c9b5);grid.position.y=-.50;
grid.material.transparent=true;grid.material.opacity=.35;interior.add(grid);
const loader=new T.TextureLoader();
function billboard(img,x,y,z,height,tint=0xffffff){
  const t=img;const material=new T.SpriteMaterial({map:t,color:tint,alphaTest:.49,transparent:false,fog:true});
  const sprite=new T.Sprite(material);sprite.center.set(.5,0);sprite.scale.set(height*(t.image.width/t.image.height),height,1);
  sprite.position.set(x,y,z);exterior.add(sprite);return sprite;
}
function shade(x,y,z,r){
  const mesh=new T.Mesh(new T.CircleGeometry(1,10),shade.material??=new T.MeshBasicMaterial({color:0x51634a,opacity:.22,transparent:true,depthWrite:false}));
  mesh.rotation.x=-Math.PI/2;mesh.scale.set(r,r*.58,1);mesh.position.set(x,y,z);exterior.add(mesh);return mesh;
}
const textures=await Promise.all(['linden',...Array.from({length:4},(_,i)=>'student-'+i)].map(async name=>{
  const t=await loader.loadAsync('./assets/'+name+'.png');t.colorSpace=T.SRGBColorSpace;t.magFilter=T.NearestFilter;t.minFilter=T.NearestFilter;return t;
}));
for(const [x,z,h] of trees()){billboard(textures[0],x,-.06,z,h,0xe5bc77);shade(x+.25,-.076,z-.06,h*.32)}
function person(i,x,y,z,h=1.28){
  const s=billboard(textures[1+i%4],x,y,z,h);const shadow=shade(x,y+.008,z,.29);return {s,shadow};
}
const visitors=Array.from({length:8},(_,i)=>person(i,-6+i*1.35,.10,4.35+(i%2)*.62));
const instructor=person(2,-.4,.1,2.1,1.42);instructor.s.material.color.set('#aac3dc');
const people=[...visitors,instructor];
let saved;
try{saved=JSON.parse(localStorage.getItem('polytech.academic.v1'))}catch{}
const game=restore(saved);
const format=n=>n.toLocaleString('ru-RU');
let labels=[];
function buildLabels(){
  labels.forEach(({button})=>button.remove());
  labels=roomList.filter(r=>r.kind!=='blank').map(r=>{
    const button=document.createElement('button');button.className='door-label';
    button.textContent=r.shared?'Читальный зал':r.kind==='class'?r.code:({lift:'↕',wc:'WC',canteen:'Столовая',library:'Библиотека',cloak:'Гардероб',staff:'Учительская',server:'Серверная'}[r.kind]);
    button.setAttribute('aria-label','Выбрать: '+r.name);button.onclick=()=>select(r);$('world').after(button);return {r,button};
  });
}
let wing=1,floor=3,selected=null,model=null,roomList=[],lessonTimer=null,toastTimer=null;
function toast(msg){
  $('message').textContent=msg;clearTimeout(toastTimer);
  toastTimer=setTimeout(()=>{$('message').textContent=''},2600);
}
function moveTo(x,y,z,scale,angle=yaw){
  tween={from:focus.clone(),to:new T.Vector3(x,y,z),start:performance.now(),span,scale,yaw,angle:yaw+Math.atan2(Math.sin(angle-yaw),Math.cos(angle-yaw))};
}
function place(person,parent,x,y,z,height){
  parent.add(person.s,person.shadow);person.s.position.set(x,y,z);
  person.s.scale.set(height*person.s.material.map.image.width/person.s.material.map.image.height,height,1);
  person.shadow.position.set(x,y+.005,z);
}
function placeInRoom(person,r,dx,dz,y,h){
  const pt=localPoint(r,dx*Math.min(1,r.width/3.45),dz*Math.min(1,r.depth/2.85));
  place(person,interior,pt.x,y,pt.z,h);
}
function redrawFloor(){
  if(model){interior.remove(model);disposeFloor(model)}
  model=floorModel(wing,floor,game,selected?.id);interior.add(model);
  const assigned=roomList.find(r=>r.id===game.assigned);
  const attending=assigned?Math.min(groupSize-game.attended,seats(game.rooms[assigned.id])):0;
  visitors.forEach((v,i)=>{
    if(assigned && i>=groupSize-game.attended){v.s.visible=v.shadow.visible=false;return}
    if(i<attending){
      const pair=Math.floor(i/2);
      placeInRoom(v,assigned,-.83+(pair%2)*1.48+(i%2?.30:-.30),.18-Math.floor(pair/2)*1.12,.33,.73);
    }else if(!game.assigned||assigned){
      const x=1+(i-attending)*.66;place(v,interior,x,.25,0,.81);
    }else{interior.add(v.s,v.shadow);v.s.visible=v.shadow.visible=false}
    v.s.visible=v.shadow.visible=Boolean(i<attending||assigned||(!game.assigned&&wing===1&&floor===3));
  });
  const staffVisible=assigned||(!game.assigned&&floor===3&&wing===1);
  if(assigned)placeInRoom(instructor,assigned,1.12,-.72,.24,.90);else place(instructor,interior,2.1,.24,0,.90);
  instructor.s.visible=instructor.shadow.visible=Boolean(staffVisible);
  renderer.shadowMap.needsUpdate=true;needsFrame=true;
}
function dismiss(){for(const id of ['rooms','elevator','instructions'])$(id).hidden=true}
function overview(){
  dismiss();labels.forEach(({button})=>button.remove());labels=[];scene.background.set('#bdcdb7');interior.visible=false;exterior.visible=true;selected=null;slope=1.00;
  people.forEach((v,i)=>{place(v,exterior,-6+i*1.35,.10,4.35+(i%2)*.62,i===8?1.42:1.28);v.s.visible=v.shadow.visible=true});
  moveTo(home.x,home.y,home.z,innerWidth<620?43:53,-.48);renderer.shadowMap.needsUpdate=true;ui();
}
function frameFloor(){
  moveTo(0,.35,wing===1?2:6,wing===1?31:38,wing===1?-.10:.01);
}
function enter(w,f=3){
  dismiss();clearTimeout(toastTimer);$('message').textContent='';wing=w;floor=f;roomList=floorRooms(w,f);selected=null;buildLabels();scene.background.set('#e5deca');
  exterior.visible=false;interior.visible=true;slope=1.48;
  if(!game.rooms[startId] && w===1 && f===3)selected=roomList.find(r=>r.id===startId);
  frameFloor();redrawFloor();ui();
  if(!canVisit(game,w,f))toast('Просмотр плана · управление после '+Math.max(floors[f][1],w===2?secondWingAt:0)+' пар');
}
function select(r){
  dismiss();
  if(r.kind==='lift'){toggleLift();return}
  selected=r;redrawFloor();ui();
  moveTo(r.x,.4,r.z,Math.max(9,r.width+3),.14);
}
function actionButton(label,action){
  const button=document.createElement('button'),cost=offer(game,selected,action);
  button.textContent=label+(cost?' · '+format(cost):'');button.dataset.action=action;
  button.disabled=cost===null||game.money<cost||lessonTimer!==null;
  button.onclick=()=>act(selected,action);$('actions').append(button);
}
function act(r,action){
  if(lessonTimer!==null || !r || offer(game,r,action)===null)return;
  function apply(){
    const msg=perform(game,r,action);if(!msg)return;
    try{localStorage.setItem('polytech.academic.v1',JSON.stringify(game))}catch{}
    if(interior.visible)redrawFloor();ui();toast(msg);
    if(action==='open' && selected?.id===r.id)moveTo(r.x,.4,r.z,Math.max(8,r.width+3),.14);
  }
  if(action==='teach'){
    toast('Группа на занятии');lessonTimer=setTimeout(()=>{lessonTimer=null;apply()},1500);ui();
  }else apply();
}
function toggleLift(){
  const show=$('elevator').hidden;dismiss();$('elevator').hidden=!show;
  if(!show)return;
  $('liftTitle').textContent='ЛИФТ · КОРПУС '+(wing===1?'I':'II');$('stops').replaceChildren();
  for(let f=floorCount(wing);f>=1;f--){
    const btn=document.createElement('button'),needed=floors[f][1];
    btn.textContent=f+' · '+floorTitle(wing,f);const locked=!canVisit(game,wing,f);btn.setAttribute('aria-current',String(f===floor));
    const badge=document.createElement('small');badge.textContent=locked?'план · '+Math.max(wing===2?secondWingAt:0,needed)+' пар':f===floor?'здесь':'↑↓';btn.append(badge);
    btn.onclick=()=>enter(wing,f);$('stops').append(btn);
  }
}
function ui(){
  needsFrame=true;$('role').textContent=role(game);$('budget').textContent=format(game.money);
  $('pin').hidden=$('wing2').hidden=interior.visible;$('wing2').textContent=game.lessons>=secondWingAt?'Корпус II ↗':'Корпус II · план';
  $('directory').hidden=$('lift').hidden=!interior.visible;$('lift').textContent='Лифт · '+floor;
  $('panel').hidden=!selected||!interior.visible;if($('panel').hidden)return;
  $('location').textContent='КОРПУС '+(wing===1?'I':'II')+' / ЭТАЖ '+floor;
  $('room').textContent=selected.name;$('actions').replaceChildren();
  const rec=game.rooms[selected.shared||selected.id];
  if(!rec){
    const allowed=offer(game,selected,'open')!==null;
    $('status').textContent=allowed?(selected.id===startId&&!game.rooms[startId]?'Группа 01 · 8 студентов\nПреподаватель: Е. Волкова':'Помещение закрыто'):(canVisit(game,wing,floor)?'Сначала откройте аудиторию 1301':'План этажа · управление после '+Math.max(floors[floor][1],wing===2?secondWingAt:0)+' пар');
    if(allowed)actionButton('Открыть','open');return;
  }
  if(selected.kind!=='class'){$('status').textContent='Открыто для студентов';return}
  const name=teacherAt(game,selected.id);
  $('status').textContent=seats(rec)+' мест · интерьер '+(rec.interior+1)+'/3'+
    (name?' · '+name+'\nГруппа 01 · к занятию: '+(groupSize-game.attended):' · преподаватель не назначен');
  if(name)actionButton(lessonTimer?'Идёт пара…':'Провести пару','teach');
  const count=game.lessons>=5?2:1;
  for(let i=0;i<count;i++){
    if(name===faculty[i])continue;
    const occupied=Object.keys(game.rooms).some(id=>teacherAt(game,id)===faculty[i]);
    actionButton((occupied?'Перевести ':'Назначить ')+faculty[i],i===0?'assign':'assign2');
  }
  if(rec.capacity<2)actionButton('+2 места','capacity');if(rec.interior<2)actionButton('Интерьер +1','interior');
}
$('pin').onclick=()=>enter(1);$('wing2').onclick=()=>enter(2);$('home').onclick=overview;
$('help').onclick=()=>{const show=$('instructions').hidden;dismiss();$('instructions').hidden=!show};
$('lift').onclick=toggleLift;$('closeLift').onclick=dismiss;
$('close').onclick=()=>{selected=null;redrawFloor();ui();frameFloor()};
$('directory').onclick=()=>{
  const show=$('rooms').hidden;dismiss();$('rooms').hidden=!show;if(!show)return;
  $('rooms').replaceChildren();
  for(const r of roomList.filter(r=>r.kind!=='blank')){const b=document.createElement('button');b.textContent=r.name+(game.rooms[r.shared||r.id]?' ✓':'');
    b.setAttribute('aria-current',String(selected?.id===r.id));b.onclick=()=>select(r);$('rooms').append(b)}
};
function camera(){
  needsFrame=true;
  const width=span*Math.max(1,aspect/(interior.visible?1.46:1.75)),height=width/aspect;
  cam.left=-width/2;cam.right=width/2;cam.top=height/2;cam.bottom=-height/2;cam.updateProjectionMatrix();
  cam.position.copy(focus).add(new T.Vector3(Math.sin(yaw)*62,62*slope,Math.cos(yaw)*62));cam.lookAt(focus);cam.updateMatrixWorld();
}
function resize(){
  aspect=innerWidth/innerHeight;const res=clamp(Math.min(innerWidth,innerHeight)/500,.65,1.1);
  renderer.setSize(Math.round(innerWidth/res*.64),Math.round(innerHeight/res*.64),false);camera();
}
focus.copy(home);
if(new URLSearchParams(location.search).get('view')==='park'){
  const portrait=innerWidth<innerHeight;
  focus.set(portrait?1.8:6.2,1,portrait?5:12);
  span=portrait?62:110;
}
addEventListener('resize',resize);resize();
function onGround(p){
  ray.setFromCamera({x:p.x/innerWidth*2-1,y:1-p.y/innerHeight*2},cam);
  return ray.ray.intersectPlane(ground,new T.Vector3());
}
function anchor(before,p){
  camera();const after=onGround(p);
  if(before&&after){focus.x=clamp(focus.x+before.x-after.x,-28,28);focus.z=clamp(focus.z+before.z-after.z,-35,46);camera()}
}
const pointers=new Map();let start=null,dragged=false;
const getPoint=e=>({x:e.clientX,y:e.clientY});
function pair(){
  const [a,b]=[...pointers.values()];return {x:(a.x+b.x)/2,y:(a.y+b.y)/2,length:Math.max(4,Math.hypot(a.x-b.x,a.y-b.y)),angle:Math.atan2(b.y-a.y,b.x-a.x)};
}
canvas.addEventListener('pointerdown',e=>{
  if(e.button>1)return;
  tween=null;canvas.setPointerCapture(e.pointerId);pointers.set(e.pointerId,getPoint(e));
  if(pointers.size===1){start=getPoint(e);dragged=false}else dragged=true;
});
canvas.addEventListener('pointermove',e=>{
  if(!pointers.has(e.pointerId))return;const p=getPoint(e),old=pointers.get(e.pointerId);
  const two=pointers.size===2,prev=two?pair():old,base=onGround(prev);pointers.set(e.pointerId,p);
  if(start&&Math.hypot(start.x-p.x,start.y-p.y)>5)dragged=true;
  if(two){const next=pair();span=clamp(span*prev.length/next.length,7,110);yaw+=Math.atan2(Math.sin(next.angle-prev.angle),Math.cos(next.angle-prev.angle));anchor(base,next)}
  else if(e.shiftKey||e.buttons===4){yaw-=(p.x-old.x)*.012;camera()}
  else if(dragged)anchor(base,p);
});
function end(e){
  if(!pointers.delete(e.pointerId))return;
  if(e.type==='pointerup'&&!dragged&&!pointers.size){
    const p=onGround(getPoint(e));
    if(!p)return;
    if(interior.visible){
      const r=roomList.find(r=>r.kind!=='blank'&&contains(r,p));
      if(r)select(r);
    }else{
      const hit=ray.intersectObjects(buildingSurfaces,false)[0];
      if(hit)enter(hit.object.userData.campus);
    }
  }
}
canvas.addEventListener('pointerup',end);canvas.addEventListener('pointercancel',end);
canvas.addEventListener('wheel',e=>{
  e.preventDefault();tween=null;const p=getPoint(e),base=onGround(p);
  span=clamp(span*Math.exp(clamp(e.deltaY,-150,150)*.0024),7,110);anchor(base,p)
},{passive:false});
function draw(now){

  if(tween){const t=clamp((now-tween.start)/470,0,1),k=1-Math.pow(1-t,3);
    focus.lerpVectors(tween.from,tween.to,k);span=T.MathUtils.lerp(tween.span,tween.scale,k);yaw=T.MathUtils.lerp(tween.yaw,tween.angle,k);camera();if(t===1)tween=null}
  if(!needsFrame){requestAnimationFrame(draw);return}needsFrame=false;
  if(exterior.visible){
    for(const [id,x,y,z] of [['pin',-.65,9.85,-3.3],['wing2',-3,5.2,-19.8]]){
      const pos=new T.Vector3(x,y,z).project(cam);$(id).style.left=((pos.x+1)*innerWidth/2)+'px';$(id).style.top=((1-pos.y)*innerHeight/2)+'px';
    }
  }
  const visibleTags=[];
  for(const {r,button} of labels){
    const p=new T.Vector3(r.x,.76,r.z+.52).project(cam);
    button.style.left=((p.x+1)*innerWidth/2)+'px';button.style.top=((1-p.y)*innerHeight/2)+'px';
    button.classList.toggle('picked',r.id===selected?.id);
    button.hidden=span<13 && r.id!==selected?.id;
    if(!button.hidden && wing===2 && span>22 && !r.shared && r.kind==='class'){
      const prior=visibleTags.some(([x,y])=>Math.abs(x-p.x)*innerWidth/2<29&&Math.abs(y-p.y)*innerHeight/2<13);
      button.hidden=prior;
    }
    if(!button.hidden)visibleTags.push([p.x,p.y]);
  }
  renderer.render(scene,cam);requestAnimationFrame(draw);
}
ui();requestAnimationFrame(draw);
