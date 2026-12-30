// 웹 페이지 쪽 지킴이: 스크립트가 지어낸 입력(자동 플레이 확장 프로그램)을 게임에 넘기지 않고,
// 게임의 메모리를 엿보려고 끼어든 흔적을 찾는다. 판정은 C#의 FairPlay가 한다.
var PageGuardLibrary = {
  $PageGuard__deps: ['$JSEvents'],
  $PageGuard__postset: 'PageGuard.start();',
  $PageGuard: {
    fakes: 0,
    hooked: false,
    genuine: null,
    native: function (f) {
      return typeof f !== 'function' || /\{\s*\[native code\]\s*\}\s*$/.test(Function.prototype.toString.call(f));
    },
    look: function () {
      if (typeof WebAssembly === 'undefined') return;
      if (![WebAssembly.instantiate, WebAssembly.instantiateStreaming, WebAssembly.compile, WebAssembly.Memory, WebAssembly.Instance].every(PageGuard.native))
        PageGuard.hooked = true;
    },
    start: function () {
      if (typeof document === 'undefined') return;
      PageGuard.genuine = Object.getOwnPropertyDescriptor(new Event('x'), 'isTrusted').get;
      PageGuard.look();
      var register = JSEvents.registerOrRemoveHandler;
      JSEvents.registerOrRemoveHandler = function (handler) {
        if (handler.callbackfunc && /^(key|mouse|pointer|touch|click|dblclick|wheel)/.test(handler.eventTypeString)) {
          var pass = handler.handlerFunc;
          handler.handlerFunc = function (e) {
            if (PageGuard.real(e)) return pass(e);
            PageGuard.fakes++;
          };
        }
        return register.call(JSEvents, handler);
      };
    },
    // 브라우저가 만든 진짜 사용자 입력인지 (흉내 낸 물건이면 읽다가 오류가 남)
    real: function (e) {
      try { return PageGuard.genuine.call(e) === true; } catch (x) { return false; }
    }
  },
  PageGuard_Fakes__deps: ['$PageGuard'],
  PageGuard_Fakes: function () { return PageGuard.fakes + (Module.fakes ? Module.fakes() : 0); },
  PageGuard_Hooked__deps: ['$PageGuard'],
  PageGuard_Hooked: function () {
    PageGuard.look();
    return PageGuard.hooked || !Module.fakes || Module.fakes(true) ? 1 : 0;
  }
};
mergeInto(LibraryManager.library, PageGuardLibrary);
