mergeInto(LibraryManager.library, {
  ZombtoyTouchDevice: function () {
    return navigator.maxTouchPoints > 0 &&
      (window.matchMedia('(pointer: coarse)').matches || /Android|iPhone|iPad|iPod/i.test(navigator.userAgent)) ? 1 : 0;
  }
});
