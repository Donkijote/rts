using System.Collections.Generic;
using System.Linq;
using EventBus;
using Events;
using Units;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Player
{
    public class PlayerInput : MonoBehaviour
    {
        [SerializeField] private Rigidbody cameraTarget;
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private Camera camera;
        [SerializeField] private CameraConfig cameraConfig;
        [SerializeField] private LayerMask selectableUnitsLayers;
        [SerializeField] private LayerMask floorLayers;
        [SerializeField] private RectTransform selectionBox;
        private readonly HashSet<AbstractUnit> _addedUnits = new(25);
        private readonly HashSet<AbstractUnit> _aliveUnits = new(100);
        private readonly List<ISelectable> _selectedUnits = new(12);

        private CinemachineFollow _cinemachineFollow;
        private float _maxRotationAmount;
        private float _rotationStartTime;
        private Vector3 _startingFollowOffset;
        private Vector2 _startingMousePosition;
        private float _zoomStartTime;

        private void Awake()
        {
            if (!cinemachineCamera.TryGetComponent(out _cinemachineFollow))
                Debug.LogError("Cinemachine Camera did not have CinemachineFollow. Zoom Functionality will not work!");

            _startingFollowOffset = _cinemachineFollow.FollowOffset;
            _maxRotationAmount = Mathf.Abs(_cinemachineFollow.FollowOffset.y);

            Bus<UnitSelectedEvent>.OnEvent += HandleUnitSelected;
            Bus<UnitDeselectedEvent>.OnEvent += HandleUnitDeselected;
            Bus<UnitSpawnedEvent>.OnEvent += HandleUnitSpawned;
        }

        private void Update()
        {
            HandlePanning();
            HandleZooming();
            HandleRotation();
            HandleRightClick();
            HandleDragSelect();
        }

        private void OnDestroy()
        {
            Bus<UnitSelectedEvent>.OnEvent -= HandleUnitSelected;
            Bus<UnitDeselectedEvent>.OnEvent -= HandleUnitDeselected;
            Bus<UnitSpawnedEvent>.OnEvent -= HandleUnitSpawned;
        }

        private void HandleUnitSelected(UnitSelectedEvent unitSelectedEvent)
        {
            _selectedUnits.Add(unitSelectedEvent.Unit);
        }

        private void HandleUnitDeselected(UnitDeselectedEvent unitSelectedEvent)
        {
            _selectedUnits.Remove(unitSelectedEvent.Unit);
        }

        private void HandleUnitSpawned(UnitSpawnedEvent args)
        {
            _aliveUnits.Add(args.Unit);
        }

        private void HandleDragSelect()
        {
            if (!selectionBox) return;

            if (Mouse.current.leftButton.wasPressedThisFrame)
                HandleMouseDown();
            else if (Mouse.current.leftButton.isPressed && !Mouse.current.leftButton.wasPressedThisFrame)
                HandleMouseDrag();
            else if (Mouse.current.leftButton.wasReleasedThisFrame) HandleMouseUp();
        }

        private void HandleMouseUp()
        {
            if (!Keyboard.current.shiftKey.isPressed) DeselectAllUnits();
            HandleLeftClick();
            foreach (var unit in _addedUnits) unit.Select();
            selectionBox.gameObject.SetActive(false);
        }

        private void HandleMouseDrag()
        {
            var selectionBoxBounds = ResizeSelectionBox();
            foreach (var unit in from unit in _aliveUnits
                     let unitPosition = camera.WorldToScreenPoint(unit.transform.position)
                     where selectionBoxBounds.Contains((Vector2)unitPosition)
                     select unit) _addedUnits.Add(unit);
        }

        private void HandleMouseDown()
        {
            selectionBox.sizeDelta = Vector2.zero;
            selectionBox.gameObject.SetActive(true);
            _startingMousePosition = Mouse.current.position.ReadValue();
            _addedUnits.Clear();
        }

        private void DeselectAllUnits()
        {
            var units = _selectedUnits.ToArray();
            foreach (var unit in units) unit.Deselect();
        }

        private Bounds ResizeSelectionBox()
        {
            var mousePosition = Mouse.current.position.ReadValue();

            var width = mousePosition.x - _startingMousePosition.x;
            var height = mousePosition.y - _startingMousePosition.y;

            selectionBox.anchoredPosition = _startingMousePosition + new Vector2(width / 2, height / 2);
            selectionBox.sizeDelta = new Vector2(Mathf.Abs(width), Mathf.Abs(height));

            return new Bounds(selectionBox.anchoredPosition, selectionBox.sizeDelta);
        }

        private void HandleRightClick()
        {
            if (_selectedUnits.Count == 0) return;

            var ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (!Mouse.current.rightButton.wasReleasedThisFrame ||
                !Physics.Raycast(ray, out var hit, float.MaxValue, floorLayers)) return;

            foreach (var selectable in _selectedUnits)
                if (selectable is IMoveable moveable)
                    moveable.Move(hit.point);
        }

        private void HandleLeftClick()
        {
            if (!camera) return;

            var ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (!Physics.Raycast(ray, out var hit, float.MaxValue, selectableUnitsLayers)
                || !hit.collider.TryGetComponent<ISelectable>(out var selectable)) return;

            selectable.Select();
        }

        private void HandleRotation()
        {
            if (Keyboard.current.pageUpKey.wasPressedThisFrame || Keyboard.current.pageDownKey.wasPressedThisFrame ||
                Keyboard.current.pageUpKey.wasReleasedThisFrame ||
                Keyboard.current.pageDownKey.wasReleasedThisFrame) _rotationStartTime = Time.time;

            var rotationTime = Mathf.Clamp01((Time.time - _rotationStartTime) * cameraConfig.RotationSpeed);

            Vector3 targetFollowOffset;

            if (Keyboard.current.pageDownKey.isPressed)
                targetFollowOffset = new Vector3(_maxRotationAmount, _cinemachineFollow.FollowOffset.y, 0);
            else if (Keyboard.current.pageUpKey.isPressed)
                targetFollowOffset = new Vector3(-_maxRotationAmount, _cinemachineFollow.FollowOffset.y, 0);
            else
                targetFollowOffset = new Vector3(_startingFollowOffset.x, _cinemachineFollow.FollowOffset.y,
                    _startingFollowOffset.z);

            _cinemachineFollow.FollowOffset =
                Vector3.Slerp(_cinemachineFollow.FollowOffset, targetFollowOffset, rotationTime);
        }

        private void HandleZooming()
        {
            if (Keyboard.current.endKey.wasPressedThisFrame || Keyboard.current.endKey.wasReleasedThisFrame)
                _zoomStartTime = Time.time;

            var zoomTime = Mathf.Clamp01((Time.time - _zoomStartTime) * cameraConfig.ZoomSpeed);

            var targetFollowOffest = Keyboard.current.endKey.isPressed
                ? new Vector3(_cinemachineFollow.FollowOffset.x, cameraConfig.MinZoomDistance,
                    _cinemachineFollow.FollowOffset.z)
                : new Vector3(_cinemachineFollow.FollowOffset.x, _startingFollowOffset.y,
                    _cinemachineFollow.FollowOffset.z);

            _cinemachineFollow.FollowOffset =
                Vector3.Slerp(_cinemachineFollow.FollowOffset, targetFollowOffest, zoomTime);
        }

        private void HandlePanning()
        {
            var moveAmount = GetKeyboardMoveAmount();
            moveAmount += GetMouseMoveAmount();
            cameraTarget.linearVelocity = new Vector3(moveAmount.x, 0, moveAmount.y);
        }

        private Vector2 GetMouseMoveAmount()
        {
            var moveAmount = Vector2.zero;

            if (!cameraConfig.EnableEdgePan) return moveAmount;

            var mousePosition = Mouse.current.position.ReadValue();
            var screenWidth = Screen.width;
            var screenHeight = Screen.height;

            if (mousePosition.x <= cameraConfig.EdgePanSize)
                moveAmount.x -= cameraConfig.MousePanSpeed;
            else if (mousePosition.x >= screenWidth - cameraConfig.EdgePanSize)
                moveAmount.x += cameraConfig.MousePanSpeed;

            if (mousePosition.y >= screenHeight - cameraConfig.EdgePanSize)
                moveAmount.y += cameraConfig.MousePanSpeed;
            else if (mousePosition.y <= cameraConfig.EdgePanSize) moveAmount.y -= cameraConfig.MousePanSpeed;

            return moveAmount;
        }

        private Vector2 GetKeyboardMoveAmount()
        {
            var moveAmount = Vector2.zero;
            if (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed)
                moveAmount.y += cameraConfig.KeyboardPanSpeed;

            if (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed)
                moveAmount.y -= cameraConfig.KeyboardPanSpeed;

            if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)
                moveAmount.x -= cameraConfig.KeyboardPanSpeed;

            if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed)
                moveAmount.x += cameraConfig.KeyboardPanSpeed;

            return moveAmount;
        }
    }
}