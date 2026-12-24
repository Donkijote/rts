using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Units
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class Worker : MonoBehaviour, ISelectable, IMoveable
    {
        [SerializeField] private DecalProjector decalProjector;
        private NavMeshAgent _navMeshAgent;

        private void Awake()
        {
            _navMeshAgent = GetComponent<NavMeshAgent>();
        }

        public void Select()
        {
            if (decalProjector)
            {
                decalProjector.gameObject.SetActive(true);
            }
        }

        public void Deselect()
        {
            if (decalProjector)
            {
                decalProjector.gameObject.SetActive(false);
            }
        }

        public void Move(Vector3 direction)
        {
            _navMeshAgent.SetDestination(direction);
        }
    }

}