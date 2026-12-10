using UnityEngine;
using UnityEngine.InputSystem;

namespace VAUnity
{
    public class MovePlayer : MonoBehaviour
    {
        [SerializeField] private float speed = 1.5f;
        [SerializeField] private float lookSensitivity = 1.5f;

        private InputAction moveAction;
        private InputAction lookAction;

        private float yaw;
        private float pitch;

        private void Start()
        {
            moveAction = InputSystem.actions.FindAction("Move");
            lookAction = InputSystem.actions.FindAction("Look");

            Cursor.lockState = CursorLockMode.Locked;

        }
        private void Update()
        {
            Vector2 moveValue = moveAction.ReadValue<Vector2>();
            Vector2 lookValue = lookAction.ReadValue<Vector2>();

            Transform t = transform;

            // rotate
            yaw -=  (lookSensitivity * Time.deltaTime * lookValue.y) * (2 * Mathf.PI);
            pitch += (lookSensitivity * Time.deltaTime * lookValue.x) * (2 * Mathf.PI);

            t.eulerAngles = new Vector3(yaw, pitch, 0);

            // move

            t.position += t.right   * Time.deltaTime * speed * moveValue.x;
            t.position += t.forward * Time.deltaTime * speed * moveValue.y;
        }
    }
}