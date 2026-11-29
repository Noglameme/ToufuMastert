using UnityEngine;

namespace Tofu
{
    /// <summary>第一人称移动：WASD 平移，鼠标看，Esc 释放鼠标。</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FpsController : MonoBehaviour
    {
        public float moveSpeed = 2.6f;
        public float lookSpeed = 2.2f;
        public float gravity = -14f;
        [Tooltip("身体推物体的力度，越大越推得动")]
        public float pushStrength = 4f;

        CharacterController cc;
        Transform cam;
        float pitch;
        float fallSpeed;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            Camera c = GetComponentInChildren<Camera>();
            if (c != null) cam = c.transform;
        }

        void Start()
        {
            LockCursor(true);
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) LockCursor(false);
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked
                && !HandbookPanel.IsOpen) LockCursor(true);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                float mx = Input.GetAxis("Mouse X") * lookSpeed;
                float my = Input.GetAxis("Mouse Y") * lookSpeed;
                transform.Rotate(0f, mx, 0f);
                pitch = Mathf.Clamp(pitch - my, -80f, 80f);
                if (cam != null) cam.localEulerAngles = new Vector3(pitch, 0f, 0f);
            }

            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();
            Vector3 move = transform.TransformDirection(input) * moveSpeed;

            if (cc.isGrounded && fallSpeed < 0f) fallSpeed = -1f;
            fallSpeed += gravity * Time.deltaTime;

            cc.Move((move + Vector3.up * fallSpeed) * Time.deltaTime);
        }
        
        // 身体推物体：CharacterController 移动时撞到带 Rigidbody 的东西，按质量给一个冲量
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic) return;

            // 只推"侧面撞到"的，站立/踩在上面时不推（否则会把自己顶起来）
            if (hit.moveDirection.y < -0.3f) return;

            Vector3 dir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            if (dir.sqrMagnitude < 0.01f) return;

            // 每秒最多推 pushForce 牛，按质量归一，轻的推得快、重的推得慢
            float pushForce = 2.5f;
            rb.AddForce(dir * pushForce * rb.mass, ForceMode.Force);
        }
    }
}
