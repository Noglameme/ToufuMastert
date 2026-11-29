using UnityEngine;

namespace Tofu
{
    /// <summary>可以被拿起的物体。拿在手上时保持原来的大小与朝向。</summary>
    public class Holdable : MonoBehaviour
    {
        [Tooltip("提示条上显示的名字")]
        public string label = "物件";

        [Header("拿起时的摆放（默认跟随手锚点）")]
        [Tooltip("勾上才用下面的自定义位置，否则用左手锚点自身的坐标")]
        public bool customHold = false;
        [Tooltip("相对于手锚点的局部位置，单位米")]
        public Vector3 holdPosition = new Vector3(0f, 0f, 0f);
        [Tooltip("相对于手锚点的局部旋转，角度")]
        public Vector3 holdEuler = new Vector3(0f, 0f, 0f);
        [Tooltip("勾上后松手保持当前的俯仰/翻滚，不做归正")]
        public bool keepTiltOnDrop = false;
        [Tooltip("勾上：没有刚体时自动加一个，松手后会掉到地上。不勾就停在放下的位置")]
        public bool dropWithGravity = false;
        /// <summary>当前是否被拿在手上</summary>
        public bool IsHeld { get; private set; }

        Rigidbody body;
        Vector3 originalScale;
        Quaternion originalRot;

        void Awake()
        {
            originalScale = transform.localScale;
            originalRot = transform.rotation;

            body = GetComponent<Rigidbody>();
            if (body == null && dropWithGravity)
            {
                body = gameObject.AddComponent<Rigidbody>();
            }

            if (body != null)
            {
                body.useGravity = dropWithGravity;
                body.isKinematic = !dropWithGravity;
                body.drag = 2f;
                body.angularDrag = 4f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
        }

        public void PickUp(Transform anchor)
        {
            IsHeld = true;
            if (body != null)
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }

            transform.SetParent(anchor, false);
            transform.localScale = originalScale;

            if (customHold)
            {
                transform.localPosition = holdPosition;
                transform.localRotation = Quaternion.Euler(holdEuler);
            }
            else
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
        }

        public void Drop(Vector3 impulse)
        {
            IsHeld = false;
            transform.localScale = originalScale;
            transform.SetParent(null, true);

            // 姿态归正：只保留水平朝向（yaw），清掉拿起时加的俯仰/翻滚
            if (!keepTiltOnDrop)
            {
                Vector3 e = transform.rotation.eulerAngles;
                transform.rotation = Quaternion.Euler(originalRot.eulerAngles.x, e.y, originalRot.eulerAngles.z);
            }

            if (body != null)
            {
                body.isKinematic = false;
                body.detectCollisions = true;
                body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

                SnapToGround();

                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.AddForce(impulse, ForceMode.VelocityChange);
            }
        }

        /// <summary>XRI 抓起时调用：只记状态，不重设父子、不碰物理。</summary>
        public void MarkHeld()
        {
            IsHeld = true;
        }

        /// <summary>XRI 松手时调用：只记状态。</summary>
        public void MarkReleased()
        {
            IsHeld = false;
        }

        /// <summary>把物体抬到地面之上，免得落下瞬间插进地板被弹飞</summary>
        void SnapToGround()
        {
            var cols = GetComponentsInChildren<Collider>();
            if (cols.Length == 0) return;

            Bounds b = cols[0].bounds;
            for (int i = 1; i < cols.Length; i++) b.Encapsulate(cols[i].bounds);

            RaycastHit hit;
            if (Physics.Raycast(b.center + Vector3.up * 0.5f, Vector3.down, out hit, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) return;
                float delta = hit.point.y - b.min.y + 0.01f;
                if (delta > 0f) transform.position += Vector3.up * delta;
            }
        }

    }
}