(()=>{
'use strict'
const $=id=>document.getElementById(id)
const paths={
 home:'M3 10 12 3l9 7v10h-6v-7H9v7H3z',star:'M12 2 15 9 22 10 17 15 18 22 12 18 6 22 7 15 2 10 9 9Z',
 shelf:'M3 4h4v16H3zM10 4h3v16h-3zM16 5l3-1 3 15-3 1z',
 clock:'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0 M12 6v6l4 2',
 heart:'M12 21 3.5 12.5C-2 6 6 0 12 7c6-7 14 0 8.5 5.5Z',
 box:'M3 8h18v13H3zM2 3h20v5H2zM10 12h4',
 save:'M4 3h13l4 4v14H3V3zM7 3v6h9V3M7 21v-8h10v8',
 arrow:'M5 12h14m-6-6 6 6-6 6',down:'M12 3v12m-5-5 5 5 5-5M4 16v5h16v-5',
 upload:'M12 16V3m-5 5 5-5 5 5M4 16v5h16v-5',search:'M17 10a7 7 0 1 1-14 0 7 7 0 0 1 14 0m-2 5 6 6',
 gear:'m10 2 4 0 .8 2.6 2.2 1.3 2.7-.6 2 3.4-1.8 2v2.6l1.8 2-2 3.4-2.7-.6-2.2 1.3L14 22h-4l-.8-2.6L7 18.1l-2.7.6-2-3.4 1.8-2v-2.6l-1.8-2 2-3.4 2.7.6 2.2-1.3ZM16 12a4 4 0 1 1-8 0 4 4 0 1 1 8 0',
 cloud:'M6 19a5 5 0 0 1-.65-9.96A7 7 0 0 1 19 10a4.6 4.6 0 0 1-1 9ZM9 13l2 2 4-5',
 folder:'M2 6Q2 4 4 4h5l2 3h9q2 0 2 2v9q0 2-2 2H4q-2 0-2-2ZM2 10h20',
 delete:'M3 6h18M9 6V3h6v3M5 6l1 15h12l1-15M10 10v7M14 10v7',
 play:'M6 4 20 12 6 20z',sound:'M3 9h4l5-5v16l-5-5H3ZM16 8q4 4 0 8m3-11q7 7 0 14',
 keys:'M2 5h20v14H2z M6 9h.1m4 0h.1m4 0h.1m4 0h.1M6 12h.1m4 0h.1m4 0h.1m4 0h.1M8 15h8',
 menu:'M3 5h18M3 12h18M3 19h18', grid:'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z',
 tune:'M3 7h3m4 0h11M3 17h11m4 0h3 M6 5h4v4H6zM14 15h4v4h-4z',
 check:'M4 13l5 5L20 6',back:'M19 12H5m6-6-6 6 6 6',close:'M5 5l14 14M5 19 19 5',disk:'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0 M3 12h6m6 0h6M15 12a3 3 0 1 1-6 0 3 3 0 1 1 6 0',
 sun:'M17 12a5 5 0 1 1-10 0 5 5 0 0 1 10 0M12 2v2M12 20v2M2 12h2M20 12h2M5 5l1 1M18 18l1 1M5 19l1-1M18 6l1-1',
 moon:'M20 15A9 9 0 0 1 9 3a9 9 0 1 0 11 12Z',
 fast:'M3 5l9 7-9 7ZM12 5l9 7-9 7Z',pad:'M8 6h8Q20 5 22 18c0 3-3 3-6-1H8c-3 4-6 4-6 1Q4 5 8 6ZM6 12h4M8 10v4M16 12h.1M18 10h.1',
 input:'M3 9H1v6h2m18 0h2V9h-2M5 4h14v16H5zm4 4h6v4H9z',
 tag:'M3 3h9l10 10-9 9L3 12zM8 8h.1',more:'M4 12h.5m7.5 0h.5m7.5 0h.5',
};
const I=(k,w=20,fill=false)=>`<svg width="${w}" height="${w}" viewBox="0 0 24 24" fill="${fill?'currentColor':'none'}" stroke="currentColor" stroke-width="${k=='more'?3.7:1.9}" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${paths[k]}"/></svg>`

const known=[{"id": 5, "title": "포켓몬스터 하트골드", "gen": 4, "filename": "포켓몬스터 하트골드 (Korea).nds", "platform": "nds"}, {"id": 4, "title": "포켓몬스터 소울실버", "gen": 4, "filename": "포켓몬스터 소울실버 (Korea).nds", "platform": "nds"}, {"id": 1, "title": "포켓몬스터 DP 펄기아", "gen": 4, "filename": "포켓몬스터 DP 펄기아 (Korea).nds", "platform": "nds"}, {"id": 2, "title": "포켓몬스터 Pt 기라티나", "gen": 4, "filename": "포켓몬스터 Pt 기라티나 (Korea).nds", "platform": "nds"}, {"id": 3, "title": "포켓몬스터 블랙", "gen": 5, "filename": "포켓몬스터 블랙 (Korea).nds", "platform": "nds"}, {"id": 7, "title": "포켓몬스터 화이트", "gen": 5, "filename": "포켓몬스터 화이트 (Korea).nds", "platform": "nds"}, {"id": 6, "title": "포켓몬스터 블랙 2", "gen": 5, "filename": "포켓몬스터 블랙 2 (Korea).nds", "platform": "nds"}, {"id": 8, "title": "포켓몬스터 화이트 2", "gen": 5, "filename": "포켓몬스터 화이트 2 (Korea).nds", "platform": "nds"}, {"id": 13, "filename": "포켓몬스터 루비 (Korea).gba", "title": "포켓몬스터 루비", "platform": "gba", "gen": 3}, {"id": 15, "filename": "포켓몬스터 사파이어 (Korea).gba", "title": "포켓몬스터 사파이어", "platform": "gba", "gen": 3}, {"id": 16, "filename": "포켓몬스터 에메랄드 (Korea).gba", "title": "포켓몬스터 에메랄드", "platform": "gba", "gen": 3}, {"id": 17, "filename": "포켓몬스터 파이어레드 (Korea).gba", "title": "포켓몬스터 파이어레드", "platform": "gba", "gen": 3}, {"id": 14, "filename": "포켓몬스터 리프그린 (Korea).gba", "title": "포켓몬스터 리프그린", "platform": "gba", "gen": 3}, {"id": 9, "filename": "포켓몬스터 X.3ds", "title": "포켓몬스터 X", "platform": "3ds", "gen": 6}, {"id": 10, "filename": "포켓몬스터 Y.3ds", "title": "포켓몬스터 Y", "platform": "3ds", "gen": 6}, {"id": 12, "filename": "포켓몬스터 오메가루비.3ds", "title": "포켓몬스터 오메가루비", "platform": "3ds", "gen": 6}, {"id": 11, "filename": "포켓몬스터 알파사파이어.3ds", "title": "포켓몬스터 알파사파이어", "platform": "3ds", "gen": 6}, {"id": 18, "platform": "gba", "fan": "Gaia", "filename": "Pokemon Gaia (Korea) [Fan].gba", "gen": 0, "title": "포켓몬스터 가이아"}, {"id": 19, "platform": "gba", "fan": "Glazed", "filename": "Pokemon Glazed (Korea) [Fan].gba", "gen": 0, "title": "포켓몬스터 글레이즈드"}, {"id": 20, "platform": "gba", "fan": "Unbound", "filename": "Pokemon Unbound (Korea) [Fan].gba", "gen": 0, "title": "포켓몬스터 언바운드"}];
const base='/pokemon-cloud/ui/';
const home=document.createElement('div');home.id='pcLibrary';
const root=home.attachShadow({mode:'open'});
const link=document.createElement('link');link.rel='stylesheet';link.href=base+'theme.css?v=17';root.append(link)
const panel=document.createElement('div');root.append(panel);
const esc=x=>String(x??'').replace(/[&<>"']/g,a=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[a]))
const allowedPath=()=>['/','/home','/home/'].includes(location.pathname)&&!new URLSearchParams(location.search).has('classic')
const url=id=>'/rom/'+id
const dates=x=>Date.parse(x||'')||0
const get=async(path)=>{const r=await fetch('/api/'+path,{credentials:'same-origin',cache:'no-store',headers:{Accept:'application/json'}});if(!r.ok)throw Error('HTTP '+r.status);return r.json()}
let inactive=null;
let user,roms=[],saved=[],favorites=new Set(),filter='home',q='',listMode=false,sort=0,epoch=0,loaded=false,lock=false,failed=false,lastPath='',pos=0,saveError=false,favError=false
const groups=['gba','nds','3ds','fan'],categories=['3세대','4·5세대','6세대','팬게임']
const label={home:'내 게임',all:'전체 게임',recent:'최근 플레이',heart:'즐겨찾기',save:'세이브 관리',gba:'3세대 · GBA',nds:'4·5세대 · NDS','3ds':'6세대 · 3DS',fan:'팬게임'}
const isNight=()=>{const h=new Date().getHours();return h<6||h>=18}
function timeTheme(){
 const n=isNight();panel.className=n?'night':'day'
 const portraits=root.querySelector('.mons')
 const px=(id,w,x,y)=>`<div class="spr" style="width:${w}%;right:${x}%;bottom:${y}px"><img src="${base}pixel${id}.png" alt=""></div>`
 if(portraits)portraits.innerHTML=n?px(133,23,22,-1)+px(197,28,2,1):px(152,20,31,12)+px(155,23,15,-2)+px(158,20,2,12)
 const badge=root.querySelector('[data-clock]')
 if(badge)badge.innerHTML=I(n?'moon':'sun',17)+(n?'성도의 밤':'성도의 낮')
}
function filtered(){
 const s=q.trim().toLowerCase()
 const result=roms.filter(g=>{
  if(s&&!(g.title+' '+g.raw+' '+g.plat+' '+g.slug+' '+g.fan).toLowerCase().includes(s))return false
  switch(filter){
   case 'save':return g.save
   case 'heart':return favorites.has(g.id)
   case 'recent':return g.date>0
   case 'all':case 'home':return true
   default:return g.slug===filter
  }
 })
 if(sort===1)result.sort((a,b)=>a.title.localeCompare(b.title,'ko'))
 else if(sort===2)result.sort((a,b)=>b.id-a.id)
 else result.sort((a,b)=>b.date-a.date||(a.order-b.order))
 return result
}
function grid(){
 const current=filtered(),heading=root.querySelector('#listlabel')
 heading.innerHTML=`${q?'검색 결과':label[filter]} <span>${current.length}</span>`
 const area=root.querySelector('.strip')
 area.classList.toggle('list',listMode)
 root.querySelectorAll('[data-grid]').forEach(t=>t.setAttribute('aria-pressed',String((t.dataset.grid==='list')===listMode)))
 area.innerHTML=current.map(g=>`<a class="romtile" href="${url(g.id)}" aria-label="${esc(g.title)} 상세">
   <div class="boxart"><span>${I('disk',38)}</span>${g.cover?' <img alt="" loading="lazy" src="'+esc(g.cover)+'">':''}</div>
   <h4><span>${esc(g.title)}</span>${favorites.has(g.id)?I('heart',16,true):''}</h4>
   <small>${filter=='save'?esc(g.save):g.fan?'팬게임 · 한글판':esc(g.plat)}</small></a>`).join('')
 if(!current.length)area.innerHTML=`<div class="nothing">${q?'검색 결과가 없어.':(filter==='save'&&saveError||filter==='heart'&&favError)?'목록을 가져오지 못했어. 잠시 후 다시 시도해 줘.':'아직 이 목록에 게임이 없어.'}</div>`
 root.querySelectorAll('[data-nav]').forEach(b=>b.classList.toggle('active',b.dataset.nav===filter))
 root.querySelector('.hero').hidden=filter!=='home'||!!q
 root.querySelector('.sort').textContent=['최근 실행순','이름순','최근 추가순'][sort]+' ⌄'
}
function view(){
 if(!loaded)return
 const feature=roms.slice().sort((a,b)=>b.date-a.date||a.order-b.order)[0]
 const menu=(k,t,id,count='')=>`<button type="button" class="navitem" data-nav="${id}">${I(k,21)}${t}<small>${count}</small></button>`
 const hero=feature?`<div class="world"></div><div class="mist"></div>
 <div class="hrcopy"><div class="eyebrow"><span></span>${feature.date?'최근 플레이':'추천 게임'}</div>
 <h1>${esc(feature.heading)}</h1><div class="sub">${esc(feature.plat)}<em></em>${esc(feature.tag)}</div>
 <div class="row"><a class="primary" href="${url(feature.id)}">${I('play',18,true)}게임 열기</a><button type="button" class="frost" data-nav="save">${I('save',18)}세이브 보기</button></div></div>
 <div class="mons" aria-hidden="true"></div>`:'<div class="hrcopy">게임을 업로드하면 여기에 표시돼.</div>'
 panel.innerHTML=`<div class="rom">
 <aside><button class="rombrand" data-nav="home"><img src="${base}ball.svg" alt="">RomM</button>
 <div class="navlabel">라이브러리</div>
 ${menu('home','홈','home') }${menu('shelf','전체 게임','all',roms.length)}${menu('clock','최근 플레이','recent') }${menu('heart','즐겨찾기','heart',roms.filter(g=>favorites.has(g.id)).length)}${menu('save','세이브 관리','save')}
 <div class="navlabel">게임 분류</div>
 ${groups.map((t,i)=>`<button class="navitem" data-nav="${t}"><i class="cat c${i}">${t.toUpperCase()}</i>${categories[i]}<small>${roms.filter(g=>g.slug===t).length}</small></button>`).join('')}
 <div class="grow"></div>
 <div class="sidefoot"><a href="/upload" class="navitem">${I('upload')}게임 업로드</a><a href="/user-interface" class="navitem">${I('gear')}설정</a><a href="/?classic=1" class="navitem">${I('back')}기본 RomM</a></div></aside>
 <section><header><button class="mobile" aria-label="메뉴" data-toggle>${I('menu')}</button><label class="search">${I('search',22)}<input type="search" aria-label="게임 검색" placeholder="게임 검색" value="${esc(q)}"><kbd>/</kbd></label><div class="grow"></div>
 <span data-clock title="기기 시각 기준 오전 6시와 오후 6시에 자동 전환"></span>
 <a class="dl" aria-label="PC 런처 다운로드" href="/pokemon-cloud/">${I('down',18)}<span>PC 런처 다운로드</span></a><span class="divider"></span><a class="profile" href="/user/${Number(user.id)}"><span class="face"><img src="${base}pixel25.png" alt=""></span><b>${esc(user.username)}</b></a></header>
 <div class="hero">${hero}</div>
 <div class="titlebar"><h2 id="listlabel"></h2><div class="grow"></div><button class="sort" title="정렬 변경" data-sort></button>
 <span class="controls"><button data-grid="cards" aria-label="격자 보기">${I('grid',18)}</button><button data-grid="list" aria-label="목록 보기">${I('menu',18)}</button></span></div>
 <div class="strip"></div>
 <div class="under"><a class="mini" href="/pokemon-cloud/"><img src="${base}ball.svg" width="40" alt=""><div><strong>Pokemon Cloud</strong><p>다른 PC에서도 레포트를 이어서 플레이해.</p></div></a>
 <div class="row"><a href="http://${location.hostname}:18983/PokemonCloud-Portable.zip">포터블 ZIP ${I('down',17)}</a><span></span><a href="http://${location.hostname}:18983/PokemonCloud.exe">실행 파일 EXE ${I('down',17)}</a></div></div>
 <footer>Pokémon 이미지　<a href="https://github.com/PokeAPI/sprites" target="_blank" rel="noopener noreferrer">PokéAPI</a></footer>
 </section></div>`
 timeTheme();grid()
}
root.addEventListener('error',e=>{if(e.target.tagName==='IMG')e.target.hidden=true},true)
root.addEventListener('input',e=>{if(e.target.type==='search'){q=e.target.value;grid()}})
root.addEventListener('click',e=>{
 const b=e.target.closest('button'),sidebar=root.querySelector('aside')
 if(!sidebar)return
 if(b?.hasAttribute('data-toggle')){sidebar.classList.toggle('show');return}
 sidebar.classList.remove('show')
 if(!b)return
 if(b.dataset.nav){filter=b.dataset.nav;q='';root.querySelector('input').value='';grid();home.scrollTop=0}
 if(b.dataset.grid){listMode=b.dataset.grid==='list';grid()}
 if(b.hasAttribute('data-sort')){sort=(sort+1)%3;grid()}
})
home.addEventListener('keydown',e=>e.stopPropagation())
document.addEventListener('keydown',e=>{
 if(!home.isConnected)return
 if(e.key==='/'&&document.activeElement!==home&&!e.ctrlKey&&!e.metaKey){e.preventDefault();root.querySelector('input')?.focus()}
 if(e.key==='Escape'){root.querySelector('aside')?.classList.remove('show')}
},true)
async function allRoms(){
 let list=[]
 for(let offset=0;offset<5000;){
  const page=await get('roms?limit=50&offset='+offset+'&with_char_index=false&with_rom_id_index=false&with_total=true')
  const part=Array.isArray(page)?page:page.items
  if(!Array.isArray(part))throw Error('roms')
  list.push(...part)
  offset+=part.length
  if(!part.length||Array.isArray(page)||offset>=page.total||part.length<50)break
 }
 return list
}
function closeHome(){
 if(inactive){inactive.inert=false;inactive=null}
 home.remove();document.documentElement.classList.remove('pc-open')
 loaded=false;user=null;roms=[];saved=[];favorites.clear();panel.replaceChildren()
}
async function activate(){
 const ticket=++epoch
 if(!allowedPath()){closeHome();return}
 try{
  const me=await get('users/me')
  if(!Number.isInteger(me?.id))throw Error('login')
  const [list,ss,cc]=await Promise.all([allRoms(),get('saves').catch(()=>null),get('collections').catch(()=>null)])
  if(ticket!==epoch||!allowedPath())return
  user=me;saveError=!Array.isArray(ss);favError=!cc
  saved=Array.isArray(ss)?ss:[]
  favorites=new Set((Array.isArray(cc)?cc:cc?.items||[]).filter(c=>c.is_favorite).flatMap(c=>c.rom_ids||[]))
  roms=list.filter(g=>Number.isInteger(g.id)&&g.has_file_on_disk!==false&&!g.rom_user?.hidden).map(g=>{
    const meta=known.find(x=>x.id===g.id&&x.filename===g.fs_name)||known.find(x=>x.filename===g.fs_name)
    const file=g.fs_name||'',latest=Math.max(0,...saved.filter(s=>s.rom_id===g.id).map(s=>dates(s.user_updated_at)||dates(s.updated_at)||dates(s.created_at)))
    const slug=meta?.fan?'fan':meta?.platform||g.platform_fs_slug||g.platform_slug
    const heading=meta?.title||g.name||g.fs_name_no_ext||file
    const cover=meta?base+'cover'+meta.id+'.png':g.path_cover_small?'/'+g.path_cover_small.replace(/^\/+/,''):''
    return {id:g.id,raw:file,order:meta?known.indexOf(meta):500,slug,fan:meta?.fan||'',heading,title:heading.replace(/^포켓몬스터 /,''),tag:meta?.fan?'팬게임 · 한글판':meta?meta.gen+'세대':g.platform_name||'RomM',plat:({gba:'Game Boy Advance',nds:'Nintendo DS','3ds':'Nintendo 3DS',fan:'Game Boy Advance'})[slug]||g.platform_name||slug,cover,date:Math.max(dates(g.rom_user?.last_played),latest),save:latest?new Date(latest).toLocaleString('ko-KR',{month:'short',day:'numeric',hour:'2-digit',minute:'2-digit'}):''}
  })
  loaded=true;failed=false
  view()
  if(!home.isConnected){home.style.cssText='position:fixed;inset:0;z-index:1900;overflow:auto;overscroll-behavior:contain;background:#121b2e;display:block';document.body.append(home);
    const app=document.getElementById('app')
    if(app&&!app.inert){inactive=app;app.inert=true}
    document.documentElement.classList.add('pc-open')}
 }catch(e){if(ticket===epoch){closeHome();failed=true}}
}
let wasNight=isNight()
function change(){
 const route=location.pathname+location.search
 if(route!==lastPath){lastPath=route;filter='home';q='';activate()}
 if(wasNight!==isNight()){wasNight=isNight();if(loaded)timeTheme()}
}
change();setInterval(change,650)
window.addEventListener('popstate',change)
window.addEventListener('pageshow',e=>{if(e.persisted)activate()})
document.addEventListener('visibilitychange',()=>{if(!document.hidden){change();if(allowedPath()&&(!loaded||!q))activate()}})
setInterval(()=>{if(!document.hidden&&allowedPath()&&(!loaded||!q)&&!root.activeElement)activate()},90000)
})();
