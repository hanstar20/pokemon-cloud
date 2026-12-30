(() => {
  'use strict';
  const page=location.pathname==='/pokemon-cloud/';
  const host=document.createElement('div');
  host.id='pokemon-cloud-pc';
  const root=host.attachShadow({mode:'open'});
  const logo='<img src="/pokemon-cloud/ui/ball.svg" alt="" width="36" height="36">';
  const button='<a class="launch" href="/pokemon-cloud/">'+logo+'<span>Pokemon Cloud</span><span class="win">PC 다운로드</span></a>';
  const card='<main><header>'+logo+'Pokemon Cloud</header>'+
  '<p class="top">WINDOWS 64-BIT <b>v1.7</b></p><h1>PC 런처 다운로드</h1>'+
  '<p>두 파일 중 하나만 받으면 돼. Windows에서 같은 Tailscale 계정으로 연결해 줘.</p>'+
  '<a class="option" href="http://' + location.hostname + ':18983/PokemonCloud-Portable.zip"><strong>포터블 ZIP <b>추천</b></strong><span>압축을 풀고 PokemonCloud.exe 실행</span><i>↓</i></a>'+
  '<a class="option" href="http://' + location.hostname + ':18983/PokemonCloud.exe"><strong>실행 파일 EXE</strong><span>원하는 폴더에 저장 후 실행 · 기존 버전 업데이트용</span><i>↓</i></a>'+
  '<aside>게임과 에뮬레이터는 첫 실행 시 필요한 것만 내려받아. 개인 ROM과 세이브는 두 파일 모두에 포함되지 않아. PC를 옮길 때는 실행 파일과 <code>PokemonCloudData</code> 폴더를 함께 옮겨 줘.</aside>'+
  '<a class="back" href="/">← RomM으로 돌아가기</a></main>';
  root.innerHTML='<style>'+
  ':host{all:initial;color-scheme:dark;font:14px/1.6 "Segoe UI","Malgun Gothic",sans-serif;color:#f3f6fc}*{box-sizing:border-box}a{text-decoration:none;color:inherit;transition:background-color .16s}a:focus-visible{outline:3px solid #70eacf;outline-offset:4px}'+
  '.launch,header{display:flex;align-items:center;gap:10px;font-weight:700}.launch{position:fixed;z-index:995;bottom:52px;right:24px;box-shadow:0 6px 24px #080e2144;background:#19273d;border:1px solid #475b72;border-radius:14px;padding:9px 14px;color:#fff}.launch:hover,.option:hover{background:#253e53}.win{color:#80edd6;font-size:12px;border-left:1px solid #46576c;padding-left:10px}'+
  'main{margin:0 auto;width:min(100%,520px);padding:clamp(24px,6vw,42px);background:#182338;border:1px solid #324361;border-radius:24px;box-shadow:0 20px 65px #03081761}header{font-size:21px}header svg{width:40px;height:33px}.top{font:700 12px/2 "Segoe UI",sans-serif;letter-spacing:1.25px;color:#72ecd0;margin:36px 0 6px}h1{font-size:28px;letter-spacing:-1px;line-height:1.35;margin:0}p,aside,.option span{color:#bbcbe0;word-break:keep-all}p{margin:10px 0 24px}'+
  '.option{display:block;position:relative;background:#22314b;border:1px solid #415572;border-radius:14px;padding:15px 42px 15px 18px;margin:12px 0}.option:first-of-type{border-color:#67e6c2;background:#193c40}.option:first-of-type:hover{background:#21534f}strong{font-size:16px}b{font-size:11px;color:#102c31;background:#72ecd0;border-radius:6px;padding:3px 6px;margin-left:5px;vertical-align:2px}.option span{display:block;margin-top:3px;font-size:13px}i{position:absolute;right:17px;top:50%;transform:translateY(-50%);font:24px sans-serif;color:#72ecd0}aside{margin:24px 0 20px;font-size:13px}.back{color:#80edd6;font-weight:600}.back:hover{text-decoration:underline}@media(max-width:660px){.launch{right:12px;bottom:calc(48px + env(safe-area-inset-bottom));padding:7px 10px;font-size:12px}.launch svg{width:22px;height:18px}.win{display:none}}'+
  '</style>'+(page?card:button);
  function paint(){
    const display=page||['/login','/login/'].includes(location.pathname);
    if(!display && host.isConnected)host.remove();
    if(display && !host.isConnected)document.body.append(host);
  }
  paint();
  if(!page){
    window.addEventListener('popstate',paint);
    new MutationObserver(paint).observe(document.querySelector('title')||document.head,{childList:true,subtree:true});
    let last=location.pathname;
    setInterval(()=>{if(last!==location.pathname){last=location.pathname;paint();}},1000);
  }
})();
