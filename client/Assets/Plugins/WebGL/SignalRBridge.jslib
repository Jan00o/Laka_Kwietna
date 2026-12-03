// Most między kodem C# gry (Assets/Scripts/Network/HubBridge.cs) a klientem SignalR dla JavaScriptu
// (@microsoft/signalr). Biblioteka signalr.min.js jest wczytywana przez stronę gry
// (Assets/WebGLTemplates/LakaKwietna/index.html) i udostępnia obiekt globalny signalR.
//
// C# wywołuje funkcje LkHub... i przekazuje argumenty metod huba jako tablicę JSON. Wszystko, co wraca
// z JavaScriptu (połączenie, rozłączenie, zdarzenia serwera, wyniki metod), trafia do C# przez jedną
// funkcję zwrotną: (połączenie, rodzaj, numer wywołania, nazwa, treść).
mergeInto(LibraryManager.library, {
  $LkHub__deps: ['$lengthBytesUTF8', '$stringToUTF8'],
  $LkHub: {
    // Rodzaje komunikatów; muszą się zgadzać z HubBridge.MessageKind.
    kind: { started: 0, startFailed: 1, closed: 2, event: 3, result: 4, error: 5 },
    callback: 0,
    nextId: 1,
    connections: {},

    notify: function (connectionId, kind, invocationId, name, payload) {
      if (!LkHub.callback) {
        return;
      }

      var namePointer = LkHub.toUtf8(name);
      var payloadPointer = LkHub.toUtf8(payload);
      try {
        {{{ makeDynCall('viiipp', 'LkHub.callback') }}}(connectionId, kind, invocationId, namePointer, payloadPointer);
      } finally {
        _free(namePointer);
        _free(payloadPointer);
      }
    },

    toUtf8: function (text) {
      var size = lengthBytesUTF8(text) + 1;
      var pointer = _malloc(size);
      stringToUTF8(text, pointer, size);
      return pointer;
    },

    describe: function (error) {
      if (!error) {
        return '';
      }

      return error.message ? String(error.message) : String(error);
    },

    toJson: function (value) {
      return JSON.stringify(value === undefined ? null : value);
    },
  },

  LkHubSetCallback__deps: ['$LkHub'],
  LkHubSetCallback: function (callback) {
    LkHub.callback = callback;
  },

  LkHubCreate__deps: ['$LkHub', '$UTF8ToString'],
  LkHubCreate: function (urlPointer) {
    var url = UTF8ToString(urlPointer);
    var id = LkHub.nextId++;
    var connection = new signalR.HubConnectionBuilder()
      .withUrl(url)
      .configureLogging(signalR.LogLevel.Information)
      .build();
    connection.onclose(function (error) {
      LkHub.notify(id, LkHub.kind.closed, 0, '', LkHub.describe(error));
    });
    LkHub.connections[id] = connection;
    return id;
  },

  LkHubOn__deps: ['$LkHub', '$UTF8ToString'],
  LkHubOn: function (id, eventNamePointer) {
    var eventName = UTF8ToString(eventNamePointer);
    LkHub.connections[id].on(eventName, function (payload) {
      LkHub.notify(id, LkHub.kind.event, 0, eventName, LkHub.toJson(payload));
    });
  },

  LkHubStart__deps: ['$LkHub'],
  LkHubStart: function (id) {
    LkHub.connections[id].start().then(
      function () { LkHub.notify(id, LkHub.kind.started, 0, '', ''); },
      function (error) { LkHub.notify(id, LkHub.kind.startFailed, 0, '', LkHub.describe(error)); });
  },

  LkHubInvoke__deps: ['$LkHub', '$UTF8ToString'],
  LkHubInvoke: function (id, invocationId, methodPointer, argumentsPointer) {
    var method = UTF8ToString(methodPointer);
    var args = JSON.parse(UTF8ToString(argumentsPointer));
    var connection = LkHub.connections[id];
    connection.invoke.apply(connection, [method].concat(args)).then(
      function (result) { LkHub.notify(id, LkHub.kind.result, invocationId, method, LkHub.toJson(result)); },
      function (error) { LkHub.notify(id, LkHub.kind.error, invocationId, method, LkHub.describe(error)); });
  },

  LkHubStop__deps: ['$LkHub'],
  LkHubStop: function (id) {
    var connection = LkHub.connections[id];
    if (connection) {
      delete LkHub.connections[id];
      connection.stop();
    }
  },
});
