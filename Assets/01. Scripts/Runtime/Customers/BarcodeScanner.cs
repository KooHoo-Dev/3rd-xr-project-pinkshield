using System.Collections;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Presentation;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Customers
{
    /// <summary>
    /// 손에 드는 바코드 스캐너 (플레이 피드백: 계산 업무 디테일). 잡은 채 트리거를 당기면 앞쪽으로 레이저를 쏘아
    /// 닿은 ScannableItem을 찍습니다. 찍히면 삑 소리 + 진동.
    /// 놓으면 바로 카운터의 제자리로 날아가 꽂힙니다(BUG-047: 2초 떠 있던 것이 거슬림. 바닥에 떨어져 못 줍는 일 방지, 물리 없음).
    /// 판정은 굵게(BUG-043): 레이저 둘레 radius 안에 닿으면 찍힘. PC는 조준점(화면 가운데)이 가리킨 물건도 찍힘.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class BarcodeScanner : MonoBehaviour
    {
        [Tooltip("레이저가 나가는 곳. forward 방향으로 쏨")]
        [SerializeField] Transform tip;
        [SerializeField] float range = 0.45f;
        [SerializeField] LineRenderer laser;
        [Tooltip("레이저 판정 굵기 (반지름 m). 점이 물건 가장자리를 살짝 비껴가도 찍히게")]
        [SerializeField] float radius = 0.04f;
        [Tooltip("놓은 뒤 제자리로 날아가는 시간 (초)")]
        [SerializeField] float returnSeconds = 0.15f;
        [Tooltip("PC: 조준점이 가리킨 물건을 찍는 최대 거리 (m)")]
        [SerializeField] float pcAimReach = 2.5f;
        [Tooltip("PC: 조준점 판정 굵기 (반지름 m). 작업 자리에서 커서가 물건 가장자리를 비껴가도 찍히게 (12-03 널널하게)")]
        [SerializeField] float pcScanRadius = 0.07f;
        [SerializeField] float beepVolume = 0.6f;

        /// <summary>레이저가 나가는 곳 (PC 손이 레이저를 조준점 쪽으로 맞출 때 씀)</summary>
        public Transform Tip => tip;

        XRGrabInteractable grab;
        Vector3 homePos;
        Quaternion homeRot;
        Coroutine returnRoutine;
        static AudioClip beep;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            homePos = transform.position;
            homeRot = transform.rotation;
            if (laser != null) laser.enabled = false;
        }

        void OnEnable()
        {
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
            grab.activated.AddListener(OnTrigger);
        }

        void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
            grab.activated.RemoveListener(OnTrigger);
        }

        void OnGrabbed(SelectEnterEventArgs _)
        {
            if (returnRoutine != null) { StopCoroutine(returnRoutine); returnRoutine = null; }
            if (laser != null) laser.enabled = true;
        }

        void OnReleased(SelectExitEventArgs _)
        {
            if (laser != null) laser.enabled = false;
            if (ReturnSeconds(PlayerPlatform.IsPc, returnSeconds) <= 0f) // PC: 놓는 순간 거치대로 (BUG-047)
            {
                transform.SetPositionAndRotation(homePos, homeRot);
                return;
            }
            returnRoutine = StartCoroutine(ReturnHome());
        }

        /// <summary>놓은 뒤 제자리까지 걸리는 시간. PC는 날아가는 연출 없이 바로 (0), VR은 설정값</summary>
        public static float ReturnSeconds(bool isPc, float configured) => isPc ? 0f : configured;

        IEnumerator ReturnHome()
        {
            Vector3 fromPos = transform.position;
            Quaternion fromRot = transform.rotation;
            for (float t = 0f; t < returnSeconds; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / returnSeconds);
                transform.SetPositionAndRotation(Vector3.Lerp(fromPos, homePos, e), Quaternion.Slerp(fromRot, homeRot, e));
                yield return null;
            }
            transform.SetPositionAndRotation(homePos, homeRot);
            returnRoutine = null;
        }

        // 잡고 있는 동안 레이저 길이를 닿는 곳까지 맞춤 (어디를 겨누는지 보이게)
        void Update()
        {
            if (laser == null || !laser.enabled || tip == null) return;
            float length = Physics.Raycast(tip.position, tip.forward, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Collide)
                ? hit.distance : range;
            laser.SetPosition(0, tip.position);
            laser.SetPosition(1, tip.position + tip.forward * length);
        }

        void OnTrigger(ActivateEventArgs args)
        {
            if (tip == null) return;
            if (!TryScanAlong(Physics.SphereCastAll(tip.position, radius, tip.forward, range, ~0, QueryTriggerInteraction.Collide)))
            {
                // PC: 손 레이(조준점 · 풀린 커서 자리)를 굵게 쏨 — 계산 작업 자리(12-03)에서 커서로 겨눌 때도 같은 자리
                if (!PlayerPlatform.IsPc || args.interactorObject == null) return;
                Transform aim = args.interactorObject.transform;
                if (!TryScanAlong(Physics.SphereCastAll(aim.position, pcScanRadius, aim.forward, pcAimReach, ~0, QueryTriggerInteraction.Collide)))
                    return;
            }

            if (Sfx.Has(SoundId.ScanBeep)) Sfx.Play(SoundId.ScanBeep, tip.position);
            else AudioSource.PlayClipAtPoint(Beep(), tip.position, beepVolume); // SoundBank 칸이 비면 코드로 만든 삑
            if (args.interactorObject is XRBaseInputInteractor hand) hand.SendHapticImpulse(0.5f, 0.08f);
        }

        // 가까운 것부터: 아직 안 찍은 물건 하나를 찍으면 true (스캐너 자신 · 손님 몸 같은 것은 건너뜀)
        static bool TryScanAlong(RaycastHit[] hits)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                var item = hit.collider.GetComponentInParent<ScannableItem>();
                if (item != null && item.TryScan()) return true;
            }
            return false;
        }

        // 계산대 "삑" (외부 음원 없이 만든 1.8kHz 짧은 사인파)
        static AudioClip Beep()
        {
            if (beep != null) return beep;
            const int rate = 44100;
            const float seconds = 0.12f, freq = 1800f;
            int n = (int)(rate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float env = Mathf.Min(1f, Mathf.Min(i, n - i) / (rate * 0.005f)); // 딸깍 소리 방지
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * i / rate) * 0.5f * env;
            }
            beep = AudioClip.Create("ScannerBeep", n, 1, rate, false);
            beep.SetData(data, 0);
            return beep;
        }
    }
}
