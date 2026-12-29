mergeInto(LibraryManager.library, {
  // 화면 1점을 몇 픽셀로 그릴지 (Unity가 매 프레임 이 값으로 캔버스 크기를 맞춤)
  RenderScale_Set: function (scale) { Module.devicePixelRatio = scale; },
  RenderScale_Native: function () { return window.devicePixelRatio || 1; }
});
