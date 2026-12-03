using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AOT;
using UnityEngine;

namespace LakaKwietna.Client.Network
{
    public sealed class HubBridge : IDisposable
    {
        private enum MessageKind
        {
            Started = 0,
            StartFailed = 1,
            Closed = 2,
            Event = 3,
            Result = 4,
            Error = 5,
        }

        private delegate void MessageCallback(int connectionId, int kind, int invocationId, IntPtr name, IntPtr payload);

        private static readonly Dictionary<int, HubBridge> Open = new Dictionary<int, HubBridge>();
        private static bool _callbackRegistered;

        private readonly int _id;
        private readonly Dictionary<int, TaskCompletionSource<string>> _invocations = new Dictionary<int, TaskCompletionSource<string>>();
        private readonly Dictionary<string, Action<string>> _handlers = new Dictionary<string, Action<string>>();
        private TaskCompletionSource<bool> _start;
        private int _nextInvocation = 1;

        public HubBridge(string url)
        {
            if (!IsSupported)
            {
                throw new NotSupportedException("Połączenie z serwerem działa tylko w buildzie WebGL (przez JavaScript przeglądarki).");
            }

            if (!_callbackRegistered)
            {
                LkHubSetCallback(OnMessage);
                _callbackRegistered = true;
            }

            Url = url;
            _id = LkHubCreate(url);
            Open[_id] = this;
        }

        public static bool IsSupported => Application.platform == RuntimePlatform.WebGLPlayer;

        public string Url { get; }

        public bool IsConnected { get; private set; }

        public event Action<string> Closed;

        public Task StartAsync()
        {
            _start = NewSource<bool>();
            LkHubStart(_id);
            return _start.Task;
        }

        public void On(string eventName, Action<string> handler)
        {
            var known = _handlers.ContainsKey(eventName);
            _handlers[eventName] = handler;
            if (!known)
            {
                LkHubOn(_id, eventName);
            }
        }

        public Task<string> InvokeAsync(string method, string argumentsJson)
        {
            var invocationId = _nextInvocation++;
            var source = NewSource<string>();
            _invocations[invocationId] = source;
            LkHubInvoke(_id, invocationId, method, argumentsJson);
            return source.Task;
        }

        public void Dispose()
        {
            if (Open.Remove(_id))
            {
                LkHubStop(_id);
                OnClosed("Połączenie zamknięte przez grę.");
            }
        }

        private static TaskCompletionSource<T> NewSource<T>() =>
            new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

        // Wywoływana z JavaScriptu. Wyjątek nie może tu przejść do przeglądarki, więc trafia do konsoli.
        [MonoPInvokeCallback(typeof(MessageCallback))]
        private static void OnMessage(int connectionId, int kind, int invocationId, IntPtr name, IntPtr payload)
        {
            try
            {
                if (Open.TryGetValue(connectionId, out var connection))
                {
                    connection.Handle((MessageKind)kind, invocationId, Marshal.PtrToStringUTF8(name), Marshal.PtrToStringUTF8(payload));
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void Handle(MessageKind kind, int invocationId, string name, string payload)
        {
            switch (kind)
            {
                case MessageKind.Started:
                    IsConnected = true;
                    _start?.TrySetResult(true);
                    break;
                case MessageKind.StartFailed:
                    _start?.TrySetException(new HubException("Nie udało się połączyć z " + Url + ": " + payload));
                    break;
                case MessageKind.Closed:
                    Open.Remove(_id);
                    OnClosed(payload);
                    break;
                case MessageKind.Event:
                    if (_handlers.TryGetValue(name, out var handler))
                    {
                        handler(payload);
                    }

                    break;
                case MessageKind.Result:
                case MessageKind.Error:
                    if (_invocations.TryGetValue(invocationId, out var source))
                    {
                        _invocations.Remove(invocationId);
                        if (kind == MessageKind.Result)
                        {
                            source.TrySetResult(payload);
                        }
                        else
                        {
                            source.TrySetException(new HubException(name + ": " + payload));
                        }
                    }

                    break;
            }
        }

        private void OnClosed(string error)
        {
            var wasConnected = IsConnected;
            IsConnected = false;
            _start?.TrySetException(new HubException("Połączenie zamknięte przed nawiązaniem. " + error));
            foreach (var source in _invocations.Values)
            {
                source.TrySetException(new HubException("Połączenie zamknięte. " + error));
            }

            _invocations.Clear();
            if (wasConnected)
            {
                Closed?.Invoke(error);
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void LkHubSetCallback(MessageCallback callback);

        [DllImport("__Internal")]
        private static extern int LkHubCreate(string url);

        [DllImport("__Internal")]
        private static extern void LkHubOn(int connectionId, string eventName);

        [DllImport("__Internal")]
        private static extern void LkHubStart(int connectionId);

        [DllImport("__Internal")]
        private static extern void LkHubInvoke(int connectionId, int invocationId, string method, string argumentsJson);

        [DllImport("__Internal")]
        private static extern void LkHubStop(int connectionId);
#else
        // Poza WebGL konstruktor rzuca wyjątek, zanim dojdzie do tych metod.
        private static void LkHubSetCallback(MessageCallback callback) => throw new NotSupportedException();

        private static int LkHubCreate(string url) => throw new NotSupportedException();

        private static void LkHubOn(int connectionId, string eventName) => throw new NotSupportedException();

        private static void LkHubStart(int connectionId) => throw new NotSupportedException();

        private static void LkHubInvoke(int connectionId, int invocationId, string method, string argumentsJson) =>
            throw new NotSupportedException();

        private static void LkHubStop(int connectionId) => throw new NotSupportedException();
#endif
    }

    public sealed class HubException : Exception
    {
        public HubException(string message)
            : base(message)
        {
        }
    }
}
