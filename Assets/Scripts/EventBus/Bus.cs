using Unity.Scripting.LifecycleManagement;

namespace EventBus
{
    public abstract partial class Bus<T> where T : IEvent
    {
        public delegate void Event(T args);
        [AutoStaticsCleanup]
        public static event Event OnEvent;

        public static void Publish(T args)
        {
            OnEvent?.Invoke(args);
        }
    }
}