using UnityEngine;
using UnityEngine.InputSystem;
using TrafficTown2D.Core;

namespace TrafficTown2D.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float movementSpeed = 5f;

        private Rigidbody2D body;
        private Vector2 movementInput;

        public bool IsMovementLocked { get; set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
        }

        private void Update()
        {
            if (IsMovementLocked)
            {
                movementInput = Vector2.zero;
                return;
            }

            movementInput = ReadMovementInput();
        }

        private void FixedUpdate()
        {
            if (body == null) return;
            if (IsMovementLocked || (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing))
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            body.linearVelocity = movementInput.normalized * movementSpeed;
        }

        private static Vector2 ReadMovementInput()
        {
            float horizontal = GameInputHelper.GetVirtualHorizontal();
            float vertical = GameInputHelper.GetVirtualVertical();

            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontal -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontal += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) vertical -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) vertical += 1f;
            }

            return new Vector2(Mathf.Clamp(horizontal, -1f, 1f), Mathf.Clamp(vertical, -1f, 1f));
        }
    }
}
