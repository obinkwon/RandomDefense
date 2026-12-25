// 미리보기 배경음. 브라우저는 누르기 전에는 소리를 막으므로, 막히면 화면을 처음 누를 때 시작한다.
// button: 켜기·끄기 버튼. 돌려주는 audio의 volume으로 음량을 바꾼다.
function previewBgm(src, button) {
  var audio = new Audio(src);
  audio.loop = true;
  function show() { button.textContent = audio.paused ? '배경음 켜기' : '배경음 끄기'; }
  function play() { audio.play().then(stopWaiting, function () {}); }
  function first(e) { if (!button.contains(e.target)) play(); }
  function stopWaiting() { document.removeEventListener('click', first); }
  audio.addEventListener('play', show);
  audio.addEventListener('pause', show);
  document.addEventListener('click', first);
  button.addEventListener('click', function () {
    stopWaiting();
    if (audio.paused) play(); else audio.pause();
  });
  show();
  play();
  return audio;
}
