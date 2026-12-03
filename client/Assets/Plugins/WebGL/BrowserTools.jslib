// Drobne funkcje przeglądarki dla gry (Assets/Scripts/Game/BrowserTools.cs).
// sessionStorage zapamiętuje dane osobno dla każdej karty przeglądarki i przetrwa odświeżenie strony, więc
// gracz po odświeżeniu wraca do swojej gry, a dwie karty z różnymi graczami sobie nie przeszkadzają.
mergeInto(LibraryManager.library, {
  LkSessionGet__deps: ['$UTF8ToString', '$lengthBytesUTF8', '$stringToUTF8'],
  LkSessionGet: function (keyPointer) {
    var value = null;
    try {
      value = window.sessionStorage.getItem(UTF8ToString(keyPointer));
    } catch (e) {
      value = null;
    }

    if (value === null) {
      return 0;
    }

    var size = lengthBytesUTF8(value) + 1;
    var pointer = _malloc(size);
    stringToUTF8(value, pointer, size);
    return pointer;
  },

  LkSessionSet__deps: ['$UTF8ToString'],
  LkSessionSet: function (keyPointer, valuePointer) {
    try {
      window.sessionStorage.setItem(UTF8ToString(keyPointer), UTF8ToString(valuePointer));
    } catch (e) {
      // Prywatne okno albo zablokowane dane strony: powrót po odświeżeniu nie zadziała, ale gra tak.
    }
  },

  LkSessionRemove__deps: ['$UTF8ToString'],
  LkSessionRemove: function (keyPointer) {
    try {
      window.sessionStorage.removeItem(UTF8ToString(keyPointer));
    } catch (e) {
    }
  },

  LkCopyText__deps: ['$UTF8ToString'],
  LkCopyText: function (textPointer) {
    var text = UTF8ToString(textPointer);
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).catch(function () {});
    }
  },
});
