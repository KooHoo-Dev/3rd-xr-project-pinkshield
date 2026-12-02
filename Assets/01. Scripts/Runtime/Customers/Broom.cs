using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace CardShop.Customers
{
    /// <summary>
    /// 도둑 잡는 빗자루 (카드도둑_설계 2장). 잡기 · 놓기(놓으면 그 자리에 섬)는 같은 오브젝트의 HeldItem이 맡고,
    /// 이 컴포넌트는 빗자루 머리 위치와 휘두르는 속도만 잽니다. 맞았는지는 ThiefDirector가 ThiefRules.IsHit으로 판단합니다.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class Broom : MonoBehaviour
    {
        [Tooltip("빗자루 머리 가운데 (맞음 판정 기준점)")]
        [SerializeField] Transform head;

        XRGrabInteractable grab;
        Vector3 lastHead;
        bool hasLast;

        public void Configure(Transform headPoint) => head = headPoint;

        /// <summary>손에 쥐고 있는가 (쥐지 않은 빗자루는 쓰러져도 도둑을 치지 않음)</summary>
        public bool IsHeld => grab != null && grab.isSelected;
        public Vector3 HeadPosition => head != null ? head.position : transform.position;
        /// <summary>지난 프레임부터 빗자루 머리가 움직인 속도 (m/s)</summary>
        public float HeadSpeed { get; private set; }
        /// <summary>
        /// PC: 왼쪽 클릭 휘두르기 동작 중 (PcHand · PcMopSwing이 넣음). PC는 머리가 조준점을 따라가서, 걷는 도둑을 겨누기만 해도
        /// 머리 속도가 맞음 문턱(1 m/s)을 넘어 맞은 것으로 쳤음 (BUG-034) → PC는 이 값이 true일 때만 맞음
        /// </summary>
        public bool Swinging { get; set; }

        void Awake() => grab = GetComponent<XRGrabInteractable>();

        // 1.2m 막대를 몸 가까이 들면 플레이어 몸(CharacterController)에 걸려 이동이 막히므로 서로 부딪치지 않게 함.
        // 다른 물건은 쥔 동안만 끄지만(HeldBodyGuard), 대걸레는 세워 둔 자리에서도 몸에 걸리므로 늘 끔 (가드는 이미 꺼진 짝을 건드리지 않음)
        void Start()
        {
            var body = FindAnyObjectByType<CharacterController>();
            if (body == null) return;
            foreach (Collider c in GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(body, c, true);
        }

        void LateUpdate()
        {
            Vector3 now = HeadPosition;
            float dt = Time.deltaTime;
            HeadSpeed = hasLast && dt > 0f ? (now - lastHead).magnitude / dt : 0f;
            lastHead = now;
            hasLast = true;
        }
    }
}
