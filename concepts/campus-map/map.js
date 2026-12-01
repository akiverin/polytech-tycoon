import * as T from './assets/three.module.min.js';
import {makeCampus,deskMesh,trees} from './scenery.js';

const $=id=>document.getElementById(id);
const scene=new T.Scene();scene.background=new T.Color('#b9cbb4');scene.fog=new T.Fog(0xc5d0b9,100,159);
const renderer=new T.WebGLRenderer({antialias:false,powerPreference:'low-power'});
renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFShadowMap;renderer.shadowMap.autoUpdate=false;renderer.shadowMap.needsUpdate=true;
renderer.outputColorSpace=T.SRGBColorSpace;$('world').append(renderer.domElement);
const canvas=renderer.domElement,cam=new T.OrthographicCamera(-12,12,12,-12,.1,220);
const focus=new T.Vector3(),home=new T.Vector3(-1,1.3,1.4);
let yaw=.46,span=26,aspect=1,tween=null,needsFrame=true;
const slope=.76, clamp=T.MathUtils.clamp;
const ray=new T.Raycaster(),ground=new T.Plane(new T.Vector3(0,1,0),0);
scene.add(new T.HemisphereLight(0xfff5e1,0x849892,1.56));
const sun=new T.DirectionalLight(0xffe6c1,2.05);sun.position.set(-17,32,14);sun.castShadow=true;
Object.assign(sun.shadow.camera,{left:-34,right:34,top:32,bottom:-32,near:1,far:100});sun.shadow.camera.updateProjectionMatrix();sun.shadow.mapSize.set(2048,2048);sun.shadow.bias=-.00046;sun.shadow.normalBias=.018;scene.add(sun);
makeCampus(scene);
function sign(text,x,y,z,width){
  const c=document.createElement('canvas');c.width=192;c.height=32;const g=c.getContext('2d');
  g.fillStyle='#2e504c';g.fillRect(0,0,192,32);g.strokeStyle='#c19f6b';g.lineWidth=3;g.strokeRect(2,2,188,28);
  g.fillStyle='#ffedbf';g.textAlign='center';g.textBaseline='middle';g.font='bold 20px monospace';g.fillText(text,96,17);
  const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.magFilter=T.NearestFilter;
  const mesh=new T.Mesh(new T.PlaneGeometry(width,width/6),new T.MeshBasicMaterial({map:t}));mesh.position.set(x,y,z);scene.add(mesh);
}
sign('ПОЛИТЕХ',-.7,5.15,-5.95,4.2);sign('МАСТЕРСКАЯ',1.8,2.97,-3.9,2.54);
const desk=deskMesh();desk.visible=false;scene.add(desk);
const amber=0xffc448;
function outlineDesk(){
  const p=new T.Group(),material=new T.LineDashedMaterial({color:amber,dashSize:.14,gapSize:.09,depthTest:false});
  for(const [x,y,z,w,h,d] of [[1.48,.88,1.06,2.16,.14,.95],[.96,.55,.37,.53,.44,.49],[2,.55,.37,.53,.44,.49],...[.6,2.36].flatMap(x=>[.75,1.38].map(z=>[x,.45,z,.1,.87,.1]))]){
    const edges=new T.EdgesGeometry(new T.BoxGeometry(w,h,d));const wire=new T.LineSegments(edges,material);
    wire.computeLineDistances();wire.position.set(x,y,z);wire.renderOrder=3;p.add(wire);
  }
  p.visible=false;scene.add(p);return p;
}
const preview=outlineDesk();
const loader=new T.TextureLoader();
function billboard(img,x,y,z,height,tint=0xffffff){
  const t=img;const material=new T.SpriteMaterial({map:t,color:tint,alphaTest:.49,transparent:false,fog:true});
  const sprite=new T.Sprite(material);sprite.center.set(.5,0);sprite.scale.set(height*(t.image.width/t.image.height),height,1);
  sprite.position.set(x,y,z);scene.add(sprite);return sprite;
}
function shade(x,y,z,r){
  const mesh=new T.Mesh(new T.CircleGeometry(1,10),shade.material??=new T.MeshBasicMaterial({color:0x51634a,opacity:.22,transparent:true,depthWrite:false}));
  mesh.rotation.x=-Math.PI/2;mesh.scale.set(r,r*.58,1);mesh.position.set(x,y,z);scene.add(mesh);return mesh;
}
const textures=await Promise.all(['linden',...Array.from({length:4},(_,i)=>'student-'+i)].map(async name=>{
  const t=await loader.loadAsync('./assets/'+name+'.png');t.colorSpace=T.SRGBColorSpace;t.magFilter=T.NearestFilter;t.minFilter=T.NearestFilter;return t;
}));
for(const [x,z,h] of trees()){billboard(textures[0],x,-.06,z,h);shade(x+.25,-.076,z-.06,h*.32)}
function person(i,x,y,z,h=1.28){
  const s=billboard(textures[1+i%4],x,y,z,h);const shadow=shade(x,y+.008,z,.29);return {s,shadow};
}
const students=[[-2.74,-1.62],[-1.65,-1.62],[-2.74,.44],[-1.65,.44]].map(([x,z],i)=>person(i+2,x,.43,z,1.13));
const queue=[0,1,2,3].map((i)=>person(i,2.7-i*1.12,.10,4.75));
for(const [i,x,z] of [[1,11,4.7],[3,-7,4.75],[2,-10,5.25],[0,2.8,9],[2,-12,-12],[3,9.3,-10.7]])person(i,x,.10,z);
const rings=queue.slice(0,2).map(({s})=>{
  const mesh=new T.Mesh(new T.RingGeometry(.37,.445,18),new T.MeshBasicMaterial({color:amber,side:T.DoubleSide}));
  mesh.rotation.x=-Math.PI/2;mesh.position.copy(s.position);mesh.position.y+=.04;mesh.visible=false;scene.add(mesh);return mesh;
});
let state='map',bought=false,walk=1;
function updateUI(){
  needsFrame=true;
  $('budget').textContent=bought?'8 800':'12 400';
  const open=state!=='map';$('panel').hidden=!open;$('pin').hidden=open;
  $('room').textContent=state==='preview'?'Примерка парты':'Учебная мастерская';
  $('status').textContent=state==='preview'?'2 новых места · очередь 4 → 2':bought?'За партами 6 из 8 · ждут 2':'За партами 4 из 8 · ждут 4';
  $('action').textContent=state==='preview'?'Купить · 3 600':bought?'Вернуться к карте':'Примерить парту';
  preview.visible=state==='preview';rings.forEach(r=>r.visible=preview.visible);
}
function moveTo(x,y,z,scale,angle=yaw){
  tween={from:focus.clone(),to:new T.Vector3(x,y,z),start:performance.now(),span,scale,yaw,angle:yaw+Math.atan2(Math.sin(angle-yaw),Math.cos(angle-yaw))};
}
function overview(){
  state='map';updateUI();moveTo(home.x,home.y,home.z,26,.46);
}
function inspect(){
  state='room';$('instructions').hidden=true;updateUI();moveTo(0,.52,1.08,13,.28);
}
$('pin').onclick=inspect;$('home').onclick=overview;
$('help').onclick=()=>{$('instructions').hidden=!$('instructions').hidden};
$('close').onclick=()=>{if(state==='preview'){state='room';updateUI()}else overview()};
$('action').onclick=()=>{
  if(state==='preview'&&!bought){bought=true;desk.visible=true;renderer.shadowMap.needsUpdate=true;walk=0;state='room';updateUI()}
  else if(bought)overview();else{state='preview';updateUI()}
};
function camera(){
  needsFrame=true;
  const width=span*Math.max(1,aspect/1.46),height=width/aspect;
  cam.left=-width/2;cam.right=width/2;cam.top=height/2;cam.bottom=-height/2;cam.updateProjectionMatrix();
  cam.position.copy(focus).add(new T.Vector3(Math.sin(yaw)*62,62*slope,Math.cos(yaw)*62));cam.lookAt(focus);cam.updateMatrixWorld();
}
function resize(){
  aspect=innerWidth/innerHeight;const res=clamp(Math.min(innerWidth,innerHeight)/500,.65,1.1);
  renderer.setSize(Math.round(innerWidth/res*.64),Math.round(innerHeight/res*.64),false);camera();
}
focus.copy(home);addEventListener('resize',resize);resize();
function onGround(p){
  ray.setFromCamera({x:p.x/innerWidth*2-1,y:1-p.y/innerHeight*2},cam);
  return ray.ray.intersectPlane(ground,new T.Vector3());
}
function anchor(before,p){
  camera();const after=onGround(p);
  if(before&&after){focus.x=clamp(focus.x+before.x-after.x,-28,28);focus.z=clamp(focus.z+before.z-after.z,-25,19);camera()}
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
  if(two){const next=pair();span=clamp(span*prev.length/next.length,8,47);yaw+=Math.atan2(Math.sin(next.angle-prev.angle),Math.cos(next.angle-prev.angle));anchor(base,next)}
  else if(e.shiftKey||e.buttons===4){yaw-=(p.x-old.x)*.012;camera()}
  else if(dragged)anchor(base,p);
});
function end(e){
  if(!pointers.delete(e.pointerId))return;
  if(e.type==='pointerup'&&!dragged&&!pointers.size){
    const p=onGround(getPoint(e));
    if(p&&Math.abs(p.x)<6.4&&p.z>=-4.1&&p.z<4.6){
      if(state==='room'&&!bought&&p.x>-.4){state='preview';updateUI()}else if(state==='map')inspect()
    }
  }
}
canvas.addEventListener('pointerup',end);canvas.addEventListener('pointercancel',end);
canvas.addEventListener('wheel',e=>{
  e.preventDefault();tween=null;const p=getPoint(e),base=onGround(p);
  span=clamp(span*Math.exp(clamp(e.deltaY,-150,150)*.0024),8,47);anchor(base,p)
},{passive:false});
let last=0;
function draw(now){
  const dt=Math.min(.06,(now-last)/1000);last=now;
  if(tween){const t=clamp((now-tween.start)/470,0,1),k=1-Math.pow(1-t,3);
    focus.lerpVectors(tween.from,tween.to,k);span=T.MathUtils.lerp(tween.span,tween.scale,k);yaw=T.MathUtils.lerp(tween.yaw,tween.angle,k);camera();if(t===1)tween=null}
  if(bought&&walk<1){
    needsFrame=true;
    walk=Math.min(1,walk+dt*.88);
    queue.forEach(({s,shadow},i)=>{
      if(i<2){const target= i===0?.95:2.01;
        const t=Math.min(1,walk*2),u=Math.max(0,walk*2-1);
        s.position.x=T.MathUtils.lerp(T.MathUtils.lerp(2.7-i*1.12,3.18,t),target,u);
        s.position.z=T.MathUtils.lerp(T.MathUtils.lerp(4.75,2.35,t),.45,u);
        s.position.y=.1+.29*t;
        s.scale.y=T.MathUtils.lerp(1.28,1.13,u);
      }else s.position.x=2.7-i*1.12+walk*2.24;
      shadow.position.set(s.position.x,s.position.y+.012,s.position.z);
    });
  }
  if(!needsFrame){requestAnimationFrame(draw);return}needsFrame=false;
  if(state==='map'){const pos=new T.Vector3(0,2.7,-1.8).project(cam);$('pin').style.left=((pos.x+1)*innerWidth/2)+'px';$('pin').style.top=((1-pos.y)*innerHeight/2)+'px'}
  renderer.render(scene,cam);requestAnimationFrame(draw);
}
updateUI();requestAnimationFrame(draw);
