using System;

namespace UIToolkitDemo
{
    /// <summary>
    /// Generic, type-safe event bus. Each unique event struct type gets its own static channel.
    /// Raise, Register, and Deregister are thread-safe against null (the backing field is an event).
    /// </summary>
    public static class EventBus<T> where T : struct
    {
        static event Action<T> s_Event;

        public static void Register(Action<T> handler)   => s_Event += handler;
        public static void Deregister(Action<T> handler) => s_Event -= handler;
        public static void Raise(T eventData)            => s_Event?.Invoke(eventData);
    }
}
