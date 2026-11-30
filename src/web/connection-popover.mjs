// Hovering a site map line (in view mode or Edit drawing) lists every
// connection it carries, as monitoring maps do: "24 on SW-A — Copper · 1 Gbps
// — 48 on SW-B". The list comes from the line's data-connections attribute
// (scene-derived, see site-map.mjs) and is a fixed overlay outside the drawing,
// so it never changes the canvas layout or any export.
export function parseConnections(node){
 try{const list=JSON.parse(node?.getAttribute?.('data-connections')||'[]');return Array.isArray(list)?list.filter(c=>c&&typeof c==='object'):[];}catch{return [];}
}
export function connectionText(c){
 const end=(port,id,name)=>(port?port+' on ':'')+String(name||id||'');
 return end(c.ap,c.a,c.an)+' — '+[c.type,c.speed].filter(Boolean).join(' · ')+' — '+end(c.bp,c.b,c.bn)+(c.inferred?' (inferred)':'');
}
export const POPOVER_LIMIT=12;
export function connectionPopover(canvas,{doc=canvas.ownerDocument}={}){
 const box=doc.createElement('div');box.id='connection-popover';box.className='connection-popover';box.hidden=true;box.setAttribute('role','tooltip');doc.body.append(box);
 let pointer=null,shown=null;
 canvas.addEventListener('pointermove',e=>{pointer={x:e.clientX,y:e.clientY};if(shown)place();},{passive:true});
 for(const type of ['pointerdown','wheel','pointerleave'])canvas.addEventListener(type,()=>hide(),{passive:true});
 function place(){
  const view=doc.defaultView,w=box.offsetWidth,h=box.offsetHeight;let x,y;
  if(pointer){x=pointer.x+14;y=pointer.y+16;if(y+h>view.innerHeight-8)y=pointer.y-h-12;}
  else{const r=shown.getBoundingClientRect();x=r.left+r.width/2;y=r.bottom+8;}
  box.style.left=Math.max(8,Math.min(view.innerWidth-w-8,x))+'px';box.style.top=Math.max(8,y)+'px';
 }
 function hide(){shown=null;box.hidden=true;}
 function show(element){
  const list=parseConnections(element);if(!list.length){hide();return;}
  if(element===shown)return;shown=element;
  const heading=doc.createElement('strong');heading.textContent=list.length+' connection'+(list.length===1?'':'s');
  const items=doc.createElement('ul');
  for(const c of list.slice(0,POPOVER_LIMIT)){const li=doc.createElement('li');li.textContent=connectionText(c);items.append(li);}
  if(list.length>POPOVER_LIMIT){const li=doc.createElement('li');li.className='more';li.textContent='+'+(list.length-POPOVER_LIMIT)+' more';items.append(li);}
  box.replaceChildren(heading,items);box.hidden=false;place();
 }
 return {show,hide,element:box};
}
