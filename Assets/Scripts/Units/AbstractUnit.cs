using EventBus;
using Events;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Units
{
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class AbstractUnit : MonoBehaviour, ISelectable, IMoveable
    {
        [SerializeField] private DecalProjector decalProjector;
        private NavMeshAgent _navMeshAgent;

        private void Awake()
        {
            _navMeshAgent = GetComponent<NavMeshAgent>();
        }

        private void Start()
        {
            Bus<UnitSpawnedEvent>.Publish(new UnitSpawnedEvent(this));
        }

        public void Move(Vector3 direction)
        {
            _navMeshAgent.SetDestination(direction);
        }

        public void Select()
        {
            if (decalProjector) decalProjector.gameObject.SetActive(true);

            Bus<UnitSelectedEvent>.Publish(new UnitSelectedEvent(this));
        }

        public void Deselect()
        {
            if (decalProjector) decalProjector.gameObject.SetActive(false);

            Bus<UnitDeselectedEvent>.Publish(new UnitDeselectedEvent(this));
        }
    }
}