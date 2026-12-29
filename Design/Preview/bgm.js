// 미리보기 배경음. 브라우저는 누르기 전에는 소리를 막으므로, 막히면 화면을 처음 누를 때 시작한다.
// button: 켜기·끄기 버튼. 돌려주는 audio의 volume으로 음량을 바꾼다.
function previewBgm(src, button) {
  var audio = loopPlayer(src);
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

// <audio loop>는 되돌아갈 때 틈이 생겨서, 소리를 통째로 풀어 틈 없이 반복한다. <audio>와 같은 이름(src, volume, muted, paused, play, pause)으로 쓴다.
function loopPlayer(first) {
  var ctx = new AudioContext(), gain = ctx.createGain(), events = new EventTarget();
  var node = null, url = '', volume = 1, muted = false, paused = true;
  gain.connect(ctx.destination);
  function level() { gain.gain.value = muted ? 0 : volume; }
  function set(value) { paused = value; events.dispatchEvent(new Event(value ? 'pause' : 'play')); }
  var player = {
    loopStart: 0, // 되돌아갈 자리(초). 앞부분을 한 번만 틀 곡은 src보다 먼저 정한다
    get src() { return url; },
    set src(next) {
      url = next;
      if (node) { node.stop(); node = null; }
      fetch(next).then(function (r) { return r.arrayBuffer(); }).then(function (b) { return ctx.decodeAudioData(b); }).then(function (sound) {
        if (url !== next) return; // 받는 사이에 다른 곡으로 바꿨다
        if (node) node.stop();
        node = ctx.createBufferSource();
        node.buffer = sound;
        node.loop = true;
        node.loopStart = player.loopStart;
        node.loopEnd = sound.duration; // 0으로 두면 loopStart가 무시된다
        node.connect(gain);
        node.start();
      });
    },
    get volume() { return volume; },
    set volume(v) { volume = v; level(); },
    get muted() { return muted; },
    set muted(v) { muted = v; level(); },
    get paused() { return paused; },
    play: function () { return ctx.resume().then(function () { set(false); }); },
    pause: function () { ctx.suspend(); set(true); },
    addEventListener: events.addEventListener.bind(events)
  };
  player.src = first;
  return player;
}
