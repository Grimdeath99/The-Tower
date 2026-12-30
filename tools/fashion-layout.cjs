'use strict';
// A single plan supplies the furniture and its foreground mask. All coordinates
// are native sprite pixels, relative to the upper left of the room.
const brands=require('./fashion-brands.cjs');
const stores={
  'clothing-store':{title:'CLOTHING STORE',suffix:'CLOTHING',family:'clothing',bays:10},
  'shoe-store':{title:'SHOE STORE',suffix:'SHOES',family:'shoes',bays:10},
  'childrens-clothing':{title:'CHILDRENS CLOTHING',suffix:'KIDS',family:'kids',bays:8},
  'bags-luggage':{title:'BAGS AND LUGGAGE',suffix:'BAGS',family:'bags',bays:8}
};
function plan(id,index,compact){
  const {family,bays}=stores[id], width=(compact?6:bays)*27-3;
  const span=compact?39:width===267?69:55;
  const middle=(width-span)/2, till=width-42;
  const tables=[];
  if(!compact){
    const l=width===267?36:30;
    tables.push([27+index%3*(width===267?13:7),l]);
    if(index%4!==2)tables.push([till-(width===267?47:35)+(index%2)*3,width===267?36:30]);
  }else tables.push([25+index%3*3,27]);
  return {family,b:brands[family][index],width,middle,span,till,tables};
}
function foreground(id,index,compact,stamp){
  const {family,middle,span,till,tables}=plan(id,index,compact);
  // Till, display plinth, benches and folding tables. Leave shadows on the floor.
  stamp(till,38,41,13);
  stamp(middle+2,41,span-4,9);
  for(const [x,w] of tables){
    if(family==='shoes'){
      stamp(x,41,w,6);stamp(x+2,47,3,4);stamp(x+w-5,47,3,4);
    }else{
      stamp(x,39,w,2);stamp(x+1,41,w-2,10);
    }
  }
}
module.exports={stores,plan,foreground};
