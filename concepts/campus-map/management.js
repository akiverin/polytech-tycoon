// Prototype balance. A cohort returns for its next subject once all eight have attended.
export const groupSize = 8;
export const faculty = ['Е. Волкова','И. Левин'];
export function teacherAt(s,id){
  const n=s.rooms[id]?.instructor;
  return Number.isInteger(n)?faculty[n]:s.assigned===id?faculty[0]:null;
}
export const floors = {
  1: ['Вестибюль', 2], 2: ['Учебный блок', 3], 3: ['Учебный блок', 0],
  4: ['Школа дизайна', 4], 5: ['Библиотека', 5], 6: ['Медиалаборатории', 6],
  7: ['Технический центр', 7], 8: ['Инженерный центр', 8]
};
export const secondWingAt = 10;
const themes = {2:'Семинар',4:'Дизайн-студия',6:'Медиастудия',7:'Робототехника',8:'Прототипирование'};
export function floorRooms(wing, floor){
  const rooms = [];
  function add(code, name, kind, x, z, width=3.45, depth=2.85){
    rooms.push({id:wing+'-'+floor+'-'+code, code, name, kind, x,z,width,depth,wing,floor});
  }
  if(floor===5){
    add('lib','Библиотека','library',-1.6,0,16.3,7.2);
  } else {
    add('service', floor===3?'Столовая':floor===1?'Гардероб':floor>=6?'Аппаратная':'Преподавательская',
      floor===3?'canteen':floor===1?'cloak':floor>=6?'server':'staff', -7.65,0,3.8,7.2);
    for(let i=0;i<8;i++){
      const code=String(floor*100+i+1);
      add(code, (themes[floor]||'Аудитория')+' '+code, 'class', -3.80+(i%4)*3.52,i<4?-2.07:2.07);
    }
  }
  add('wc','Санузел','wc',9.48,-2.07,1.82,2.85);
  add('lift','Лифт','lift',9.48,2.07,1.82,2.85);
  return rooms;
}
export function fresh(){return {version:1,money:12400, lessons:0, attended:0, rooms:{},assigned:null}}
export const startId='1-3-301';
export function role(s){
  if(s.lessons>=secondWingAt)return 'Ректор';
  if(s.lessons>=5)return 'Проректор';
  return 'Заместитель ректора';
}
export const canVisit=(s,wing,floor)=>Boolean(floors[floor] && [1,2].includes(wing) && (wing===1 || s.lessons>=secondWingAt) && s.lessons>=floors[floor][1]);
export const seats=room=>4+2*room.capacity;
export function offer(s,r,action){
  const room=s.rooms[r.id];
  if(!canVisit(s,r.wing,r.floor))return null;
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
