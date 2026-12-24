using System;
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

        private CinemachineFollow _cinemachineFollow;
        private float _zoomStartTime;
        private float _rotationStartTime;
        private float _maxRotationAmount;
        private Vector3 _startingFollowOffset;
        private ISelectable _selectedUnit;
        
        private void Awake()
        {
            if (!cinemachineCamera.TryGetComponent(out _cinemachineFollow))
            {
                Debug.LogError("Cinemachine Camera did not have CinemachineFollow. Zoom Functionality will not work!");
            }

            _startingFollowOffset = _cinemachineFollow.FollowOffset;
            _maxRotationAmount = Mathf.Abs(_cinemachineFollow.FollowOffset.y);
        }

        private void Update()
        {
            HandlePanning();
            HandleZooming();
            HandleRotation();
            HandleLeftClick();
            HandleRightClick();
        }

        private void HandleRightClick()
        {
            if(_selectedUnit == null || _selectedUnit is not IMoveable moveable) return;
            
            var ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (Mouse.current.rightButton.wasReleasedThisFrame &&
                Physics.Raycast(ray, out var hit, float.MaxValue, floorLayers))
            {
                moveable.Move(hit.point);
            }
            
        }

        private void HandleLeftClick()
        {
            if(!camera) return;
            
            var ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (!Mouse.current.leftButton.wasReleasedThisFrame) return;
            
            if (_selectedUnit != null)
            {
                _selectedUnit.Deselect();
                _selectedUnit = null;
            }

            if (!Physics.Raycast(ray, out var hit, float.MaxValue, selectableUnitsLayers)
                || !hit.collider.TryGetComponent<ISelectable>(out var selectable)) return;
            
            selectable.Select();
            _selectedUnit = selectable;
        }

        private void HandleRotation()
        {
            if (Keyboard.current.pageUpKey.wasPressedThisFrame || Keyboard.current.pageDownKey.wasPressedThisFrame || Keyboard.current.pageUpKey.wasReleasedThisFrame || Keyboard.current.pageDownKey.wasReleasedThisFrame)
            {
                _rotationStartTime = Time.time;
            }
            
            var rotationTime = Mathf.Clamp01((Time.time - _rotationStartTime) * cameraConfig.RotationSpeed);

            Vector3 targetFollowOffset;
            
            if (Keyboard.current.pageDownKey.isPressed)
            {
                targetFollowOffset = new Vector3(_maxRotationAmount, _cinemachineFollow.FollowOffset.y, 0);
            }else if (Keyboard.current.pageUpKey.isPressed)
            {
                targetFollowOffset = new Vector3(-_maxRotationAmount, _cinemachineFollow.FollowOffset.y, 0);
            }
            else
            {
                targetFollowOffset = new Vector3(_startingFollowOffset.x, _cinemachineFollow.FollowOffset.y, _startingFollowOffset.z);
            }
            
            _cinemachineFollow.FollowOffset = Vector3.Slerp(_cinemachineFollow.FollowOffset, targetFollowOffset, rotationTime);
        }

        private void HandleZooming()
        {
            if (Keyboard.current.endKey.wasPressedThisFrame || Keyboard.current.endKey.wasReleasedThisFrame)
            {
                _zoomStartTime = Time.time;
            }

            var zoomTime = Mathf.Clamp01((Time.time - _zoomStartTime) * cameraConfig.ZoomSpeed);
            
            var targetFollowOffest = Keyboard.current.endKey.isPressed ? new Vector3(_cinemachineFollow.FollowOffset.x, cameraConfig.MinZoomDistance, _cinemachineFollow.FollowOffset.z) : new Vector3(_cinemachineFollow.FollowOffset.x, _startingFollowOffset.y, _cinemachineFollow.FollowOffset.z);
            
            _cinemachineFollow.FollowOffset = Vector3.Slerp(_cinemachineFollow.FollowOffset, targetFollowOffest, zoomTime);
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
            {
                moveAmount.x -= cameraConfig.MousePanSpeed;
            } else if (mousePosition.x >= screenWidth - cameraConfig.EdgePanSize)
            {
                moveAmount.x += cameraConfig.MousePanSpeed;
            }

            if (mousePosition.y >= screenHeight - cameraConfig.EdgePanSize)
            {
                moveAmount.y += cameraConfig.MousePanSpeed;
            } else if (mousePosition.y <= cameraConfig.EdgePanSize)
            {
                moveAmount.y -= cameraConfig.MousePanSpeed;
            }
            
            return moveAmount;
        }

        private Vector2 GetKeyboardMoveAmount()
        {
            var moveAmount = Vector2.zero;
            if (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed)
            {
                moveAmount.y += cameraConfig.KeyboardPanSpeed;
            }

            if (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed)
            {
                moveAmount.y -= cameraConfig.KeyboardPanSpeed;
            }

            if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)
            {
                moveAmount.x -= cameraConfig.KeyboardPanSpeed;
            }

            if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed)
            {
                moveAmount.x += cameraConfig.KeyboardPanSpeed;
            }

            return moveAmount;
        }
    }

}