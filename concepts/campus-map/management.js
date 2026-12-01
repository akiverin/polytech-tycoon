import {floorLayout,floorCount} from './plans.js';
// Prototype balance. A cohort returns for its next subject once all eight have attended.
export const groupSize = 8;
export const faculty = ['Е. Волкова','И. Левин'];
export function teacherAt(s,id){
  const n=s.rooms[id]?.instructor;
  return Number.isInteger(n)?faculty[n]:s.assigned===id?faculty[0]:null;
}
export const floors = {
  1: ['Вестибюль', 2], 2: ['Учебный блок', 3], 3: ['Учебный блок', 0],
  4: ['Школа дизайна', 4], 5: ['Учебные мастерские', 5], 6: ['Медиалаборатории', 6],
  7: ['Библиотека', 7], 8: ['Инженерный центр', 8]
};
export const secondWingAt = 10;
export const floorRooms=(wing,floor)=>floorLayout(wing,floor).rooms;
export const floorTitle=(wing,f)=>wing===1?floors[f][0]:f===1?'Вестибюль':'Учебный блок';
export function fresh(){return {version:2,money:12400, lessons:0, attended:0, rooms:{},assigned:null}}
export const startId='1-3-301';
export function role(s){
  if(s.lessons>=secondWingAt)return 'Ректор';
  if(s.lessons>=5)return 'Проректор';
  return 'Заместитель ректора';
}
export const canVisit=(s,wing,floor)=>Boolean(floors[floor] && floor<=floorCount(wing) && [1,2].includes(wing) && (wing===1 || s.lessons>=secondWingAt) && s.lessons>=floors[floor][1]);
export const seats=room=>4+2*room.capacity;
export function offer(s,r,action){
  if(r.shared)r={...r,id:r.shared};
  const room=s.rooms[r.id];
  if(r.kind==='blank' || !canVisit(s,r.wing,r.floor))return null;
  if(action==='open' && !room && r.kind!=='lift' && (r.id===startId || s.rooms[startId])){
    return r.id===startId?2400:r.kind==='wc'?650:r.kind==='class'?2600:r.kind==='library'?4200:1800;
  }
  if(!room || r.kind!=='class')return null;
  if(action==='capacity' && room.capacity<2)return 1500+room.capacity*750;
  if(action==='interior' && room.interior<2)return 1000+room.interior*600;
  const index=action==='assign'?0:action==='assign2'?1:-1;
  if(index>=0 && (index===0 || s.lessons>=5) && teacherAt(s,r.id)!==faculty[index])return 0;
  if(action==='teach' && teacherAt(s,r.id))return 0;
  return null;
}
export function perform(s,r,action){
  if(r.shared)r={...r,id:r.shared};
  const cost=offer(s,r,action);if(cost===null || cost>s.money)return null;
  s.money-=cost;
  if(action==='open')s.rooms[r.id]={capacity:0,interior:0};
  if(action==='assign'||action==='assign2'){
    const index=action==='assign'?0:1;
    for(const [id,rec] of Object.entries(s.rooms)){
      if(teacherAt(s,id)===faculty[index])delete rec.instructor;
    }
    s.rooms[r.id].instructor=index;s.assigned=r.id;
  }
  const room=s.rooms[r.id];
  if(action==='teach'){
    s.assigned=r.id;
    const count=Math.min(groupSize-s.attended,seats(room)),income=count*(300+50*room.interior);
    s.money+=income;s.lessons++;s.attended=(s.attended+count)%groupSize;
    return 'Пара завершена · '+count+' студ. · +'+income;
  }
  if(action==='capacity'||action==='interior')room[action]++;
  return {open:'Помещение открыто',assign:'Преподаватель назначен',assign2:'Преподаватель назначен',capacity:'Вместимость увеличена',interior:'Интерьер обновлён'}[action];
}

// Preserve the rooms already paid for under the earlier rectangular prototype.
export function restore(saved){
  if(!saved?.rooms||!Number.isFinite(saved.money))return fresh();
  if(saved.version===2)return saved;
  if(saved.version!==1)return fresh();
  const next={...saved,version:2,rooms:{},assigned:null};
  for(const [oldId,record] of Object.entries(saved.rooms)){
    const [building,level,key]=oldId.split('-'),w=Number(building),f=Number(level);
    const targetFloor=w===1&&key==='lib'?7:Math.min(f,floorCount(w));
    const list=floorRooms(w,targetFloor);
    let r=list.find(r=>r.id===oldId || (key==='lib'&&r.kind==='library'));
    if(!r && /^\d+$/.test(key)){
      const classes=list.filter(r=>r.kind==='class'&&!next.rooms[r.id]);
      r=classes[(Number(key)%100-1)%classes.length];
    }
    const id=r?.id||oldId;next.rooms[id]=record;
    if(oldId===saved.assigned)next.assigned=id;
  }
  return next;
}
