import * as T from './assets/three.module.min.js';
import {box,slab,finish,printSign} from './scenery.js';
import {seats} from './management.js';

import {floorLayout} from './plans.js';

const walnut='#976947', steel='#596c69', green='#627c67';
function table(x,z,w,d,y=.64){
  box(x,y,z,w,.09,d,'#d7ad79','wood');
  for(const s of [-1,1]) for(const q of [-1,1])box(x+s*(w/2-.09),y/2,z+q*(d/2-.09),.065,y,.065,steel);
}
function chair(x,z){box(x,.32,z,.34,.10,.34,walnut);box(x,.49,z-.16,.34,.32,.045,walnut);box(x,.19,z,.11,.27,.12,steel)}
function books(x,z,w){
  box(x,.88,z,w,1.58,.27,walnut);
  for(let row=0;row<3;row++){
    for(let i=0;i<Math.floor(w*6);i++)box(x-w/2+.11+i*.16,.42+row*.43,z+.18,.115,.22+((row+i)%3)*.06,.21,['#79896a','#ad715b','#c9a76e','#568782'][i%4]);
    box(x,.24+row*.43,z+.09,w+.05,.06,.47,'#d1a67d');
  }
}
function plant(x,z){box(x,.24,z,.33,.31,.33,'#b87754');for(const [a,b,h] of [[-.12,0,.32],[.10,.07,.45],[0,-.08,.54]])box(x+a,.42+h/2,z+b,.18,h,.17,green)}
function lectern(x,z){table(x,z,.63,.40,.73);box(x,.82,z,.36,.065,.24,'#ede7c9')}
function machine(x,z,type){
  box(x,.38,z,.91,.60,.59,steel);box(x,.73,z,.95,.1,.65,'#85a8a2');
  if(type==='media'){box(x,.96,z,.6,.35,.08,'#304d55');box(x+.21,.76,z+.2,.13,.08,.12,'#dc9b56')}
  else{box(x-.22,1.04,z,.2,.57,.21,'#c38d51');box(x,1.30,z,.55,.13,.17,'#d6a86a');box(x+.2,1.16,z,.1,.22,.11,steel)}
}
function furnishings(r,record){
  const {x,z,kind,width:w,depth:d}=r,back=z-d/2+.37;
  if(kind==='class'){
    const count=seats(record)/2;
    for(let i=0;i<count;i++){
      const xx=x-.83+(i%2)*1.48,zz=z+.55-Math.floor(i/2)*1.12;
      table(xx,zz,1.20,.46,.54);
      for(const off of [-.30,.30]){chair(xx+off,zz-.38);slab(xx+off,zz,.28,.18,'#ece8d1',.60)}
    }
    box(x,1,back-.28,1.67,.66,.065,'#456761');lectern(x+1.12,back+.11);
    if(record.interior>=1){plant(x-1.42,back+.1);box(x-.91,1.0,back-.24,.34,.51,.04,'#e0ad63')}
    if(record.interior===2){box(x,1.35,back-.20,1.41,.7,.08,'#e8e4bc');machine(x-1.15,back+.14,'media')}
    if(r.floor===4){
      for(const q of [-1,0,1]){box(x+q*.5,1.14,back-.21,.43,.63,.03,['#bc725a','#d7ad64','#608d86'][q+1]);box(x+q*.5,1.18,back-.18,.20,.27,.03,'#e7d4ae')}
    }
    if(r.floor===6){
      box(x-.8,.58,z+.94,.07,.87,.07,steel);box(x-.8,1.03,z+.94,.47,.29,.26,'#34414a');box(x-.8,1.02,z+.77,.17,.17,.17,'#51656c');
      box(x+.81,1.02,back+.12,.81,.98,.08,'#ca916b');
    }
    if(r.floor===8){
      box(x+.76,1,back+.26,.74,.08,.51,steel);for(const q of [-.32,.32])box(x+.76+q,1.32,back+.26,.045,.65,.045,steel);
      box(x+.76,1.65,back+.26,.7,.07,.07,steel);box(x+.76,1.24,back+.26,.27,.29,.23,'#c89e59');
    }
    if(r.floor>=6)machine(x-.75,back+.10,r.floor===6?'media':'robot');
  }else if(kind==='canteen'){
    for(const k of [-1,0,1]){table(x,z+k*1.72,1.45,.64);chair(x-.36,z+k*1.72-.54);chair(x+.36,z+k*1.72+.54)}
    box(x-1.46,.54,z,.55,.86,4.6,'#62918d');for(let i=0;i<5;i++)box(x-1.46,1,z-1.72+i*.85,.35,.07,.58,i%2?'#cfa770':'#d4cbb2');
    box(x+.87,.91,back,.76,1.60,.55,'#afc2b9');plant(x+1.32,z+2.94);
  }else if(kind==='library'){
    for(const xx of [-w*.32,0,w*.32])for(const zz of [-2.4,.15])books(xx,zz,2.4);
    for(const xx of [-w*.28,w*.17]){table(xx,2.44,2.35,.8);chair(xx-.62,1.85);chair(xx+.62,1.85)}plant(x+w/2-.6,z+3);
  }else if(kind==='wc'){
    for(const q of [-.48,.46]){box(x+q,.36,z-.42,.46,.31,.59,'#e5e6d7');box(x+q,.68,z-.68,.41,.42,.18,'#f1ecde')}
    box(x,.91,z+.6,1.55,.18,.38,'#b7d2ca');box(x,.57,z-.50,.08,1.04,1.3,'#9baba0');
  }else if(kind==='cloak'){
    for(const q of [-.92,.8]){box(x+q,1.19,z,.09,.10,4.2,steel);for(let n=0;n<8;n++)box(x+q,.8,z-1.65+n*.45,.45,.72,.16,['#76897e','#966c58','#728695'][n%3])}
  }else if(kind==='server'){for(let i=0;i<3;i++){box(x,1,z-2+i*1.7,1.35,1.8,.72,'#536770');for(let l=0;l<6;l++)box(x,.43+l*.21,z-1.62+i*1.7,1.06,.075,.05,'#89a79e')}}
  else {table(x,z,1.9,1.0);books(x,back,2);plant(x+1,z+2)}
}
export function floorModel(wing,floor,state,selected){
  const g=new T.Group(),{rooms,slabs}=floorLayout(wing,floor);
  for(const [u,v,w,d,a] of slabs){
    const base=new T.Group();base.rotation.y=a;
    box(u,-.19,v,w,.40,d,'#a16d59');slab(u,v,w-.05,d-.05,'#d0bfa1',.07,'pave');finish(base);g.add(base);
  }
  for(const r of rooms){
    const cell=new T.Group();cell.position.set(r.x,0,r.z);cell.rotation.y=r.angle;g.add(cell);
    const {width:w,depth:d}=r,x=0,z=0,rec=state.rooms[r.shared||r.id],lift=r.kind==='lift',highlight=r.id===selected;
    const floorColor=lift?'#8aaba4':rec?['#d0aa81','#c89e72','#d5b68f'][rec.interior]: '#b8af98';
    slab(x,z,w,d,highlight?'#efc465':'#a79478',.13);slab(x,z,w-.14,d-.14,floorColor,.19,'pave');
    const wall=lift?'#74938e':rec?'#e7d0ac':'#c3b9a2';
    if(r.kind==='class' && r.z>0){
      const door=.65;box(x-door/2,.82,z-d/2,w-door,1.29,.12,wall);
      box(x+w/2-door/2,1.39,z-d/2,door,.15,.13,'#a18260');
      if(!rec)box(x+w/2-door/2,.79,z-d/2,door-.05,1.08,.085,'#96816a');
    }else{
      box(x,.82,z-d/2,w,1.29,.12,wall);
      if(r.kind==='class'){
        for(const offset of [-.79,.79]){
          box(x+offset,1.09,z-d/2+.080,.68,.53,.035,'#c7d6ce','glass');
          box(x+offset,.81,z-d/2+.10,.76,.045,.17,'#bea17d');
        }
      }
    }
    const lampX=x-w*.33;
    box(lampX,1.27,z-d/2+.12,.30,.11,.08,'#9b8e73');
    box(lampX,1.25,z-d/2+.17,.24,.065,.035,rec?'#ffe9a8':'#ded6b7');
    box(x-w/2,.53,z,.10,.79,d,'#d0ba9b');box(x+w/2,.53,z,.10,.79,d,'#d0ba9b');
    if(lift){box(x,1,z-.65,1.52,1.55,.67,steel);for(const off of [-.30,.30])box(x+off,.94,z-.28,.57,1.2,.06,'#b3c5bf');box(x+.83,1,z-.46,.14,.21,.08,'#e4ad55')}
    else if(rec){
      finish(cell);
      const furniture=new T.Group();cell.add(furniture);
      const normalized=r.kind==='class';
      if(normalized)furniture.scale.set(Math.min(1,w/3.45),1,Math.min(1,d/2.85));
      furnishings({...r,x:0,z:0,width:normalized?3.45:w,depth:normalized?2.85:d},rec);finish(furniture);
    }
    else{
      // Closed rooms have a tagged crate and wrapped fittings; their contents appear on opening.
      box(x-w*.26,.48,z-.55,.66,.53,.52,'#b49371','wood');box(x-w*.26,.76,z-.55,.12,.02,.53,'#e3cf9f');
      if(d>5){box(x+.68,.57,z+.6,.86,.75,.73,'#acae9f');box(x+.68,.96,z+.6,.13,.025,.75,'#d7c6a1')}
    }
    const label=r.kind==='class'?r.code:({lift:'ЛИФТ',wc:'WC',library:'БИБЛИОТЕКА',canteen:'СТОЛОВАЯ',cloak:'ГАРДЕРОБ',staff:'ПРЕПОД.',server:'АППАРАТНАЯ'}[r.kind]);
    if(label)printSign(cell,r.shared?'ЧИТАЛЬНЫЙ ЗАЛ':label,x,1.02,z-d/2+.075,r.kind==='class'?.79:Math.min(w-.2,2.5),.30,0,'#fff0cb',rec||lift?'#3f6b61':'#666b5e');
    finish(cell);
  }
  return g;
}
export function disposeFloor(group){
  group.traverse(o=>{if(o.isInstancedMesh)o.dispose();else if(o.isMesh){o.geometry.dispose();o.material.map?.dispose();o.material.dispose()}});
}
