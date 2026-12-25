using EventBus;
using Units;

namespace Events
{
    public struct UnitSpawnedEvent : IEvent
    {
        public AbstractUnit Unit { get; private set; }

        public UnitSpawnedEvent(AbstractUnit unit)
        {
            Unit = unit;
        }
    }
}